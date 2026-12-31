using System;
using System.Collections.Generic;
using System.Reflection;

namespace DivineGodMod
{
    /// <summary>
    /// Creates one divine kingdom per (alignment, mythos), joins summoned
    /// deities to it, and declares good-vs-evil wars through the internal
    /// WorldBox diplomacy method when it is available.
    /// </summary>
    public static class DivineKingdomManager
    {
        public const string DataKey = "mythos_divine_kingdom";
        private static readonly Dictionary<string, Kingdom> ActiveKingdoms = new Dictionary<string, Kingdom>();
        private static bool _hostilityFallbackLogged;

        public static void Reset()
        {
            ActiveKingdoms.Clear();
            _hostilityFallbackLogged = false;
        }

        /// <summary>Rebuild the in-memory index from the stable kingdom key written at creation.</summary>
        public static void RebuildFromWorld()
        {
            ActiveKingdoms.Clear();
            if (World.world == null || World.world.kingdoms == null) return;
            foreach (Kingdom kingdom in World.world.kingdoms.list)
            {
                if (kingdom == null || !kingdom.isAlive() || kingdom.data == null) continue;
                string id;
                kingdom.data.get(DataKey, out id, null);
                if (!string.IsNullOrEmpty(id)) ActiveKingdoms[id] = kingdom;
            }
            Main.LogInfo("Rebuilt divine kingdom index: " + ActiveKingdoms.Count);
        }

        public static Kingdom EnsureKingdom(string kingdomId, string deityId, WorldTile tile)
        {
            if (string.IsNullOrEmpty(kingdomId) || tile == null)
            {
                return null;
            }

            Kingdom existing;
            if (!ActiveKingdoms.TryGetValue(kingdomId, out existing) || existing == null || !existing.isAlive())
            {
                RebuildFromWorld();
            }
            if (ActiveKingdoms.TryGetValue(kingdomId, out existing) && existing != null && existing.isAlive())
            {
                return existing;
            }

            KingdomDef definition = DivineKingdomData.Get(kingdomId);
            if (definition == null)
            {
                Main.LogWarning("Unknown kingdom id: " + kingdomId);
                return null;
            }

            return CreateKingdom(definition, tile);
        }

        public static bool JoinKingdom(Actor actor, DeityDef deity)
        {
            if (actor == null || deity == null)
            {
                return false;
            }

            Kingdom kingdom;
            if (!ActiveKingdoms.TryGetValue(deity.KingdomId, out kingdom) || kingdom == null || !kingdom.isAlive())
            {
                RebuildFromWorld();
            }
            if (!ActiveKingdoms.TryGetValue(deity.KingdomId, out kingdom) || kingdom == null || !kingdom.isAlive())
            {
                return false;
            }

            try
            {
                if (actor.city != null && actor.city.kingdom != kingdom)
                {
                    actor.city.joinAnotherKingdom(kingdom);
                }

                actor.joinKingdom(kingdom);
                City capital = kingdom.capital;
                if (capital != null && capital.isAlive())
                {
                    actor.joinCity(capital);
                }

                KingdomDef definition = DivineKingdomData.Get(deity.KingdomId);
                if (definition != null && definition.CapitalDeityId == deity.DeityId)
                {
                    kingdom.setKing(actor);
                    Main.LogInfo("Crowned " + deity.DisplayName + " as ruler of " + definition.DisplayName);
                }

                Main.LogInfo("Joined " + deity.DisplayName + " to " + (definition != null ? definition.DisplayName : deity.KingdomId));
                EnforceAlignmentHostility();
                return true;
            }
            catch (Exception e)
            {
                Main.LogWarning("JoinKingdom failed for " + deity.DeityId + ": " + e.Message);
                return false;
            }
        }

        public static void EnforceAlignmentHostility()
        {
            List<Kingdom> active = new List<Kingdom>();
            foreach (KeyValuePair<string, Kingdom> pair in ActiveKingdoms)
            {
                if (pair.Value != null && pair.Value.isAlive() && pair.Value.isCiv() && !pair.Value.wild)
                {
                    active.Add(pair.Value);
                }
            }

            for (int i = 0; i < active.Count; i++)
            {
                for (int j = i + 1; j < active.Count; j++)
                {
                    Kingdom a = active[i];
                    Kingdom b = active[j];
                    string alignmentA = AlignmentOf(a);
                    string alignmentB = AlignmentOf(b);
                    if (alignmentA == null || alignmentB == null || alignmentA == alignmentB
                        || alignmentA == "neutral" || alignmentB == "neutral")
                    {
                        continue;
                    }
                    string idA = KingdomIdOf(a);
                    string idB = KingdomIdOf(b);
                    if ((idA == "kingdom_olympus" && idB != null && idB.StartsWith("kingdom_dragonkin", StringComparison.Ordinal))
                        || (idB == "kingdom_olympus" && idA != null && idA.StartsWith("kingdom_dragonkin", StringComparison.Ordinal)))
                    {
                        DragonkinSuzerain.ApplyAlliance(idA == "kingdom_olympus" ? idB : idA);
                        continue;
                    }

                    if (IsAtWar(a, b))
                    {
                        continue;
                    }

                    if (TryDeclareWar(a, b))
                    {
                        Main.LogInfo("Enforced hostility: " + NameOf(a) + " (" + alignmentA + ") vs " + NameOf(b) + " (" + alignmentB + ")");
                    }
                }
            }
        }

        public static bool IsKingdomActive(string kingdomId)
        {
            Kingdom kingdom;
            return ActiveKingdoms.TryGetValue(kingdomId, out kingdom) && kingdom != null && kingdom.isAlive();
        }

