using System.Collections.Generic;

namespace MedievalFantasy
{
    public sealed class CastleStyle
    {
        public string Id;
        public string Name;
        public string Description;
        public string Folder;
    }

    public sealed class CastleDef
    {
        public CastleStyle Style;
        public int Tier;
        public string Name;
        public string Description;
        public string Tooltip;
        public string Lore;
        public ConstructionCost Cost;
        public bool Palace;

        /// <summary>"" for the human palace (the original id, kept for old saves), "_elven" etc. for the other races.</summary>
        private string PalaceSuffix { get { return Style.Id == "human" ? string.Empty : "_" + Style.Id; } }
        private string PalaceArt { get { return Style.Id == "human" ? string.Empty : char.ToUpperInvariant(Style.Id[0]) + Style.Id.Substring(1); } }

        public string Id { get { return Palace ? "mfe_royal_palace" + PalaceSuffix : "mfe_castle_" + Style.Id + "_" + Tier; } }
        public string Art { get { return Palace ? "MedievalFantasy/Buildings/Castles/Royal/RoyalPalace" + PalaceArt : "MedievalFantasy/Buildings/Castles/" + Style.Folder + "/" + CastleLibrary.TierFolders[Tier]; } }
        public string Icon { get { return Palace ? "MedievalFantasy/Icons/Buildings/royal_palace" + PalaceSuffix : "MedievalFantasy/Icons/Buildings/castle_" + Tier + "_" + Style.Id; } }
        public string Order { get { return CastleLibrary.OrderPrefix + (Palace ? "palace" + PalaceSuffix : Style.Id + "_" + Tier); } }
    }

    /// <summary>
    /// Castle progression (wooden fort → stone fortress → castle → royal citadel) in five architectural styles
    /// chosen from the civilization's race, plus the Royal Palace of a grand capital.
    /// </summary>
    public static class CastleLibrary
    {
        public const string Type = "type_mfe_castle";
        public const string PalaceType = "type_mfe_palace";
        public const string OrderPrefix = "order_mfe_castle_";
        public static readonly string[] TierNames = { "-", "Fort", "Fortress", "Castle", "Royal Citadel" };
        public static readonly string[] TierFolders = { "-", "Fort", "Fortress", "Castle", "Citadel" };
        public static readonly string[] TierDescriptions =
        {
            "-",
            "The first stronghold of a young kingdom: a palisade, a watchtower and a timber hall.",
            "A stone fortress with curtain walls, corner towers and a gatehouse protecting the keep.",
            "A great castle with outer and inner walls, four towers, a courtyard and a royal hall.",
            "A massive royal citadel: double walls, many towers, a main gate and a palace keep crowned by a great tower."
        };

        private static readonly List<CastleStyle> _styles = new List<CastleStyle>();
        private static readonly List<CastleDef> _all = new List<CastleDef>();
        private static readonly Dictionary<string, CastleDef> _byId = new Dictionary<string, CastleDef>();

        public static IList<CastleStyle> Styles { get { return _styles; } }
        public static IList<CastleDef> All { get { return _all; } }
        public static CastleDef Palace { get; private set; }
        private static readonly Dictionary<string, CastleDef> _palaces = new Dictionary<string, CastleDef>();

        /// <summary>The Royal Palace of a castle style (the human one when the style has none).</summary>
        public static CastleDef PalaceFor(string pStyle)
        {
            CastleDef def;
            return pStyle != null && _palaces.TryGetValue(pStyle, out def) ? def : Palace;
        }

        static CastleLibrary()
        {
            S("human", "Human", "Human", "Grey stone, kingdom-coloured conical roofs and heraldic banners.");
            S("elven", "Elven", "Elven", "White stone, slender spires with leaf-green roofs and living vines.");
            S("dwarven", "Dwarven", "Dwarven", "Squat dark stone, iron roofs, heavy battlements and glowing runes.");
            S("orc", "Orc", "Orc", "Red timber, spiked palisades, war-red spires and skull trophies.");
            S("dark", "Dark", "Dark", "Black stone, violet spires, bone walls and pulsing crystals.");

            string[,] names =
            {
                { "Wooden Fort", "Stone Fortress", "Stone Castle", "Royal Citadel" },
                { "Elven Glade Fort", "Elven Fortress", "Elven Castle", "Elven High Citadel" },
                { "Dwarven Outpost", "Dwarven Fortress", "Dwarven Hold", "Dwarven Mountain Citadel" },
                { "Orc War Camp", "Orc Fortress", "Orc Stronghold", "Orc Warlord's Citadel" },
                { "Dark Bastion", "Dark Fortress", "Dark Castle", "Dark Citadel" },
            };
            string[] lore =
            {
                "Kings are crowned in the great hall; their names are carved above its gate.",
                "Elven castles are grown as much as they are built, over centuries of song.",
                "A dwarven hold is never finished: the clans keep digging under it.",
                "Orc strongholds are measured in skulls, not stones.",
                "Nobody remembers who laid the first black stone. Nobody wants to."
            };
            ConstructionCost[] costs =
            {
                null,
                // vanilla-scale costs (the dearest vanilla building is about 10 wood, 5 stone, 2 metal, 100 gold)
                new ConstructionCost(10, 10, 0, 5),
                new ConstructionCost(5, 25, 1, 20),
                new ConstructionCost(10, 35, 2, 45),
                new ConstructionCost(10, 50, 4, 80)
            };
            for (int s = 0; s < _styles.Count; s++)
            {
                for (int tier = 1; tier <= 4; tier++)
                {
                    CastleDef def = new CastleDef
                    {
                        Style = _styles[s], Tier = tier, Name = names[s, tier - 1],
                        Description = TierDescriptions[tier] + " " + _styles[s].Description,
                        Tooltip = TierNames[tier] + " of a " + KingdomWord(tier) + " kingdom. Defends the city and raises its prestige.",
                        Lore = lore[s], Cost = costs[tier]
                    };
                    _all.Add(def);
                    _byId[def.Id] = def;
                }
            }
            Palace = new CastleDef
            {
                Style = _styles[0], Tier = 5, Palace = true, Name = "Royal Palace",
                Description = "A white-and-gold palace with a great dome, golden spires and gardens: the residence of the monarch of a grand kingdom.",
                Tooltip = "Seat of royal authority in a Grand Capital.",
                Lore = "From the palace balcony the monarch can see half the realm, and half the realm can see the monarch.",
                Cost = new ConstructionCost(10, 40, 4, 100)
            };
            _all.Add(Palace);
            _byId[Palace.Id] = Palace;
            _palaces["human"] = Palace;
            // every other race builds its own palace in its castle style
            string[] palaceNames = { "Elven Moon Palace", "Dwarven Throne Hall", "Orc Warlord's Palace", "Blood Palace" };
            for (int s = 1; s < _styles.Count; s++)
            {
                CastleDef p = new CastleDef
                {
                    Style = _styles[s], Tier = 5, Palace = true, Name = palaceNames[s - 1],
                    Description = "The palace of the monarch of a grand kingdom, built in the " + _styles[s].Name.ToLower() + " style. " + _styles[s].Description,
                    Tooltip = Palace.Tooltip, Lore = Palace.Lore, Cost = Palace.Cost
                };
                _all.Add(p);
                _byId[p.Id] = p;
                _palaces[_styles[s].Id] = p;
            }
        }

