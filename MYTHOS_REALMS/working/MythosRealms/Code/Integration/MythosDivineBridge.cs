using System;
using System.Collections.Generic;
using DivineGodMod;
using MedievalFantasy;

namespace MythosRealms
{
    /// <summary>
    /// The integration seam between Fantasy Realms' local patrons and Divine God's
    /// greater pantheon. It does not create a second religion or a second XP system:
    /// the five Fantasy patrons become local aspects of existing Divine deities,
    /// while the existing Temple Order, hero promotion, Chronicle, and crafting
    /// systems remain the only implementations of their respective features.
    /// </summary>
    public static class MythosDivineBridge
    {
        public const string PatronDeityKey = "mythos_patron_deity";
        public const string ChampionKey = "mythos_divine_champion";
        public const string ArtifactKey = "mythos_divine_artifact";

        private static readonly Dictionary<string, string> PatronAspects = new Dictionary<string, string>
        {
            { "valorn", "thor_asgard" },
            { "lumina", "amaterasu_shinto" },
            { "mortis", "anubis_egyptian" },
            { "sylvara", "artemis_greek" },
            { "sanguis", "khorne_chaos" }
        };

        private static readonly Dictionary<string, string> AuthoritySchools = new Dictionary<string, string>
        {
            { "Storm", "lightning" },
            { "War", "fire" },
            { "Death", "dark" },
            { "Wisdom", "arcane" },
            { "Life", "holy" },
            { "Chaos", "arcane" },
            { "Shadow", "dark" },
            { "Dragon", "fire" },
            { "Trickster", "arcane" }
        };

        public static string DeityIdForPatron(string patronId)
        {
            if (string.IsNullOrEmpty(patronId)) return null;
            string deityId;
            return PatronAspects.TryGetValue(patronId, out deityId) ? deityId : null;
        }

        public static DeityDef DeityForPatron(string patronId)
        {
            string deityId = DeityIdForPatron(patronId);
            return string.IsNullOrEmpty(deityId) ? null : DivineData.Get(deityId);
        }

        public static DeityDef PatronDeity(City pCity)
        {
            if (!Mfe.IsAlive(pCity)) return null;
            GodDef patron = GodLibrary.Of(pCity);
            return patron == null ? null : DeityForPatron(patron.Id);
        }

        public static void OnPatronChosen(City pCity, GodDef pPatron)
        {
            if (!Mfe.IsAlive(pCity) || pPatron == null) return;
            string deityId = DeityIdForPatron(pPatron.Id);
            if (string.IsNullOrEmpty(deityId)) return;

            pCity.data.set(PatronDeityKey, deityId);
            DeityDef deity = DivineData.Get(deityId);
            if (deity != null)
            {
                Chronicle.Add(Mfe.Name(pCity) + " serves " + pPatron.Name
                    + ", aspect of " + deity.DisplayName + " (" + deity.Mythos + ").");
            }
        }

        /// <summary>
        /// Called by the existing Fantasy promotion pass at level 31. It grants the
        /// existing Divine Champion trait only once and only when the hero's city
        /// has a patron mapped to a greater deity.
        /// </summary>
        public static void TryElevate(Actor pActor)
        {
            try
            {
                if (!Mfe.IsAlive(pActor) || !pActor.hasCity() || pActor.city == null) return;
                if (!AdventurerSystem.IsAdventurer(pActor)) return;
                if (AdventurerSystem.Level(pActor) < AdventurerLibrary.PromotionLevel) return;
                if (pActor.hasTrait(DivineCombat.ChampionTraitId)) return;
                if (AssetManager.traits.get(DivineCombat.ChampionTraitId) == null) return;

                GodDef patron = GodLibrary.Of(pActor.city);
                DeityDef deity = DeityForPatron(patron != null ? patron.Id : null);
                if (deity == null) return;

                pActor.addTrait(DivineCombat.ChampionTraitId);
                pActor.data.set(ChampionKey, deity.DeityId);

                // Domains use the existing magic schools; no new spell or school is created.
                string school = SchoolForAuthority(DivineCombat.AuthorityOf(deity));
                string schoolTrait = MagicLibrary.TraitId(school, 0);
                if (AssetManager.traits.get(schoolTrait) != null && !pActor.hasTrait(schoolTrait))
                {
                    pActor.addTrait(schoolTrait);
                }

                pActor.setStatsDirty();
                Chronicle.Add(Mfe.Name(pActor) + " became a Divine Champion of "
                    + deity.DisplayName + " through the " + patron.Name + " temple.");
            }
            catch (Exception e)
            {
                MfeLog.Throttled("mythos divine champion", e);
            }
        }

        /// <summary>
        /// Marks a high-tier Fantasy item as a divine artifact without adding a
        /// seventh rarity. The item keeps its existing Mythic/Legendary tier and
        /// gains a deity marker plus a divine name.
        /// </summary>
        public static void MarkArtifact(Item pItem, City pCity)
        {
            try
            {
                if (pItem == null || pItem.data == null || !Mfe.IsAlive(pCity)) return;
                if (RarityTiers.Of(pItem) < RarityTiers.Legendary) return;
                if (!Mfe.Chance(0.12f)) return;

                GodDef patron = GodLibrary.Of(pCity);
                DeityDef deity = DeityForPatron(patron != null ? patron.Id : null);
                if (deity == null) return;

                pItem.data.set(ArtifactKey, deity.DeityId);
                string current = pItem.data.name;
                if (string.IsNullOrEmpty(current)) current = EquipmentRegistry.BaseName(pItem.getAsset());
                if (!current.StartsWith("Divine ", StringComparison.Ordinal))
                {
                    pItem.data.name = "Divine " + current + " of " + deity.DisplayName;
                }
                Chronicle.Add("A divine artifact was forged in " + Mfe.Name(pCity)
                    + ": " + pItem.data.name + ".");
            }
            catch (Exception e)
            {
                MfeLog.Throttled("mythos divine artifact", e);
            }
        }

        /// <summary>Dungeon completion feeds the existing Chronicle and the city's patron relationship.</summary>
        public static void OnDungeonCleared(string dungeonId, Actor pSlayer)
        {
            try
            {
                if (!Mfe.IsAlive(pSlayer) || !pSlayer.hasCity() || pSlayer.city == null) return;
                GodDef patron = GodLibrary.Of(pSlayer.city);
                DeityDef deity = DeityForPatron(patron != null ? patron.Id : null);
                if (deity == null) return;
                Chronicle.Add(Mfe.Name(pSlayer) + " cleared " + dungeonId
                    + " for " + deity.DisplayName + "'s temple in " + Mfe.Name(pSlayer.city) + ".");
            }
            catch (Exception e)
            {
                MfeLog.Throttled("mythos divine dungeon", e);
            }
        }

        /// <summary>Existing magic schools are the only spell implementation; domains only select one.</summary>
        public static string SchoolForAuthority(DivineAuthority pAuthority)
        {
            string school;
            return AuthoritySchools.TryGetValue(pAuthority.ToString(), out school) ? school : "arcane";
        }
    }
}