        public static Kingdom GetActiveKingdom(string kingdomId)
        {
            Kingdom kingdom;
            return ActiveKingdoms.TryGetValue(kingdomId, out kingdom) ? kingdom : null;
        }

        private static Kingdom CreateKingdom(KingdomDef definition, WorldTile origin)
        {
            WorldTile tile = FindEmptyTile(origin);
            Actor founder = SpawnFounder(tile);
            if (founder == null)
            {
                Main.LogWarning("Kingdom " + definition.DisplayName + " skipped: no human founder");
                return null;
            }

            Kingdom kingdom = null;
            try
            {
                kingdom = World.world.kingdoms.makeNewCivKingdom(founder);
            }
            catch (Exception e)
            {
                Main.LogWarning("makeNewCivKingdom failed for " + definition.DisplayName + ": " + e.Message);
            }

            if (kingdom == null)
            {
                try
                {
                    founder.dieAndDestroy(AttackType.None);
                }
                catch (Exception)
                {
                }

                Main.LogWarning("Kingdom " + definition.DisplayName + " pending; vanilla AI may form it later");
                return null;
            }

            try
            {
                kingdom.setName(definition.DisplayName, false);
                kingdom.data.set(DataKey, definition.KingdomId);
                founder.createDefaultCultureAndLanguageAndClan(definition.DisplayName);
            }
            catch (Exception e)
            {
                Main.LogWarning("Kingdom metadata failed for " + definition.DisplayName + ": " + e.Message);
            }

            try
            {
                TileZone zone = tile.zone;
                if (zone != null && zone.city == null)
                {
                    City capital = World.world.cities.newCity(kingdom, zone, founder);
                    if (capital != null)
                    {
                        capital.newCityEvent(founder);
                        capital.setUnitMetas(founder);
                        kingdom.setUnitMetas(founder);
                        kingdom.setCapital(capital);
                        founder.joinCity(capital);
                    }
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Capital city failed for " + definition.DisplayName + ": " + e.Message);
            }

            ActiveKingdoms[definition.KingdomId] = kingdom;
            if (definition.KingdomId == "kingdom_olympus")
            {
                DragonkinSuzerain.OnOlympusFounded();
            }
            Main.LogInfo("Founded kingdom: " + definition.DisplayName + " (" + definition.Alignment + ")");
            return kingdom;
        }

        private static Actor SpawnFounder(WorldTile tile)
        {
            if (tile == null)
            {
                return null;
            }

            try
            {
                Actor founder = World.world.units.spawnNewUnit("human", tile, true, true, 6f, null, true, true);
                if (founder != null)
                {
                    founder.setName("Founder", false);
                }
                return founder;
            }
            catch (Exception e)
            {
                Main.LogWarning("Founder spawn failed: " + e.Message);
                return null;
            }
        }

        private static WorldTile FindEmptyTile(WorldTile origin)
        {
            if (origin == null)
            {
                return null;
            }

            for (int radius = 0; radius <= 4; radius++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        if (radius > 0 && Math.Abs(dx) != radius && Math.Abs(dy) != radius)
                        {
                            continue;
                        }

                        WorldTile tile = World.world.GetTile(origin.x + dx, origin.y + dy);
                        if (tile != null && tile.zone != null && tile.zone.city == null
                            && tile.Type != null && !tile.Type.liquid)
                        {
                            return tile;
                        }
                    }
                }
            }

            return origin;
        }

        private static bool TryDeclareWar(Kingdom a, Kingdom b)
        {
            try
            {
                MethodInfo startWar = typeof(DiplomacyManager).GetMethod(
                    "startWar",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (startWar == null)
                {
                    LogFallback();
                    return false;
                }

                startWar.Invoke(World.world.diplomacy, new object[] { a, b, WarTypeLibrary.normal, true });
                return true;
            }
            catch (Exception e)
            {
                LogFallback();
                Main.LogWarning("startWar reflection failed: " + e.Message);
                return false;
            }
        }

        private static bool IsAtWar(Kingdom a, Kingdom b)
        {
            try
            {
                foreach (War war in a.getWars())
                {
                    if (war == null)
                    {
                        continue;
                    }

                    if ((war.isMainAttacker(a) && war.isMainDefender(b))
                        || (war.isMainAttacker(b) && war.isMainDefender(a)))
                    {
                        return true;
                    }
                }
            }
            catch (Exception)
            {
            }

            return false;
        }

        private static void LogFallback()
        {
            if (_hostilityFallbackLogged)
            {
                return;
            }

            _hostilityFallbackLogged = true;
            Main.LogWarning("Could not enforce hostility via API; manual War GodPower available");
        }

        private static string KingdomIdOf(Kingdom kingdom)
        {
            foreach (KeyValuePair<string, Kingdom> pair in ActiveKingdoms)
            {
                if (pair.Value == kingdom) return pair.Key;
            }
            return null;
        }

        private static string AlignmentOf(Kingdom kingdom)
        {
            foreach (KeyValuePair<string, Kingdom> pair in ActiveKingdoms)
            {
                if (pair.Value == kingdom)
                {
                    KingdomDef definition = DivineKingdomData.Get(pair.Key);
                    if (definition != null)
                    {
                        return definition.Alignment;
                    }
                }
            }

            return null;
        }

        private static string NameOf(Kingdom kingdom)
        {
            foreach (KeyValuePair<string, Kingdom> pair in ActiveKingdoms)
            {
                if (pair.Value == kingdom)
                {
                    KingdomDef definition = DivineKingdomData.Get(pair.Key);
                    if (definition != null)
                    {
                        return definition.DisplayName;
                    }
                }
            }

            return "kingdom";
        }
    }
}
