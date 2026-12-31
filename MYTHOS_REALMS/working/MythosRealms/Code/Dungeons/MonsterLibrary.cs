using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalFantasy
{
    public sealed class MonsterDef
    {
        public string Id;
        public string Name;
        public string Description;
        /// <summary>Vanilla creature whose behaviour (AI, attacks, sounds, wild kingdom) is reused.</summary>
        public string Template;
        public string Dungeon;
        public bool Boss;
        public float Health, Damage, Armor, Speed;
        public string Weapon;
        /// <summary>Extra traits (e.g. fire magic for burning attacks).</summary>
        public string[] Traits = new string[0];
        /// <summary>Siege engine built by castles (see <see cref="SiegeSystem"/>): a machine, so it makes no animal sounds.</summary>
        public bool Siege;
        /// <summary>What the creature is for: "dungeon", "siege", "caravan", "cavalry", "wild", "sea" or "raider".</summary>
        public string Kind = "dungeon";
        /// <summary>No animal growls or roars (machines, cavalry).</summary>
        public bool Quiet;
        /// <summary>Species id whose cities raise this cavalry.</summary>
        public string Race;
        /// <summary>Id without the "mfe_mob_" prefix: the art folder and icon names use it.</summary>
        public string Key { get { return Id.StartsWith("mfe_mob_") ? Id.Substring("mfe_mob_".Length) : Id; } }
        public string Art { get { return "MedievalFantasy/Mobs/" + Camel(Key) + "/"; } }
        public string Icon { get { return "MedievalFantasy/Icons/Monsters/" + Key; } }

        private static string Camel(string pId)
        {
            string r = string.Empty;
            foreach (string p in pId.Split('_')) r += char.ToUpperInvariant(p[0]) + p.Substring(1);
            return r;
        }
    }

    /// <summary>
    /// Sixteen new dungeon creatures with their own sprites (GameResources/MedievalFantasy/Mobs/...): a minion and a
    /// boss for every dungeon. Each is a new ActorAsset cloned from a vanilla creature for its behaviour, then given
    /// its own texture sheet, name, icon and stats. The sheets are built from vanilla creature art (bodies, heads,
    /// hand markers) recoloured and customised per creature by Tools/art/mobs.py.
    /// </summary>
    public static class MonsterLibrary
    {
        public const string Prefix = "mfe_mob_";
        private static readonly List<MonsterDef> _all = new List<MonsterDef>();
        /// <summary>Bosses are drawn bigger, the way the game shows big units (base stat "scale"); mirrors Tools/art/mobs.py.</summary>
        private static readonly Dictionary<string, float> BossScale = new Dictionary<string, float>
        {
            // the hand-drawn bosses (Tools/art/hd_monsters.py) are already drawn 2-3x a unit, so they only get a light boost
            { "goblin_warchief", 1.05f }, { "spider_queen", 1.1f }, { "forgotten_king", 1.05f }, { "orc_warlord", 1.05f },
            { "bone_baron", 1.05f }, { "lich", 1.05f }, { "pit_fiend", 1.4f }, { "ember_wyrm", 1.0f },
            { "shadowflame", 1.6f }, { "troll_king", 1.05f }, { "swamp_hag", 1.0f }, { "abyssal_serpent", 1.05f },
            { "frost_giant", 1.1f }, { "minotaur", 1.05f },
            { "kraken", 1.4f }, { "sea_serpent", 1.05f }, { "ent", 1.05f }, { "wyvern", 1.0f }, { "pirate_captain", 1.2f },
        };
        private static readonly Dictionary<string, MonsterDef> _byId = new Dictionary<string, MonsterDef>();
        public static IList<MonsterDef> All { get { return _all; } }
        public static int Registered { get; private set; }

        static MonsterLibrary()
        {
            M("goblin", "Goblin", "skeleton", "goblin_cave", false, 60, 8, 1, 14, "mfe_w_dagger_copper", "A small, cunning cave raider with a rusty knife and a bad temper.");
            M("goblin_warchief", "Goblin Warchief", "skeleton", "goblin_cave", true, 260, 22, 4, 12, "mfe_w_battle_axe_iron", "The biggest, meanest goblin in the cave, crowned with scrap gold.");
            M("cave_spider", "Cave Spider", "wolf", "spider_cave", false, 50, 9, 0, 18, null, "A dog-sized spider that drops from the cave ceiling.");
            M("spider_queen", "Spider Queen", "bear", "spider_cave", true, 380, 26, 6, 10, null, "A monstrous broodmother guarding a nest of eggs.");
            M("ruin_wraith", "Ruin Wraith", "fire_skull", "ancient_ruins", false, 70, 10, 0, 16, null, "A restless spirit bound to the ruins of a forgotten empire.");
            M("forgotten_king", "Forgotten King", "skeleton", "ancient_ruins", true, 420, 30, 8, 10, "mfe_w_great_sword_steel", "The undying ruler of a lost kingdom, still wearing his ancient crown.");
            M("orc_raider", "Orc Raider", "skeleton", "orc_fortress", false, 110, 14, 3, 13, "mfe_w_battle_axe_iron", "A tusked brute of the orc warbands, eager for plunder.");
            M("orc_warlord", "Orc Warlord", "skeleton", "orc_fortress", true, 520, 34, 10, 11, "mfe_w_war_hammer_steel", "A towering orc chieftain in iron armor and a horned helm.");
            M("skeleton_knight", "Skeleton Knight", "skeleton", "abandoned_castle", false, 90, 12, 5, 12, "mfe_w_long_sword_iron", "The bones of a castle guard, still loyal to a dead lord.");
            M("bone_baron", "Bone Baron", "skeleton", "abandoned_castle", true, 480, 32, 12, 11, "mfe_w_long_sword_silver", "The undead lord of an abandoned castle, in a tattered purple cape.");
            M("ghoul", "Ghoul", "skeleton", "necromancer_tower", false, 80, 12, 1, 15, null, "A pale, clawed corpse-eater raised by necromancy.");
            M("lich", "Lich", "skeleton", "necromancer_tower", true, 450, 28, 6, 10, "mfe_w_mage_staff_wood", "A skeletal sorcerer in violet robes who cheated death with dark magic.", MagicLibrary.TraitId(MagicLibrary.Dark, 2));
            M("imp", "Imp", "fire_skull", "demon_dungeon", false, 60, 11, 0, 20, null, "A winged little demon that cackles as it burns.", MagicLibrary.TraitId(MagicLibrary.Fire, 1));
            M("pit_fiend", "Pit Fiend", "demon", "demon_dungeon", true, 700, 42, 12, 12, "flame_sword", "A great horned demon with burning hooves and leathery wings.", MagicLibrary.TraitId(MagicLibrary.Fire, 2));
            M("kobold", "Kobold", "skeleton", "dragon_cave", false, 55, 9, 2, 15, "mfe_w_spear_copper", "A small scaly dragon-worshipper that guards its master's hoard.");
            // ---- dungeons from other fiction and myth (Tools/art/mobs2.py) -----------------------------
            M("deep_goblin", "Deep Goblin", "skeleton", "deep_hold", false, 70, 10, 2, 15, "mfe_w_dagger_iron", "A pale-eyed goblin of the lightless deep, swarming out of the fallen dwarf halls.");
            M("shadowflame", "Shadowflame Demon", "demon", "deep_hold", true, 1100, 60, 16, 11, null, "A demon of shadow and flame woken in the depths by greedy miners. Its burning whip cracks like thunder.", MagicLibrary.TraitId(MagicLibrary.Fire, 2));
            M("cave_troll", "Cave Troll", "skeleton", "troll_bridge", false, 160, 16, 4, 10, "mfe_w_war_hammer_wood", "A hulking, long-nosed troll with a club and no manners. Demands a toll in meat.");
            M("troll_king", "Stone Troll King", "skeleton", "troll_bridge", true, 620, 36, 16, 9, "mfe_w_war_hammer_stone", "An ancient troll whose skin has turned to stone and moss. Sunlight only annoys him now.");
            M("coven_cultist", "Coven Cultist", "skeleton", "witch_hut", false, 65, 9, 1, 14, "mfe_w_dagger_copper", "A hooded servant of the swamp coven, brewing curses for its mistress.", MagicLibrary.TraitId(MagicLibrary.Nature, 1));
            M("swamp_hag", "Swamp Hag", "skeleton", "witch_hut", true, 400, 26, 5, 11, "mfe_w_mage_staff_wood", "A crooked witch whose hut walks on chicken legs. She trades curses for years of your life.", MagicLibrary.TraitId(MagicLibrary.Dark, 2));
            M("drowned_one", "Drowned One", "skeleton", "sunken_temple", false, 85, 11, 3, 13, "mfe_w_spear_bronze", "A fish-eyed cultist of the sunken temple, half man and half sea.");
            M("abyssal_serpent", "Abyssal Serpent", "bear", "sunken_temple", true, 850, 46, 12, 12, null, "A titanic sea serpent that dreams beneath the drowned temple. Its waking is an omen.", MagicLibrary.TraitId(MagicLibrary.Lightning, 1));
            M("draugr", "Draugr", "skeleton", "frost_barrow", false, 100, 13, 6, 12, "mfe_w_battle_axe_iron", "A frost-rimed dead warrior guarding the barrow, eyes burning with cold blue light.");
            M("frost_giant", "Frost Giant Jarl", "skeleton", "frost_barrow", true, 760, 44, 14, 10, "mfe_w_great_sword_steel", "A giant king of the frozen north, crowned in ice and wrapped in furs.", MagicLibrary.TraitId(MagicLibrary.Ice, 2));
            M("harpy", "Harpy", "fire_skull", "labyrinth", false, 60, 10, 0, 20, null, "A shrieking bird-woman that nests on the labyrinth walls.");
            M("minotaur", "Minotaur", "skeleton", "labyrinth", true, 680, 42, 12, 13, "mfe_w_battle_axe_bronze", "The bull-headed beast at the heart of the labyrinth. Few who enter find the way out.");
            // ---- mounted cavalry of every race (CavalrySystem; Tools/art/mobs3.py) ----------------------------
            C("cav_human", "Knight Cavalry", "human", 280, 28, 12, 22, "An armoured knight on a war horse, lance couched for the charge.");
            C("cav_elf", "Unicorn Rider", "elf", 230, 26, 6, 26, "An elven ranger riding a white unicorn, bow in hand.");
            C("cav_orc", "Wolf Rider", "orc", 250, 30, 6, 24, "An orc raider on a snarling grey warg.");
            C("cav_dwarf", "Goat Rider", "dwarf", 300, 26, 14, 18, "A dwarven warrior charging on a horned war goat.");
            C("cav_dark_knight", "Nightmare Knight", RaceLibrary.DarkKnight, 280, 30, 12, 22, "A Blood Knight on a black nightmare with a burning mane.");

            // ---- mythic creatures, sea threats and pirates --------------------------------------------------
            K("griffin", "Griffin", "wolf", "wild", 260, 26, 6, 20, null, "Half eagle, half lion: a proud hunter of the high hills.");
            K("pegasus", "Pegasus", "unicorn", "wild", 200, 14, 4, 24, null, "A winged white horse that grazes on mountain meadows.");
            K("ent", "Ent", "bear", "wild", 700, 36, 18, 6, null, "An ancient walking tree, shepherd of the deep forest. Slow to anger, terrible when roused.", MagicLibrary.TraitId(MagicLibrary.Nature, 2));
            K("wyvern", "Wyvern", "bear", "wild", 420, 34, 8, 16, null, "A two-legged winged drake with a venomous tail.");
            K("phoenix", "Phoenix", "wolf", "wild", 380, 30, 6, 22, null, "A firebird reborn from its own ashes.", MagicLibrary.TraitId(MagicLibrary.Fire, 2));
            K("kraken", "Kraken", "piranha", "sea", 1200, 55, 14, 12, null, "A colossal squid that drags ships beneath the waves.");
            K("sea_serpent", "Sea Serpent", "piranha", "sea", 700, 40, 10, 18, null, "A great finned serpent that coils around boats.");
            K("pirate", "Pirate", "skeleton", "raider", 110, 14, 3, 15, "mfe_w_short_sword_iron", "A sea raider in a striped shirt with a cutlass and an eye patch.");
            K("pirate_captain", "Pirate Captain", "skeleton", "raider", 420, 30, 8, 14, "mfe_w_rapier_gold", "A dread pirate captain in a red coat and tricorn hat, with a parrot.");
            S("caravan", "Trade Caravan", 260, 4, 4, 9, "A merchant's covered wagon carrying goods between cities. Bandits love it.");
            _all[_all.Count - 1].Kind = "caravan";

            S("siege_ram", "Siege Ram", 650, 55, 14, 5, "A roofed battering ram on wheels, rolled out of a castle to break enemy walls.");
            S("ballista", "Ballista", 340, 30, 6, 6, "A giant crossbow on wheels. Its iron bolts skewer soldiers and splinter gates from afar.");
            S("catapult", "Catapult", 420, 40, 6, 4, "A torsion catapult that hurls boulders over castle walls.");
            S("mangonel", "Mangonel", 400, 34, 8, 4, "A dwarf-banded throwing engine that lobs burning pots of oil, setting whole streets ablaze.");
            S("trebuchet", "Trebuchet", 560, 70, 6, 3, "A towering counterweight engine. Its great stones fly farther than any castle can shoot back.");
            M("ember_wyrm", "Ember Wyrm", "bear", "dragon_cave", true, 900, 50, 14, 12, null, "A young fire drake with glowing scales and ember breath.", MagicLibrary.TraitId(MagicLibrary.Fire, 2));
        }

        private static void M(string pId, string pName, string pTemplate, string pDungeon, bool pBoss, float pHealth, float pDamage, float pArmor, float pSpeed,
            string pWeapon, string pDesc, params string[] pTraits)
        {
            MonsterDef def = new MonsterDef
            {
                Id = "mfe_mob_" + pId, Name = pName, Template = pTemplate, Dungeon = pDungeon, Boss = pBoss, Health = pHealth, Damage = pDamage,
                Armor = pArmor, Speed = pSpeed, Weapon = pWeapon, Description = pDesc, Traits = pTraits
            };
            _all.Add(def);
            _byId[def.Id] = def;
        }

        private static void S(string pId, string pName, float pHealth, float pDamage, float pArmor, float pSpeed, string pDesc)
        {
            M(pId, pName, "bear", null, false, pHealth, pDamage, pArmor, pSpeed, null, pDesc);
            MonsterDef def = _all[_all.Count - 1];
            def.Siege = true;
            def.Quiet = true;
            def.Kind = "siege";
        }

        /// <summary>Cavalry: a mount and its rider as one unit, raised by cities of one race.</summary>
        private static void C(string pId, string pName, string pRace, float pHealth, float pDamage, float pArmor, float pSpeed, string pDesc)
        {
            M(pId, pName, "wolf", null, false, pHealth, pDamage, pArmor, pSpeed, null, pDesc);
            MonsterDef def = _all[_all.Count - 1];
            def.Kind = "cavalry";
            def.Quiet = true;
            def.Race = pRace;
        }

        private static void K(string pId, string pName, string pTemplate, string pKind, float pHealth, float pDamage, float pArmor, float pSpeed,
            string pWeapon, string pDesc, params string[] pTraits)
        {
            M(pId, pName, pTemplate, null, false, pHealth, pDamage, pArmor, pSpeed, pWeapon, pDesc, pTraits);
            _all[_all.Count - 1].Kind = pKind;
        }

        public static IEnumerable<MonsterDef> OfKind(string pKind)
        {
            foreach (MonsterDef d in _all) if (d.Kind == pKind) yield return d;
        }

        public static MonsterDef Get(string pId)
        {
            MonsterDef def;
            return pId != null && _byId.TryGetValue(pId, out def) ? def : null;
        }

        public static MonsterDef BossOf(string pDungeon)
        {
            foreach (MonsterDef d in _all) if (d.Dungeon == pDungeon && d.Boss) return d;
            return null;
        }

        public static MonsterDef MinionOf(string pDungeon)
        {
            foreach (MonsterDef d in _all) if (d.Dungeon == pDungeon && !d.Boss) return d;
            return null;
        }

        public static void Register()
        {
            foreach (MonsterDef def in _all)
            {
                try { if (Create(def)) Registered++; }
                catch (Exception e) { MfeLog.Warn("monster " + def.Id + " failed: " + e.Message); }
            }
            MfeLog.Info("monsters registered: " + Registered + " / " + _all.Count);
        }

        private static bool Create(MonsterDef pDef)
        {
            if (AssetManager.actor_library.get(pDef.Id) != null) return true;
            ActorAsset template = AssetManager.actor_library.get(pDef.Template);
            if (template == null) { MfeLog.Warn("monster template missing: " + pDef.Template); return false; }
            ActorAsset a = AssetManager.actor_library.clone(pDef.Id, pDef.Template);
            // runtime-only fields are not copied by clone()
            a.units = new HashSet<Actor>();
            a.color = template.color;
            a.spells = template.spells;
            a.has_override_sprite = false;
            a.has_override_avatar_frames = false;
            a.has_avatar_prefab = false;
            a.architecture_asset = null;

            a.name_locale = pDef.Id;
            a.icon = "MedievalFantasy/mobs/" + pDef.Key;
            a.texture_id = pDef.Id;
            a.has_baby_form = false;
            a.can_turn_into_zombie = false;
            a.zombie_auto_asset = false;
            a.unit_other = true;
            a.civ = false;
            a.has_skin = false;
            a.animation_walk = ActorAnimationSequences.walk_0_3;
            a.animation_swim = ActorAnimationSequences.swim_0_3;
            a.animation_idle = ActorAnimationSequences.walk_0;
            if (pDef.Quiet)
            {
                // machines: no growls, roars or footsteps from the creature they were cloned from, just wood being hit
                a.sound_idle = null;
                a.sound_idle_loop = null;
                a.sound_spawn = null;
                a.sound_death = null;
                a.sound_attack = null;
                a.sound_hit = "event:/SFX/HIT/HitWood";
            }

            ActorTextureSubAsset tex = new ActorTextureSubAsset(pDef.Art, false);
            ActorTextureSubAsset old = template.texture_asset;
            if (old != null)
            {
                tex.shadow = old.shadow;
                tex.shadow_texture = old.shadow_texture;
                tex.shadow_texture_egg = old.shadow_texture_egg;
                tex.shadow_texture_baby = old.shadow_texture_baby;
                tex.shadow_sprite = old.shadow_sprite;
                tex.shadow_size = old.shadow_size;
                tex.shadow_sprite_egg = old.shadow_sprite_egg;
                tex.shadow_size_egg = old.shadow_size_egg;
                tex.shadow_sprite_baby = old.shadow_sprite_baby;
                tex.shadow_size_baby = old.shadow_size_baby;
                tex.prevent_unconscious_rotation = old.prevent_unconscious_rotation;
            }
            tex.texture_path_main = pDef.Art + "main";
            Sprite[] sheet = null;
            try { sheet = SpriteTextureLoader.getSpriteList(tex.texture_path_main, true); }
            catch { sheet = null; }
            if (sheet == null || sheet.Length == 0)
            {
                // never leave a creature without frames: the renderer would fail every frame
                MfeLog.Warn("monster art missing for " + pDef.Id + " at " + tex.texture_path_main + "; using the " + pDef.Template + " look");
                tex = old;
            }
            a.texture_asset = tex;

            a.base_stats = template.base_stats != null ? (BaseStats)template.base_stats.Clone() : new BaseStats();
            a.base_stats["health"] = pDef.Health;
            a.base_stats["damage"] = pDef.Damage;
            a.base_stats["armor"] = pDef.Armor;
            a.base_stats["speed"] = pDef.Speed;
            float mul, baseScale = a.base_stats["scale"];
            if (BossScale.TryGetValue(pDef.Key, out mul) && baseScale > 0f) a.base_stats["scale"] = baseScale * mul;
            if (!string.IsNullOrEmpty(pDef.Weapon) && AssetManager.items.get(pDef.Weapon) != null && template.use_items)
                a.default_weapons = new[] { pDef.Weapon };
            else if (!template.use_items)
                a.default_weapons = null;
            if (a.traits == null) a.traits = new List<string>();
            foreach (string t in pDef.Traits)
                if (AssetManager.traits.get(t) != null && !a.traits.Contains(t)) a.traits.Add(t);

            Locale.Add(pDef.Id, pDef.Name);
            Locale.Add(pDef.Id + "_description", pDef.Description);
            return true;
        }

        /// <summary>Load every monster sheet on the main thread so spawning never loads resources mid-frame.</summary>
        public static void Warm()
        {
            foreach (MonsterDef def in _all)
            {
                ActorAsset a = AssetManager.actor_library.get(def.Id);
                if (a == null || a.texture_asset == null) continue;
                try
                {
                    ActorAnimationLoader.getAnimationContainer(a.texture_asset.texture_path_main, a, null, null);
                    a.texture_asset.loadShadow();
                }
                catch (Exception e) { MfeLog.Warn("monster sprites for " + def.Id + ": " + e.Message); }
            }
        }
    }
}