        private static string KingdomWord(int pTier)
        {
            switch (pTier) { case 1: return "small"; case 2: return "developed"; case 3: return "powerful"; default: return "grand"; }
        }

        private static void S(string pId, string pName, string pFolder, string pDesc)
        {
            _styles.Add(new CastleStyle { Id = pId, Name = pName, Folder = pFolder, Description = pDesc });
        }

        public static CastleDef Get(string pAssetId)
        {
            CastleDef def;
            return pAssetId != null && _byId.TryGetValue(pAssetId, out def) ? def : null;
        }

        public static CastleDef Get(string pStyle, int pTier)
        {
            foreach (CastleDef def in _all)
                if (!def.Palace && def.Style.Id == pStyle && def.Tier == pTier) return def;
            return null;
        }

        /// <summary>The architectural style of a civilization, from its architecture/race id.</summary>
        public static string StyleFor(string pArchitectureOrRace)
        {
            RaceDef race = RaceLibrary.Get(pArchitectureOrRace);      // the mod's races choose their own style
            if (race != null && race.Style != null) return race.Style;
            string id = (pArchitectureOrRace ?? string.Empty).ToLowerInvariant();
            if (id.Contains("elf") || id.Contains("druid") || id.Contains("fairy") || id.Contains("unicorn") || id.Contains("white_mage")) return "elven";
            if (id.Contains("dwarf") || id.Contains("golem")) return "dwarven";
            if (id.Contains("orc") || id.Contains("bandit") || id.Contains("hyena") || id.Contains("wolf") || id.Contains("rhino")
                || id.Contains("scorpion") || id.Contains("crocodile") || id.Contains("snake") || id.Contains("rat")) return "orc";
            if (id.Contains("necro") || id.Contains("demon") || id.Contains("evil") || id.Contains("ghost") || id.Contains("cold_one")
                || id.Contains("skeleton") || id.Contains("undead") || id.Contains("dark") || id.Contains("vampire")) return "dark";
            return "human";
        }

        public static string StyleFor(City pCity)
        {
            if (!Mfe.IsAlive(pCity)) return "human";
            ActorAsset species = pCity.getActorAsset();
            string arch = species != null && species.architecture_asset != null ? species.architecture_asset.id : pCity.getSpecies();
            return StyleFor(arch);
        }

        public static void Register()
        {
            int made = 0;
            BuildingAsset template = FantasyBuildings.Template(new[] { "barracks_human", "hall_human_0" });
            foreach (CastleDef def in _all)
            {
                BuildingAsset asset = FantasyBuildings.CreateAsset(template, def.Id, def.Palace ? PalaceType : Type, def.Art, def.Cost, 2f + def.Tier * 1.5f);
                if (asset == null) continue;
                asset.housing_slots = def.Palace ? 6 : 2 + def.Tier * 2;
                FantasyBuildings.ConfigureTower(asset, def.Tier >= 2, null);
                if (!def.Palace && def.Tier < 4)
                {
                    asset.can_be_upgraded = true;
                    asset.upgrade_to = Get(def.Style.Id, def.Tier + 1).Id;
                    asset.upgrade_level = def.Tier;
                }
                if (!def.Palace && def.Tier > 1) asset.upgraded_from = Get(def.Style.Id, def.Tier - 1).Id;
                Locale.Add("building_" + def.Id, def.Name);
                Locale.Add(def.Id, def.Name);
                foreach (ArchitectureAsset arch in AssetManager.architecture_library.list)
                {
                    if (arch == null || arch.isTemplateAsset() || arch.building_ids_for_construction == null) continue;
                    arch.addBuildingOrderKey(def.Order, asset.id);
                }
                made++;
            }
            MfeLog.Info("castles registered: " + made + " castle assets in " + _styles.Count + " styles");
        }
    }
}
