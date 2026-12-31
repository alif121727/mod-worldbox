using System;
using System.Collections.Generic;
using System.Text;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using NeoModLoader.General.UI.Window;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalFantasy
{
    /// <summary>
    /// The "Fantasy Realms" tab in the god powers bar:
    ///   Spawn Menu (every piece of mod content) · Spawn Tool (re-arm the last choice) · Chronicle · Realm Overview.
    /// </summary>
    public static class MfeTab
    {
        public const string TabId = "mfe_tab";
        private const string GroupMain = "mfe_group_main";
        private const string GroupInfo = "mfe_group_info";
        /// <summary>The main tab (Spawn Menu, Spawn Tool, Chronicle, Heroes and Bounties, Realm Overview) is hidden.</summary>
        public const bool ShowMainTab = false;

        public static void Install()
        {
            SpawnTool.Register();
            FantasyContentRegistry.Build();
            Locale.Add(TabId, "Fantasy Realms");
            Locale.Add(TabId + "_description", "Guilds, castles, adventurers and dungeons. Spawn any Fantasy Realms content.");
            Locale.Add("mfe_spawn_menu", "Fantasy Realms");
            Locale.Add("mfe_chronicle", "Chronicle of the Realm");
            Locale.Add("mfe_realm", "Realm Overview");

            // v2.4.0: the main "Fantasy Realms" tab was removed at the user's request; everything it spawned is in the
            // FR Buildings and FR Units & Monsters tabs. Set ShowMainTab to true to bring it back.
            if (!ShowMainTab)
            {
                SpawnTabs.Install();
                BountyTab.Install();
                return;
            }
            PowersTab tab = TabManager.CreateTab(TabId, TabId, TabId + "_description", UiKit.Sprite("MedievalFantasy/Icons/Categories/tab"), TabId + "_description");
            tab.SetLayout(new List<string> { GroupMain, GroupInfo });

            PowerButton menu = PowerButtonCreator.CreateSimpleButton("mfe_open_spawn_menu", SpawnMenuWindow.Open, UiKit.Sprite("MedievalFantasy/Icons/Categories/spawn"), null, Vector2.zero);
            Describe("mfe_open_spawn_menu", "Spawn Menu", "Spawn any building, castle, guild, unit, weapon, armor, resource, item or monster added by Fantasy Realms.");
            tab.AddPowerButton(GroupMain, menu);

            PowerButton tool = PowerButtonCreator.CreateGodPowerButton(SpawnTool.PowerId, UiKit.Sprite("MedievalFantasy/Icons/Categories/all"), null, Vector2.zero);
            SpawnTool.SetButton(tool);
            tab.AddPowerButton(GroupMain, tool);

            PowerButton chronicle = PowerButtonCreator.CreateSimpleButton("mfe_open_chronicle", ChronicleWindow.Open, UiKit.Sprite("MedievalFantasy/Icons/Categories/chronicle"), null, Vector2.zero);
            Describe("mfe_open_chronicle", "Chronicle", "Recent deeds of the realm: guilds founded, castles raised, legendary items forged, dungeons cleared.");
            tab.AddPowerButton(GroupInfo, chronicle);

            PowerButton heroesBtn = PowerButtonCreator.CreateSimpleButton("mfe_open_heroes", HeroesWindow.Open, UiKit.Sprite("MedievalFantasy/Icons/Bounties/board"), null, Vector2.zero);
            Describe("mfe_open_heroes", "Heroes and Bounties", "Every hero (class, rank, gold, guild, what they are doing), hero parties, active bounties, raids, temples and fallen legends.");
            tab.AddPowerButton(GroupInfo, heroesBtn);
            Locale.Add(HeroesWindow.Id, "Heroes and Bounties");

            PowerButton realm = PowerButtonCreator.CreateSimpleButton("mfe_open_realm", RealmWindow.Open, UiKit.Sprite("MedievalFantasy/Icons/Categories/overview"), null, Vector2.zero);
            Describe("mfe_open_realm", "Realm Overview", "Kingdoms, castles, great cities, guilds and heroes of this world.");
            tab.AddPowerButton(GroupInfo, realm);

            tab.UpdateLayout();

            SpawnTabs.Install();
            BountyTab.Install();
        }

        private static void Describe(string pId, string pName, string pDescription)
        {
            Locale.Add(pId, pName);
            Locale.Add(pId + "_description", pDescription);
        }
    }

    /// <summary>A plain scrolling text window (Chronicle, Realm Overview).</summary>
    public abstract class TextWindow<T> : SingleAutoLayoutWindow<T> where T : TextWindow<T>
    {
        private Text _text;

        protected override void Init()
        {
            _text = UiKit.Label(transform, string.Empty, 7, TextAnchor.UpperLeft, UiKit.Parchment, 200f, 600f);
            _text.verticalOverflow = VerticalWrapMode.Overflow;
            _text.supportRichText = true;
            AddChild(_text.gameObject);
        }

        public override void OnNormalEnable()
        {
            base.OnNormalEnable();
            if (_text == null) return;
            string body;
            try { body = Build(); }
            catch (Exception e) { body = "Could not build this page: " + e.Message; }
            _text.text = body;
            LayoutElement layout = _text.GetComponent<LayoutElement>();
            layout.preferredHeight = Mathf.Max(60f, _text.preferredHeight + 10f);
            _text.rectTransform.sizeDelta = new Vector2(200f, layout.preferredHeight);
            UiKit.FitContent(ContentTransform);
        }

        protected abstract string Build();
    }

    public class ChronicleWindow : TextWindow<ChronicleWindow>
    {
        public const string Id = "mfe_chronicle";

        public static void Open()
        {
            if (Instance == null) CreateWindow(Id, Id);
            ScrollWindow.showWindow(Id);
        }

        protected override string Build()
        {
            if (Chronicle.Count == 0) return "Nothing noteworthy has happened yet. Let the world grow!";
            StringBuilder sb = new StringBuilder();
            foreach (string line in Chronicle.Entries) sb.AppendLine(line);
            return sb.ToString();
        }
    }

    public class RealmWindow : TextWindow<RealmWindow>
    {
        public const string Id = "mfe_realm";

        public static void Open()
        {
            if (Instance == null) CreateWindow(Id, Id);
            ScrollWindow.showWindow(Id);
        }

        protected override string Build()
        {
            if (!Mfe.WorldReady) return "No world loaded.";
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<color=#F3C25F>THE REALM</color>");
            sb.AppendLine("Adventurers: " + AdventurerSystem.All.Count + "   Quests done: " + QuestSystem.Completed + "   Archmages: " + MagicSystem.Archmages);
            sb.AppendLine("Items forged: " + SmithingSystem.ItemsForged + "   Caravans: " + TradeSystem.Caravans + "   Dungeons: " + DungeonSystem.Active.Count + " (cleared " + DungeonSystem.Cleared + ")");
            sb.AppendLine();

            List<Kingdom> kingdoms = new List<Kingdom>();
            foreach (Kingdom k in World.world.kingdoms.list) if (Mfe.IsAlive(k)) kingdoms.Add(k);
            kingdoms.Sort((a, b) => CastleSystem.Power(b).CompareTo(CastleSystem.Power(a)));
            sb.AppendLine("<color=#F3C25F>KINGDOMS</color>");
            for (int i = 0; i < Math.Min(12, kingdoms.Count); i++)
            {
                Kingdom k = kingdoms[i];
                int tier = CastleSystem.KingdomTier(k);
                sb.AppendLine(Mfe.Name(k) + " - power " + CastleSystem.Power(k) + ", " + k.countCities() + " cities, "
                              + (tier > 0 ? CastleLibrary.TierNames[tier] : "no castle") + ", " + SpecializationSystem.Names[(int)SpecializationSystem.Of(k)]);
            }
            sb.AppendLine();

            List<City> cities = new List<City>();
            foreach (City c in World.world.cities.list) if (Mfe.IsAlive(c)) cities.Add(c);
            cities.Sort((a, b) => b.getPopulationPeople().CompareTo(a.getPopulationPeople()));
            sb.AppendLine("<color=#F3C25F>GREAT CITIES</color>");
            for (int i = 0; i < Math.Min(10, cities.Count); i++)
            {
                City c = cities[i];
                StringBuilder guilds = new StringBuilder();
                foreach (GuildDef g in GuildLibrary.All)
                {
                    int level = GuildSystem.Level(c, g.Id);
                    if (level <= 0 || (g.Hidden && !ThievesSystem.Exposed(c))) continue;
                    if (guilds.Length > 0) guilds.Append(", ");
                    guilds.Append(g.Name.Replace(" Guild", "")).Append(' ').Append(level);
                    if (!GuildSystem.HasHall(c, g)) guilds.Append(" (no hall)");
                    else
                    {
                        int coffer = GuildSystem.Treasury(c, g.Id);
                        if (coffer > 0) guilds.Append(" (").Append(coffer).Append("g)");
                    }
                }
                sb.AppendLine(Mfe.Name(c) + " (" + CityTiers.NameOf(c) + ", " + c.getPopulationPeople() + " people)"
                              + (guilds.Length > 0 ? ": " + guilds : ""));
            }
            sb.AppendLine();

            List<Actor> heroes = new List<Actor>(AdventurerSystem.All);
            heroes.RemoveAll(a => !Mfe.IsAlive(a));
            heroes.Sort((a, b) => AdventurerSystem.Level(b).CompareTo(AdventurerSystem.Level(a)));
            sb.AppendLine("<color=#F3C25F>HEROES</color>");
            for (int i = 0; i < Math.Min(10, heroes.Count); i++)
            {
                Actor h = heroes[i];
                int level = AdventurerSystem.Level(h);
                sb.AppendLine(Mfe.Name(h) + " - level " + level + " " + AdventurerLibrary.RankFor(level).Name);
            }
            if (heroes.Count == 0) sb.AppendLine("No adventurers yet: cities need an Adventurer Guild.");
            return sb.ToString();
        }
    }

    public class HeroesWindow : TextWindow<HeroesWindow>
    {
        public const string Id = "mfe_heroes";

        public static void Open()
        {
            if (Instance == null) CreateWindow(Id, Id);
            ScrollWindow.showWindow(Id);
        }

        private static string Doing(Actor h)
        {
            if (h.isFighting()) return "fighting";
            if (TownLifeSystem.IsBusy(h)) return "in the arena / at a festival";
            if (PartySystem.InParty(h)) return "in a party";
            if (BountySystem.IsOnBounty(h)) return "on a bounty";
            if (HeroLifeSystem.IsBusy(h)) return "resting / shopping";
            if (h.isTask(AdventureSystem.TaskId)) return "adventuring";
            return "in town";
        }

        protected override string Build()
        {
            if (!Mfe.WorldReady) return "No world loaded.";
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<color=#F3C25F>BOUNTIES</color>  (claimed " + BountySystem.Claimed + ")");
            if (BountySystem.Active.Count == 0) sb.AppendLine("No bounties posted. Use the FR Bounties tab.");
            foreach (Bounty b in BountySystem.Active)
            {
                if (b.Done) continue;
                List<string> names = new List<string>();
                foreach (Actor h in b.Heroes) if (Mfe.IsAlive(h)) names.Add(Mfe.Name(h));
                sb.AppendLine(b.Type + " - " + b.Title + " - " + b.Reward + " gold - " + (names.Count > 0 ? string.Join(", ", names.ToArray()) : "no takers yet"));
            }
            sb.AppendLine();
            sb.AppendLine("<color=#F3C25F>PARTIES</color>  (formed " + PartySystem.Formed + ", victories " + PartySystem.Victories + ")");
            if (PartySystem.Active.Count == 0) sb.AppendLine("No parties on the road.");
            foreach (PartySystem.Party p in PartySystem.Active)
                sb.AppendLine(p.Names() + " - raiding the " + (p.Target != null ? p.Target.Name : "?"));
            sb.AppendLine();
            sb.AppendLine("<color=#F3C25F>RAIDS</color>  (" + DungeonSystem.Raids + " so far)");
            int raiding = 0;
            foreach (Dungeon d in DungeonSystem.Active)
                if (d.RaidTarget != null) { raiding++; sb.AppendLine("The " + d.Name + " (level " + d.Level + ") marches on " + Mfe.Name(d.RaidTarget) + " with " + d.Raiders.Count); }
            if (raiding == 0) sb.AppendLine("No war bands on the march.");
            sb.AppendLine();
            sb.AppendLine("<color=#F3C25F>HEROES</color>");
            List<Actor> heroes = new List<Actor>(AdventurerSystem.All);
            heroes.RemoveAll(a => !Mfe.IsAlive(a));
            heroes.Sort((a, b) => AdventurerSystem.Level(b).CompareTo(AdventurerSystem.Level(a)));
            for (int i = 0; i < Math.Min(30, heroes.Count); i++)
            {
                Actor h = heroes[i];
                string cls;
                h.data.get(AdventurerSystem.KeyClass, out cls, "?");
                AdventurerClass c = AdventurerLibrary.GetClass(cls);
                int level = AdventurerSystem.Level(h);
                sb.AppendLine(Mfe.Name(h) + " - " + (c != null ? AdventurerLibrary.ClassName(h) : cls) + ", level " + level + " " + AdventurerLibrary.RankFor(level).Name
                              + " - " + h.money + " gold - " + (h.hasCity() ? Mfe.Name(h.city) : "wanderer") + " - " + Doing(h));
            }
            if (heroes.Count == 0) sb.AppendLine("No heroes yet: cities need guild halls (or an Adventurer Guild).");
            sb.AppendLine();
            sb.AppendLine("<color=#F3C25F>TEMPLES</color>");
            int temples = 0;
            foreach (City city in World.world.cities.list)
            {
                if (!Mfe.IsAlive(city)) continue;
                string godId;
                city.data.get(GodLibrary.KeyGod, out godId, null);
                GodDef god = GodLibrary.Get(godId);
                if (god == null) continue;
                temples++;
                sb.AppendLine(Mfe.Name(city) + " worships " + god.Name + ", " + god.Title);
            }
            if (temples == 0) sb.AppendLine("No city has chosen a god yet.");
            sb.AppendLine();
            sb.AppendLine("<color=#F3C25F>HALL OF HEROES</color>");
            if (HallOfHeroes.Legends.Count == 0) sb.AppendLine("No legends have fallen yet.");
            foreach (string legend in HallOfHeroes.Legends) sb.AppendLine(legend);
            if (BloodMoonSystem.Active) { sb.AppendLine(); sb.AppendLine("<color=#E03040>The Blood Moon is up.</color>"); }
            return sb.ToString();
        }
    }
}
