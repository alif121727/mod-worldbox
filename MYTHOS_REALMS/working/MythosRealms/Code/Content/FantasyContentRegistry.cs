using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalFantasy
{
    public enum ContentCategory { Buildings, Castles, Guilds, Farms, Units, Weapons, Armor, Resources, Items, Monsters }

    /// <summary>Where and how much to spawn: filled by the spawn tool from the clicked map tile.</summary>
    public sealed class SpawnContext
    {
        public WorldTile Tile;
        public int Amount = 1;
        public int Rarity = RarityTiers.Rare;
        /// <summary>The city whose land was clicked (may be null).</summary>
        public City City;
        /// <summary>The unit nearest to the click (within a few tiles; may be null).</summary>
        public Actor Unit;
        /// <summary>Message for the player describing what happened.</summary>
        public string Result;
    }

    /// <summary>One piece of mod content that the Fantasy Realms spawn menu can create (and usually remove).</summary>
    public sealed class ContentEntry
    {
        public string Id;
        public ContentCategory Category;
        public string Name;
        public string Description;
        public string Tooltip;
        public string Lore;
        /// <summary>Sprite resource path of the menu icon.</summary>
        public string IconPath;
        public string[] Tags = new string[0];
        /// <summary>Short hint shown while placing ("Click a city", "Click a unit or a city"...).</summary>
        public string Target = "Click on the map";
        public Func<SpawnContext, int> Spawn;
        /// <summary>Optional remover (returns how many things were removed).</summary>
        public Func<SpawnContext, int> Clear;
        public bool UsesRarity;

        private string _search;
        private Sprite _icon;
        private bool _iconLoaded;

        public bool CanClear { get { return Clear != null; } }

        public string SearchText
        {
            get
            {
                if (_search == null)
                    _search = (Name + " " + Id + " " + Category + " " + string.Join(" ", Tags) + " " + Description).ToLowerInvariant();
                return _search;
            }
        }

        public Sprite Icon
        {
            get
            {
                if (_iconLoaded) return _icon;
                _iconLoaded = true;
                try { _icon = string.IsNullOrEmpty(IconPath) ? null : SpriteTextureLoader.getSprite(IconPath); }
                catch { _icon = null; }
                return _icon;
            }
        }
    }

    /// <summary>
    /// Central catalogue of everything this mod adds. The spawn menu, its search and its categories are built
    /// entirely from here, so new content becomes spawnable by registering one <see cref="ContentEntry"/>
    /// (other mods can call <see cref="Register"/> too). <see cref="Build"/> fills the catalogue from the mod's
    /// libraries: buildings, castles, guilds, farms, professions and classes, weapons, armor, goods and dungeons.
    /// </summary>
    public static class FantasyContentRegistry
    {
        private static readonly List<ContentEntry> _all = new List<ContentEntry>();
        private static readonly Dictionary<string, ContentEntry> _byId = new Dictionary<string, ContentEntry>();
        private static bool _built;

        public static IList<ContentEntry> All { get { return _all; } }

        public static readonly Dictionary<ContentCategory, string> CategoryNames = new Dictionary<ContentCategory, string>
        {
            { ContentCategory.Buildings, "Buildings" }, { ContentCategory.Castles, "Castles & Fortresses" }, { ContentCategory.Guilds, "Guilds" },
            { ContentCategory.Farms, "Farms" }, { ContentCategory.Units, "Units" }, { ContentCategory.Weapons, "Weapons" },
            { ContentCategory.Armor, "Armor" }, { ContentCategory.Resources, "Resources" }, { ContentCategory.Items, "Items" },
            { ContentCategory.Monsters, "Monsters" }
        };

        public static string CategoryIcon(ContentCategory pCategory)
        {
            return "MedievalFantasy/Icons/Categories/" + pCategory.ToString().ToLowerInvariant();
        }

        public static void Register(ContentEntry pEntry)
        {
            if (pEntry == null || string.IsNullOrEmpty(pEntry.Id) || pEntry.Spawn == null) return;
            if (_byId.ContainsKey(pEntry.Id)) _all.Remove(_byId[pEntry.Id]);
            _byId[pEntry.Id] = pEntry;
            _all.Add(pEntry);
            Locale.Add("mfe_content_" + pEntry.Id, pEntry.Name);
            Locale.Add("mfe_content_" + pEntry.Id + "_info", string.IsNullOrEmpty(pEntry.Tooltip) ? pEntry.Description : pEntry.Tooltip);
        }

        public static ContentEntry Get(string pId)
        {
            ContentEntry entry;
            return pId != null && _byId.TryGetValue(pId, out entry) ? entry : null;
        }

        public static int Count(ContentCategory pCategory)
        {
            int n = 0;
            foreach (ContentEntry e in _all) if (e.Category == pCategory) n++;
            return n;
        }

        /// <summary>Entries matching every word of the query (name, tags, category, description), best matches first.</summary>
        public static List<ContentEntry> Search(string pQuery, ContentCategory? pCategory)
        {
            List<ContentEntry> result = new List<ContentEntry>();
            string[] words = (pQuery ?? string.Empty).ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (ContentEntry e in _all)
            {
                if (pCategory.HasValue && e.Category != pCategory.Value) continue;
                bool ok = true;
                foreach (string w in words) if (!e.SearchText.Contains(w)) { ok = false; break; }
                if (ok) result.Add(e);
            }
            if (words.Length > 0)
            {
                string first = words[0];
                result.Sort((a, b) => Score(b, first).CompareTo(Score(a, first)));
            }
            return result;
        }

        private static int Score(ContentEntry pEntry, string pWord)
        {
            string name = pEntry.Name.ToLowerInvariant();
            if (name.StartsWith(pWord)) return 3;
            if (name.Contains(pWord)) return 2;
            foreach (string tag in pEntry.Tags) if (tag == pWord) return 1;
            return 0;
        }

        // ---- catalogue -------------------------------------------------------------------------------
        public static void Build()
        {
            if (_built) return;
            _built = true;
            BuildBuildings();
            BuildCastles();
            BuildGuilds();
            BuildUnits();
            BuildEquipment();
            BuildGoods();
            BuildMonsters();
            BuildRaces();
            BuildSpecialBuildings();
            MfeLog.Info("content registry: " + _all.Count + " spawnable entries");
        }

        private static void BuildBuildings()
        {
            foreach (FantasyBuildingDef def in FantasyBuildings.All)
            {
                FantasyBuildingDef d = def;
                ContentCategory cat = def.Category == BuildingCategory.Farm ? ContentCategory.Farms : ContentCategory.Buildings;
                List<string> tags = new List<string> { "building", def.Category.ToString().ToLowerInvariant() };
                if (def.Category == BuildingCategory.Guild) tags.Add("guild");
                if (def.Category == BuildingCategory.Annex)
                {
                    tags.Add("guild"); tags.Add("annex"); tags.Add("compound");
                    GuildDef owner = GuildLibrary.Get(def.Guild);
                    if (owner != null) tags.Add(owner.Name.ToLowerInvariant());
                }
                if (def.Category == BuildingCategory.Farm) tags.Add("farm");
                if (def.Category == BuildingCategory.Defense) { tags.Add("wall"); tags.Add("defense"); tags.Add("fortress"); }
                if (def.Category == BuildingCategory.Mine) { tags.Add("mine"); tags.Add("ore"); tags.Add("mining"); }
                if (def.Key == FantasyBuildings.Forge || def.Key == FantasyBuildings.Smelter || def.Key == FantasyBuildings.Armory) tags.Add("blacksmith");
                if (def.Key == FantasyBuildings.Workshop || def.Key == FantasyBuildings.TailorShop) tags.Add("workshop");
                if (def.Key == FantasyBuildings.GrandTemple || def.Key == FantasyBuildings.Temple) { tags.Add("temple"); tags.Add("priest"); }
                if (def.Key == FantasyBuildings.MageTower || def.Key == FantasyBuildings.MagicAcademy || def.Key == FantasyBuildings.EnchanterTower) { tags.Add("mage"); tags.Add("magic"); tags.Add("tower"); }
                Register(new ContentEntry
                {
                    Id = "building_" + def.Key, Category = cat, Name = def.Name, Description = def.Description, Lore = def.Lore,
                    Tooltip = def.Tooltip + (GuildSpawnerSystem.IsSpawner(def.Id) ? " People of the city join it as its members." : ""),
                    IconPath = def.Icon, Tags = tags.ToArray(), Target = "Click a free spot (inside a city it joins that city)",
                    Spawn = c => Spawner.PlaceBuildings(c, d.Id), Clear = c => Spawner.RemoveBuildings(c, d.Id)
                });
                // upgraded guild halls (level 2 and 3) of the plain design: inside a city they take its racial style
                if (def.HasLevels)
                {
                    for (int level = 2; level <= FantasyBuildings.MaxHallLevel; level++)
                    {
                        string lid = def.LevelId("human", level);
                        List<string> levelTags = new List<string>(tags) { "level " + level, "upgrade", level == 3 ? "grand" : "established" };
                        Register(new ContentEntry
                        {
                            Id = "building_" + def.Key + "_l" + level, Category = cat,
                            Name = def.Category == BuildingCategory.Mine ? FantasyBuildings.LevelName(def, level) : def.Name + " (" + FantasyBuildings.HallLevelNames[level] + ")",
                            Description = def.Category == BuildingCategory.Mine ? def.Description
                                : def.Description + (level == 3 ? " A grand hall flanked by towers." : " An established, larger hall."),
                            Tooltip = def.Tooltip, Lore = def.Lore, IconPath = def.Icon + "_l" + level, Tags = levelTags.ToArray(),
                            Target = "Click a free spot (inside a city it joins that city)",
                            Spawn = c => Spawner.PlaceBuildings(c, lid), Clear = c => Spawner.RemoveBuildings(c, lid)
                        });
                    }
                }
                if (!def.HasRaceStyles) continue;
                foreach (string style in FantasyBuildings.RaceStyles)
                {
                    string raceTag = style == "elven" ? "elf" : (style == "dwarven" ? "dwarf" : (style == "orc" ? "orc" : "vampire blood knight"));
                    int levels = def.HasLevels ? FantasyBuildings.MaxHallLevel : 1;
                    for (int level = 1; level <= levels; level++)
                    {
                        string id = def.LevelId(style, level);
                        List<string> styleTags = new List<string>(tags) { style, raceTag };
                        if (level > 1) styleTags.Add("level " + level);
                        Register(new ContentEntry
                        {
                            Id = "building_" + def.Key + "_" + style + (level > 1 ? "_l" + level : string.Empty), Category = cat,
                            Name = FantasyBuildings.RaceStyleNames[style] + " " + def.Name + (def.HasLevels ? " (" + FantasyBuildings.HallLevelNames[level] + ")" : string.Empty),
                            Description = def.Description + " Built in " + FantasyBuildings.RaceStyleNames[style].ToLower() + " style.",
                            Tooltip = def.Tooltip, Lore = def.Lore, IconPath = def.StyleIcon(style) + (level > 1 ? "_l" + level : string.Empty), Tags = styleTags.ToArray(),
                            Target = "Click a free spot", Spawn = c => Spawner.PlaceBuildings(c, id), Clear = c => Spawner.RemoveBuildings(c, id)
                        });
                    }
                }
            }
        }

        private static void BuildSpecialBuildings()
        {
            if (AssetManager.buildings.get(HallOfHeroes.StatueId) != null)
                Register(new ContentEntry
                {
                    Id = "building_hero_statue", Category = ContentCategory.Buildings, Name = "Hero Statue",
                    Description = "A bronze statue of a fallen hero on a white plinth. Cities raise one when a legend dies.",
                    Tooltip = "Hall of Heroes monument.", Lore = "Every child of the city knows the name on the plaque.",
                    IconPath = "MedievalFantasy/Icons/Buildings/hero_statue", Tags = new[] { "building", "statue", "hero", "monument", "hall of heroes" },
                    Target = "Click a free spot", Spawn = c => Spawner.PlaceBuildings(c, HallOfHeroes.StatueId),
                    Clear = c => Spawner.RemoveBuildings(c, HallOfHeroes.StatueId)
                });
            if (!RaceLibrary.Hidden)
            foreach (RaceLibrary.RaceBuilding rb in RaceLibrary.Buildings)
            {
                RaceLibrary.RaceBuilding b = rb;
                Register(new ContentEntry
                {
                    Id = "racebuilding_" + b.Id, Category = ContentCategory.Buildings, Name = b.Name,
                    Description = "A building of the " + b.Race.Plural + " in their dark-fantasy style.", Tooltip = b.Race.Plural + " town building.",
                    Lore = b.Race.Description, IconPath = b.Icon, Tags = new[] { "building", b.Race.Short.Replace('_', ' '), "vampire", "dark", "race" },
                    Target = "Click a free spot (inside a city it joins that city)", Spawn = c => Spawner.PlaceBuildings(c, b.Id),
                    Clear = c => Spawner.RemoveBuildings(c, b.Id)
                });
            }
        }

        private static void BuildRaces()
        {
            if (RaceLibrary.Hidden) return;                    // v2.4.0: the Blood Knights are spawned as an order instead
            foreach (RaceDef race in RaceLibrary.All)
            {
                RaceDef r = race;
                if (AssetManager.actor_library.get(race.Id) == null) continue;
                Register(new ContentEntry
                {
                    Id = "race_" + race.Short, Category = ContentCategory.Units, Name = race.Plural,
                    Description = race.Description, Tooltip = "New civilization. Spawned units found their own kingdom.",
                    Lore = race.TraitDescription, IconPath = "MedievalFantasy/Icons/Races/" + race.Short,
                    Tags = new[] { "race", "civilization", race.Name.ToLowerInvariant(), race.Short.Replace('_', ' ') },
                    Target = "Click on land", Spawn = c => RaceLibrary.Spawn(c, r), Clear = null
                });
            }
        }

        private static void BuildCastles()
        {
            foreach (CastleDef def in CastleLibrary.All)
            {
                CastleDef d = def;
                List<string> tags = new List<string> { "castle", "fortress", "building", CastleLibrary.TierNames[Math.Min(4, def.Tier)].ToLowerInvariant() };
                if (!def.Palace) tags.Add(def.Style.Id); else { tags.Add("royal"); tags.Add("palace"); }
                Register(new ContentEntry
                {
                    Id = "castle_" + def.Id, Category = ContentCategory.Castles, Name = def.Name, Description = def.Description, Tooltip = def.Tooltip,
                    Lore = def.Lore, IconPath = def.Icon, Tags = tags.ToArray(), Target = "Click a free spot (inside a city it becomes that city's castle)",
                    Spawn = c => Spawner.PlaceBuildings(c, d.Id), Clear = c => Spawner.RemoveBuildings(c, d.Id)
                });
            }
        }

        private static void BuildGuilds()
        {
            foreach (GuildDef def in GuildLibrary.All)
            {
                GuildDef d = def;
                Register(new ContentEntry
                {
                    Id = "guild_" + def.Id, Category = ContentCategory.Guilds, Name = def.Name, Description = def.Description, Tooltip = def.Tooltip,
                    Lore = def.Lore, IconPath = def.Icon, Tags = new[] { "guild", def.Id, "found" },
                    Target = "Click a city to found the guild (amount = guild level)",
                    Spawn = c => Spawner.FoundGuild(c, d), Clear = c => Spawner.DisbandGuild(c, d)
                });
            }
            foreach (KnightOrderDef order in KnightOrderSystem.Orders)
            {
                KnightOrderDef o = order;
                Register(new ContentEntry
                {
                    Id = "order_" + order.Id, Category = ContentCategory.Guilds, Name = "Grand Master: " + order.Name, Description = order.Description,
                    Tooltip = order.Power + " Crusade: " + order.Crusade + ".", Lore = "\"" + order.Motto + "\"", IconPath = order.Icon,
                    Tags = new[] { "knight", "order", "knights", order.Id, "found", "grand master" },
                    Target = "Click empty land: the Grand Master raises the order's base there (click its city to remove the order)",
                    Spawn = c => FoundOrder(c, o), Clear = c => DisbandOrder(c, o)
                });
            }
        }

        private static int FoundOrder(SpawnContext pCtx, KnightOrderDef pOrder)
        {
            string result;
            bool made = KnightOrderSystem.SpawnGrandMaster(pCtx.Tile, pOrder, out result);
            pCtx.Result = result;
            return made ? 1 : 0;
        }

        private static int DisbandOrder(SpawnContext pCtx, KnightOrderDef pOrder)
        {
            if (pCtx.City == null || pCtx.City.kingdom == null) { pCtx.Result = "Click inside a city."; return 0; }
            KnightOrderSystem.Disband(pCtx.City.kingdom, pOrder);
            pCtx.Result = "The " + pOrder.Name + " of " + Mfe.Name(pCtx.City.kingdom) + " gave up its nationhood.";
            return 1;
        }

        private static void BuildUnits()
        {
            foreach (ProfessionDef def in ProfessionLibrary.All)
            {
                ProfessionDef d = def;
                Register(new ContentEntry
                {
                    Id = "unit_" + def.Id, Category = ContentCategory.Units, Name = def.Name, Description = def.Description,
                    Tooltip = def.Category + " profession. Spawns equipped for the job.", Lore = def.Lore, IconPath = def.Icon,
                    Tags = new[] { "unit", "profession", def.Category.ToString().ToLowerInvariant(), def.Id },
                    Target = "Click on land (inside a city the unit becomes its citizen)",
                    Spawn = c => Spawner.SpawnProfession(c, d), Clear = c => Spawner.RemoveUnits(c, a => ProfessionLibrary.Is(a, d.Id))
                });
            }
            foreach (AdventurerClass cls in AdventurerLibrary.Classes)
            {
                AdventurerClass k = cls;
                Register(new ContentEntry
                {
                    Id = "hero_" + cls.Id, Category = ContentCategory.Units, Name = cls.Name + " Adventurer", Description = cls.Description,
                    Tooltip = "Adventurer of the " + cls.Name + " class. Amount sets the starting rank.", IconPath = "MedievalFantasy/Icons/Classes/" + cls.Id,
                    Tags = new[] { "unit", "adventurer", "hero", "class", cls.Id }, Target = "Click on land (inside a city the hero joins its guild)",
                    Spawn = c => Spawner.SpawnHero(c, k, 1), Clear = c => Spawner.RemoveUnits(c, a => AdventurerSystem.IsAdventurer(a))
                });
            }
            Register(new ContentEntry
            {
                Id = "hero_legendary", Category = ContentCategory.Units, Name = "Legendary Hero",
                Description = "A level 51 adventurer of a random class, already a Legendary Hero, wearing legendary gear.",
                Tooltip = "Spawns a max-rank hero.", Lore = "Songs are sung about them while they are still alive.",
                IconPath = "MedievalFantasy/Icons/Ranks/legendary", Tags = new[] { "unit", "hero", "adventurer", "legendary" },
                Target = "Click on land", Spawn = c => Spawner.SpawnHero(c, null, 51), Clear = c => Spawner.RemoveUnits(c, a => AdventurerSystem.IsAdventurer(a))
            });
        }

        private static void BuildEquipment()
        {
            foreach (EquipmentAsset asset in EquipmentRegistry.Weapons)
            {
                EquipmentAsset a = asset;
                WeaponDef def = WeaponLibrary.Get(EquipmentRegistry.TypeOf(asset));
                string material = asset.material ?? string.Empty;
                Register(new ContentEntry
                {
                    Id = "weapon_" + asset.id, Category = ContentCategory.Weapons, Name = EquipmentRegistry.DisplayName(asset),
                    Description = EquipmentRegistry.Description(asset), Tooltip = "Damage " + (int)asset.base_stats["damage"] + (def != null && def.Fantasy ? " - fantasy weapon" : ""),
                    Lore = def != null ? def.Lore : null, IconPath = asset.path_icon, UsesRarity = true,
                    Tags = new[] { "weapon", def != null ? def.Class.ToString().ToLowerInvariant() : "", def != null && def.Fantasy ? "fantasy" : "", material, def != null && def.Fantasy ? "legendary" : "" },
                    Target = "Click a unit to equip it, or a city to store it", Spawn = c => Spawner.GiveItem(c, a), Clear = c => Spawner.TakeItem(c, a)
                });
            }
            foreach (EquipmentAsset asset in EquipmentRegistry.Armors)
            {
                EquipmentAsset a = asset;
                Register(new ContentEntry
                {
                    Id = "armor_" + asset.id, Category = ContentCategory.Armor, Name = EquipmentRegistry.DisplayName(asset),
                    Description = EquipmentRegistry.Description(asset), Tooltip = "Armor " + (int)asset.base_stats["armor"],
                    IconPath = asset.path_icon, UsesRarity = true, Tags = new[] { "armor", "armour", asset.material ?? "" },
                    Target = "Click a unit to equip it, or a city to store it", Spawn = c => Spawner.GiveItem(c, a), Clear = c => Spawner.TakeItem(c, a)
                });
            }
        }

        private static void BuildGoods()
        {
            foreach (Good good in Goods.All)
            {
                Good g = good;
                bool item = good.Category == GoodCategory.Potion || good.Category == GoodCategory.Treasure;
                Register(new ContentEntry
                {
                    Id = "good_" + good.Id, Category = item ? ContentCategory.Items : ContentCategory.Resources, Name = good.Name,
                    Description = good.Description, Tooltip = good.Category + " - worth " + good.Value + " gold each" + (good.Rare ? " (rare)" : ""),
                    Lore = good.Lore, IconPath = good.Icon, Tags = new[] { "resource", good.Category.ToString().ToLowerInvariant(), good.Rare ? "rare" : "", item ? "item" : "" },
                    Target = "Click a city to add it to its stores (amount x10)",
                    Spawn = c => Spawner.AddGoods(c, g), Clear = c => Spawner.ClearGoods(c, g)
                });
            }
        }

        private static string CreatureName(string pActorId)
        {
            MonsterDef m = MonsterLibrary.Get(pActorId);
            return m != null ? m.Name : (pActorId ?? "monster").Replace('_', ' ');
        }

        private static void BuildMonsters()
        {
            foreach (MonsterDef m in MonsterLibrary.All)
            {
                MonsterDef d = m;
                if (AssetManager.actor_library.get(m.Id) == null) continue;
                if (SiegeSystem.Removed && SiegeSystem.IsWeapon(m)) continue;           // siege weapons were removed
                Register(new ContentEntry
                {
                    Id = "monster_" + m.Id, Category = ContentCategory.Monsters, Name = m.Name, Description = m.Description,
                    Tooltip = (m.Kind == "dungeon" ? (m.Boss ? "Dungeon boss" : "Dungeon creature") : char.ToUpperInvariant(m.Kind[0]) + m.Kind.Substring(1))
                              + " - " + (int)m.Health + " health, " + (int)m.Damage + " damage.",
                    IconPath = m.Icon, Tags = new[] { "monster", "creature", m.Boss ? "boss" : "minion", (m.Dungeon ?? "siege castle war").Replace('_', ' ') },
                    Target = d.Kind == "cavalry" ? "Click inside a city: the riders join its kingdom" : (d.Kind == "sea" ? "Click on water" : "Click on land"),
                    Spawn = c => d.Kind == "cavalry" ? CavalrySystem.SpawnFor(c, d) : Spawner.SpawnMonster(c, d), Clear = c => Spawner.ClearMonsters(c)
                });
            }
            foreach (DungeonDef def in DungeonLibrary.All)
            {
                DungeonDef d = def;
                Register(new ContentEntry
                {
                    Id = "dungeon_" + def.Id, Category = ContentCategory.Monsters, Name = def.Name,
                    Description = "A dungeon ruled by " + Mfe.A(CreatureName(d.Boss)) + " with " + CreatureName(d.Minions[0]) + " minions. Its master guards treasure: "
                                  + string.Join(", ", Array.ConvertAll(d.Treasure, Goods.NameOf)).ToLowerInvariant() + ".",
                    Tooltip = "Dungeon of level " + def.MinLevel + "+. Amount raises its level.", IconPath = "MedievalFantasy/Icons/Buildings/" + def.Id,
                    Tags = new[] { "monster", "dungeon", "boss", d.Boss }, Target = "Click on land outside cities",
                    Spawn = c => Spawner.SpawnDungeon(c, d, false), Clear = c => Spawner.ClearMonsters(c)
                });
                Register(new ContentEntry
                {
                    Id = "boss_" + def.Id, Category = ContentCategory.Monsters, Name = def.BossNames[0],
                    Description = "The master of " + Mfe.A(def.Name) + ", alone and without a lair. A dangerous wandering boss.",
                    Tooltip = "Single boss monster. Amount = number of bosses.", IconPath = "MedievalFantasy/Icons/Bosses/boss_" + Math.Min(3, 1 + def.MinLevel / 2),
                    Tags = new[] { "monster", "boss", d.Boss }, Target = "Click on land",
                    Spawn = c => Spawner.SpawnDungeon(c, d, true), Clear = c => Spawner.ClearMonsters(c)
                });
            }
        }
    }
}
