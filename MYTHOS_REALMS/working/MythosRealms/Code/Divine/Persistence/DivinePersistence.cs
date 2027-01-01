using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DivineGodMod
{
    [Serializable] public sealed class LongIntEntry { public long key; public int value; }
    [Serializable] public sealed class LongFloatEntry { public long key; public float value; }
    [Serializable] public sealed class LongLongEntry { public long key; public long value; }
    [Serializable] public sealed class LongStringEntry { public long key; public string value; }
    [Serializable] public sealed class StringIntEntry { public string key; public int value; }
    [Serializable] public sealed class StringFloatEntry { public string key; public float value; }
    [Serializable] public sealed class StringValueEntry { public string value; }

    [Serializable]
    public sealed class DivinePersistenceData
    {
        public int version = 1;
        public string world_key = "";
        public bool tiamat_awakened;
        public List<StringIntEntry> worship = new List<StringIntEntry>();
        public List<StringValueEntry> events = new List<StringValueEntry>();
        public List<StringValueEntry> prophecies = new List<StringValueEntry>();
        public List<StringValueEntry> artifacts = new List<StringValueEntry>();
        public List<LongIntEntry> evolution_kills = new List<LongIntEntry>();
        public List<LongFloatEntry> evolution_born = new List<LongFloatEntry>();
        public List<LongIntEntry> evolution_rituals = new List<LongIntEntry>();
        public List<LongIntEntry> credited_kills = new List<LongIntEntry>();
        public List<LongStringEntry> clans = new List<LongStringEntry>();
        public List<LongLongEntry> mount_bonds = new List<LongLongEntry>();
        public List<StringFloatEntry> outer_pending = new List<StringFloatEntry>();
        public List<StringIntEntry> outer_x = new List<StringIntEntry>();
        public List<StringIntEntry> outer_y = new List<StringIntEntry>();
    }

    /// <summary>Save/load of the mod's own counters. Actor-owned state (traits,
    /// names, broods) is already written by the normal WorldBox save; this file
    /// restores the dictionaries that otherwise reset on every load.</summary>
    public static class DivinePersistence
    {
        public static bool Enabled = true;
        public static string LastPath;

        private static float _nextSave = 60f;
        private static bool _bound;

        public static void Initialize()
        {
            if (_bound) return;
            _bound = true;
            MedievalFantasy.WorldHooks.AddReadyHandler("divine persistence", OnWorldReady);
            Main.LogInfo("Persistence initialized: " + FilePath());
        }

        public static void Reset()
        {
            _nextSave = 60f;
        }

        public static void Tick(float dt)
        {
            if (!Enabled) return;
            _nextSave -= dt;
            if (_nextSave > 0f) return;
            _nextSave = 60f;
            Save();
        }

        public static void OnWorldReady()
        {
            if (Enabled) Load();
        }

        public static void Save()
        {
            try
            {
                if (World.world == null) return;
                DivinePersistenceData data = Capture();
                string path = FilePath();
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, JsonUtility.ToJson(data, true));
                LastPath = path;
                Main.LogDebug("Persistence saved: " + path);
            }
            catch (Exception e)
            {
                Main.LogWarning("Persistence save skipped: " + e.Message);
            }
        }

        public static void Load()
        {
            try
            {
                string path = FilePath();
                if (!File.Exists(path)) return;
                DivinePersistenceData data = JsonUtility.FromJson<DivinePersistenceData>(File.ReadAllText(path));
                if (data == null) return;
                if (!string.IsNullOrEmpty(data.world_key) && data.world_key != WorldKey())
                {
                    Main.LogWarning("Persistence ignored: file belongs to another world ("
                        + data.world_key + ")");
                    return;
                }
                Apply(data);
                LastPath = path;
                Main.LogDebug("Persistence loaded from: " + path);
                Main.LogInfo("Persistence loaded: worship=" + data.worship.Count
                    + ", events=" + data.events.Count
                    + ", evolution=" + data.evolution_kills.Count
                    + ", clans=" + data.clans.Count
                    + ", bonds=" + data.mount_bonds.Count);
            }
            catch (Exception e)
            {
                Main.LogWarning("Persistence load skipped: " + e.Message);
            }
        }

        private static DivinePersistenceData Capture()
        {
            DivinePersistenceData data = new DivinePersistenceData();
            data.world_key = WorldKey();
            data.tiamat_awakened = TiamatManager.Awakened;

            foreach (KeyValuePair<string, int> p in DivineWorship.GetAllPoints())
                data.worship.Add(new StringIntEntry { key = p.Key, value = p.Value });
            foreach (string id in MythicEventManager.GetTriggeredEvents())
                data.events.Add(new StringValueEntry { value = id });
            foreach (string id in DivineProphecy.GetActiveProphecies())
                data.prophecies.Add(new StringValueEntry { value = id });
            foreach (string id in DivineArtifacts.GetDroppedArtifacts())
                data.artifacts.Add(new StringValueEntry { value = id });

            foreach (KeyValuePair<long, int> p in DragonkinEvolution.GetKills())
                data.evolution_kills.Add(new LongIntEntry { key = p.Key, value = p.Value });
            foreach (KeyValuePair<long, float> p in DragonkinEvolution.GetBorn())
                data.evolution_born.Add(new LongFloatEntry { key = p.Key, value = p.Value });
            foreach (KeyValuePair<long, int> p in DragonkinEvolution.GetRituals())
                data.evolution_rituals.Add(new LongIntEntry { key = p.Key, value = p.Value });
            foreach (long id in DragonkinEvolution.GetCreditedKills())
                data.credited_kills.Add(new LongIntEntry { key = id, value = 1 });
            foreach (KeyValuePair<long, string> p in DragonkinClan.GetAllClans())
                data.clans.Add(new LongStringEntry { key = p.Key, value = p.Value });
            foreach (KeyValuePair<long, long> p in DragonkinMountManager.GetBonds())
                data.mount_bonds.Add(new LongLongEntry { key = p.Key, value = p.Value });

            foreach (KeyValuePair<string, float> p in OuterGodManager.GetPending())
                data.outer_pending.Add(new StringFloatEntry { key = p.Key, value = p.Value });
            foreach (KeyValuePair<string, int> p in OuterGodManager.GetX())
                data.outer_x.Add(new StringIntEntry { key = p.Key, value = p.Value });
            foreach (KeyValuePair<string, int> p in OuterGodManager.GetY())
                data.outer_y.Add(new StringIntEntry { key = p.Key, value = p.Value });
            return data;
        }

        private static void Apply(DivinePersistenceData data)
        {
            Dictionary<string, int> worship = new Dictionary<string, int>();
            for (int i = 0; i < data.worship.Count; i++)
                if (!string.IsNullOrEmpty(data.worship[i].key)) worship[data.worship[i].key] = data.worship[i].value;
            DivineWorship.SetAllPoints(worship);

            List<string> events = new List<string>();
            for (int i = 0; i < data.events.Count; i++) events.Add(data.events[i].value);
            MythicEventManager.SetTriggeredEvents(events);

            List<string> prophecies = new List<string>();
            for (int i = 0; i < data.prophecies.Count; i++) prophecies.Add(data.prophecies[i].value);
            DivineProphecy.SetActiveProphecies(prophecies);

            List<string> artifacts = new List<string>();
            for (int i = 0; i < data.artifacts.Count; i++) artifacts.Add(data.artifacts[i].value);
            DivineArtifacts.SetDroppedArtifacts(artifacts);

            Dictionary<long, int> kills = new Dictionary<long, int>();
            for (int i = 0; i < data.evolution_kills.Count; i++) kills[data.evolution_kills[i].key] = data.evolution_kills[i].value;
            Dictionary<long, float> born = new Dictionary<long, float>();
            for (int i = 0; i < data.evolution_born.Count; i++) born[data.evolution_born[i].key] = data.evolution_born[i].value;
            Dictionary<long, int> rituals = new Dictionary<long, int>();
            for (int i = 0; i < data.evolution_rituals.Count; i++) rituals[data.evolution_rituals[i].key] = data.evolution_rituals[i].value;
            HashSet<long> credited = new HashSet<long>();
            for (int i = 0; i < data.credited_kills.Count; i++) credited.Add(data.credited_kills[i].key);
            DragonkinEvolution.SetState(kills, born, rituals, credited);

            Dictionary<long, string> clans = new Dictionary<long, string>();
            for (int i = 0; i < data.clans.Count; i++) clans[data.clans[i].key] = data.clans[i].value;
            DragonkinClan.SetAllClans(clans);

            Dictionary<long, long> bonds = new Dictionary<long, long>();
            for (int i = 0; i < data.mount_bonds.Count; i++) bonds[data.mount_bonds[i].key] = data.mount_bonds[i].value;
            DragonkinMountManager.SetBonds(bonds);

            Dictionary<string, float> pending = new Dictionary<string, float>();
            for (int i = 0; i < data.outer_pending.Count; i++) pending[data.outer_pending[i].key] = data.outer_pending[i].value;
            Dictionary<string, int> x = new Dictionary<string, int>();
            for (int i = 0; i < data.outer_x.Count; i++) x[data.outer_x[i].key] = data.outer_x[i].value;
            Dictionary<string, int> y = new Dictionary<string, int>();
            for (int i = 0; i < data.outer_y.Count; i++) y[data.outer_y[i].key] = data.outer_y[i].value;
            OuterGodManager.SetPending(pending, x, y);

            TiamatManager.SetAwakened(data.tiamat_awakened);
        }

        private static string WorldKey()
        {
            try
            {
                if (World.world != null && World.world.map_stats != null
                    && !string.IsNullOrEmpty(World.world.map_stats.name))
                {
                    return World.world.map_stats.name;
                }
            }
            catch (Exception) { }
            return "default";
        }

        private static string FilePath()
        {
            string key = WorldKey();
            string safe = "";
            for (int i = 0; i < key.Length && i < 48; i++)
            {
                char c = key[i];
                safe += char.IsLetterOrDigit(c) ? c : '_';
            }
            if (safe.Length == 0) safe = "default";
            return Path.Combine(Application.persistentDataPath,
                "mythos_realms_state_" + safe + ".json");
        }
    }
}
