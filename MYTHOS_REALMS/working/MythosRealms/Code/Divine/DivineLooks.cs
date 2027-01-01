using System;
using MedievalFantasy;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>
    /// Builds a generated body/head palette for every deity and Dragonkin rank.
    /// The game has no runtime model import, so these looks recolour the native
    /// body sheets and add rank headgear instead of replacing the model.
    /// </summary>
    public static class DivineLooks
    {
        private static bool _registered;

        public static void Register()
        {
            if (_registered)
            {
                return;
            }
            _registered = true;

            for (int i = 0; i < DivineData.All.Count; i++)
            {
                DeityDef deity = DivineData.All[i];
                try
                {
                    AddDeityLook(deity, deity.SpeciesId, i);
                    if (deity.SpeciesId != "human")
                    {
                        AddDeityLook(deity, "human", i);
                    }
                }
                catch (Exception e)
                {
                    Main.LogWarning("Deity look skipped for " + deity.DeityId + ": " + e.Message);
                }
            }

            string[] dragonkinForms = { "dragonkin", "dragonkin_hybrid", "dragon", "human", "elf", "orc", "dwarf" };
            for (int i = 0; i < DragonkinRanks.All.Count; i++)
            {
                DragonkinRankDef rank = DragonkinRanks.All[i];
                try
                {
                    for (int f = 0; f < dragonkinForms.Length; f++)
                    {
                        AddDragonkinLook(rank, dragonkinForms[f]);
                    }
                }
                catch (Exception e)
                {
                    Main.LogWarning("Dragonkin look skipped for " + rank.Id + ": " + e.Message);
                }
            }
        }

        public static void Apply(Actor actor, DeityDef deity)
        {
            if (actor == null || actor.asset == null || deity == null || actor.asset.has_override_sprite)
            {
                return;
            }
            try
            {
                string species = DivineForms.IsForm(actor.asset.id) ? deity.SpeciesId : actor.asset.id;
                UnitLooks.AssignLook(actor, DeityLookId(deity, species));
            }
            catch (Exception e)
            {
                Main.LogWarning("Deity look assignment skipped for " + deity.DeityId + ": " + e.Message);
            }
        }

        public static void ApplyDragonkin(Actor actor, string rankId)
        {
            if (actor == null || actor.asset == null || string.IsNullOrEmpty(rankId) || actor.asset.has_override_sprite)
            {
                return;
            }
            try
            {
                UnitLooks.AssignLook(actor, DragonkinLookId(rankId, actor.asset.id));
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragonkin look assignment skipped: " + e.Message);
            }
        }

        private static void AddDeityLook(DeityDef deity, string species, int index)
        {
            uint seed = Hash(deity.DeityId + "|" + deity.Mythos + "|" + deity.GodRank + "|" + species)
                ^ (uint)(index * 2654435761u);
            float hue = (index * 0.61803398875f + (deity.Alignment == "evil" ? 0.5f : 0f)) % 1f;
            UnitLook look = BuildLook(DeityLookId(deity, species), species, seed,
                DeityHat(deity, seed), IsGreater(deity.GodRank), IsSupport(deity), IsWar(deity), hue);
            UnitLooks.AddCustomLook(look);
        }

        private static void AddDragonkinLook(DragonkinRankDef rank, string species)
        {
            uint seed = Hash(rank.Id + "|" + species);
            UnitLook look = BuildLook(DragonkinLookId(rank.Id, species), species, seed,
                DragonkinHat(rank.Id), rank.Stars >= 3, false, rank.Stars >= 2);
            UnitLooks.AddCustomLook(look);
        }

        private static UnitLook BuildLook(string id, string species, uint seed, HatStyle hat,
            bool cape, bool robe, bool tabard, float hue = -1f)
        {
            float garmentHue = hue >= 0f ? hue : (seed % 360u) / 360f;
            float hatHue = hue >= 0f ? (hue + 0.43f) % 1f : ((seed / 7u) % 360u) / 360f;
            Color32 garmentBase = Hsv(garmentHue, 0.58f, 0.72f);
            Color32 hatBase = Hsv(hatHue, 0.62f, 0.82f);
            Color32 accent = Hsv(((seed / 13u) % 360u) / 360f, 0.80f, 0.95f);

            UnitLook look = new UnitLook
            {
                Id = id,
                Species = new[] { species },
                Garment = Ramp(garmentBase),
                Hat = hat,
                HatColors = Ramp(hatBase),
                Accent = accent,
                HasAccent = true,
                Tabard = tabard,
                Robe = robe,
                Cape = cape
            };
            if (cape)
            {
                look.CapeColors = new[] { Shade(garmentBase, 0.55f), Shade(hatBase, 0.75f) };
            }
            return look;
        }

        private static HatStyle DeityHat(DeityDef deity, uint seed)
        {
            if (IsGreater(deity.GodRank))
            {
                return deity.Alignment == "evil" ? HatStyle.Horned : HatStyle.Circlet;
            }
            if (IsWar(deity))
            {
                return HatStyle.Helmet;
            }
            HatStyle[] hats = { HatStyle.Circlet, HatStyle.Hood, HatStyle.Pointed, HatStyle.Feather, HatStyle.Band, HatStyle.Turban };
            return hats[(int)(seed % (uint)hats.Length)];
        }

        private static HatStyle DragonkinHat(string rankId)
        {
            if (rankId == DragonkinRanks.God) return HatStyle.Horned;
            if (rankId == DragonkinRanks.King) return HatStyle.Circlet;
            if (rankId == DragonkinRanks.Superior) return HatStyle.Helmet;
            if (rankId == DragonkinRanks.Elder) return HatStyle.Horned;
            if (rankId == DragonkinRanks.Adult) return HatStyle.Helmet;
            return HatStyle.Hood;
        }

        private static bool IsGreater(string rank)
        {
            return rank == "father_of_gods" || rank == "outer_god" || rank == "primordial" || rank == "sovereign";
        }

        private static bool IsWar(DeityDef deity)
        {
            return deity.GodRank == "major" || deity.GodRank == "strong" || deity.Alignment == "evil";
        }

        private static bool IsSupport(DeityDef deity)
        {
            return deity.DeityId == "isis_egyptian" || deity.DeityId == "nuwa_chinese"
                || deity.DeityId == "athena_olympian" || deity.DeityId == "amaterasu_shinto";
        }

        private static string DeityLookId(DeityDef deity, string species)
        {
            return "divine_" + deity.DeityId + (species == "human" ? string.Empty : "_" + species);
        }

        private static string DragonkinLookId(string rankId, string species)
        {
            return "dragonkin_rank_" + rankId + (species == "dragonkin" ? string.Empty : "_" + species)
                + "|" + species;
        }

        private static Color32[] Ramp(Color32 baseColor)
        {
            return new[]
            {
                Shade(baseColor, 1.12f),
                Shade(baseColor, 0.92f),
                Shade(baseColor, 0.70f),
                Shade(baseColor, 0.48f)
            };
        }

        private static Color32 Shade(Color32 color, float factor)
        {
            return new Color32(
                (byte)Mathf.Clamp(color.r * factor, 0f, 255f),
                (byte)Mathf.Clamp(color.g * factor, 0f, 255f),
                (byte)Mathf.Clamp(color.b * factor, 0f, 255f),
                255);
        }

        private static Color32 Hsv(float hue, float saturation, float value)
        {
            float h = Mathf.Repeat(hue, 1f) * 6f;
            int sector = Mathf.FloorToInt(h);
            float f = h - sector;
            float p = value * (1f - saturation);
            float q = value * (1f - saturation * f);
            float t = value * (1f - saturation * (1f - f));
            float r, g, b;
            switch (sector % 6)
            {
                case 0: r = value; g = t; b = p; break;
                case 1: r = q; g = value; b = p; break;
                case 2: r = p; g = value; b = t; break;
                case 3: r = p; g = q; b = value; break;
                case 4: r = t; g = p; b = value; break;
                default: r = value; g = p; b = q; break;
            }
            return new Color32((byte)(r * 255f), (byte)(g * 255f), (byte)(b * 255f), 255);
        }

        private static uint Hash(string value)
        {
            uint hash = 2166136261u;
            for (int i = 0; i < value.Length; i++)
            {
                hash ^= (uint)value[i];
                hash *= 16777619u;
            }
            return hash;
        }
    }
}
