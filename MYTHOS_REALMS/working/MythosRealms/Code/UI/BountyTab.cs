using System;
using System.Collections.Generic;
using NeoModLoader.General;
using NeoModLoader.General.UI.Tab;
using UnityEngine;

namespace MedievalFantasy
{
    /// <summary>
    /// "FR Bounties" power tab (Majesty-style reward flags):
    ///   Attack Bounty · Explore Bounty · Defend Bounty   pick one, then click the map
    ///   Bounty Reward   click to cycle 50 → 100 → 250 → 500 → 1000 gold (applies to new bounties)
    ///   Withdraw Bounty click near a flag to cancel it
    /// </summary>
    public static class BountyTab
    {
        public const string TabId = "mfe_tab_bounties";
        private const string GroupPlace = "mfe_grp_bounty_place";
        private const string GroupManage = "mfe_grp_bounty_manage";
        private const string RewardButtonId = "mfe_bounty_reward";

        private static readonly Dictionary<string, Func<WorldTile, bool>> _actions = new Dictionary<string, Func<WorldTile, bool>>();
        private static readonly Dictionary<string, Sprite> _icons = new Dictionary<string, Sprite>();
        private static PowerButton _rewardButton;
        private static float _lastClick;

        public static void Install()
        {
            Locale.Add(TabId, "FR Bounties");
            Locale.Add(TabId + "_description", "Post gold bounties like a Majesty monarch. Heroes decide for themselves whether the reward is worth the danger.");
            PowersTab tab = TabManager.CreateTab(TabId, TabId, TabId + "_description", Icon("tab"), TabId + "_description");
            tab.SetLayout(new List<string> { GroupPlace, GroupManage });

            Add(tab, GroupPlace, "mfe_bounty_attack", "attack", "Attack Bounty",
                "Click a monster, a unit or a dungeon. The hero who slays it claims the reward.",
                t => BountySystem.Place(BountyType.Attack, t));
            Add(tab, GroupPlace, "mfe_bounty_explore", "explore", "Explore Bounty",
                "Click any spot. The first hero to reach it claims the reward (and may discover a hidden dungeon).",
                t => BountySystem.Place(BountyType.Explore, t));
            Add(tab, GroupPlace, "mfe_bounty_defend", "defend", "Defend Bounty",
                "Click a place to guard. Heroes keep watch for a while, earn a share for every enemy slain nearby and split the reward at the end.",
                t => BountySystem.Place(BountyType.Defend, t));

            _rewardButton = PowerButtonCreator.CreateSimpleButton(RewardButtonId, CycleReward, Icon("reward_" + (BountySystem.RewardLevel + 1)), null, Vector2.zero);
            tab.AddPowerButton(GroupManage, _rewardButton);
            DescribeReward();

            Add(tab, GroupManage, "mfe_bounty_remove", "remove", "Withdraw Bounty",
                "Click near a bounty flag to withdraw it. No reward is paid.",
                BountySystem.RemoveNear);

            tab.UpdateLayout();
        }

        private static void Add(PowersTab pTab, string pGroup, string pId, string pIcon, string pName, string pDescription, Func<WorldTile, bool> pAction)
        {
            try
            {
                Sprite icon = Icon(pIcon);
                if (icon == null) return;
                _icons[pId] = icon;
                if (AssetManager.powers.get(pId) == null)
                {
                    GodPower power = new GodPower
                    {
                        id = pId,
                        name = pId,
                        path_icon = "MedievalFantasy/spawn_tool",
                        can_drag_map = true,
                        click_action = new PowerActionWithID(OnClick)
                    };
                    AssetManager.powers.add(power);
                }
                _actions[pId] = pAction;
                Locale.Add(pId, pName);
                Locale.Add(pId + "_description", pDescription);
                pTab.AddPowerButton(pGroup, PowerButtonCreator.CreateGodPowerButton(pId, icon, null, Vector2.zero));
            }
            catch (Exception e)
            {
                MfeLog.Warn("bounty button " + pId + " failed: " + e.Message);
            }
        }

        private static bool OnClick(WorldTile pTile, string pPowerId)
        {
            Func<WorldTile, bool> action;
            if (pPowerId == null || !_actions.TryGetValue(pPowerId, out action)) return false;
            // one bounty per click, even if the mouse is held
            if (Time.unscaledTime - _lastClick < 0.4f) return false;
            _lastClick = Time.unscaledTime;
            try { return action(pTile); }
            catch (Exception e) { MfeLog.Throttled("bounty power", e); return false; }
        }

        private static void CycleReward()
        {
            BountySystem.RewardLevel = (BountySystem.RewardLevel + 1) % BountySystem.Rewards.Length;
            Sprite icon = Icon("reward_" + (BountySystem.RewardLevel + 1));
            if (_rewardButton != null && _rewardButton.icon != null && icon != null) _rewardButton.icon.sprite = icon;
            DescribeReward();
        }

        private static void DescribeReward()
        {
            string name = "Bounty Reward: " + BountySystem.Reward + " gold";
            string desc = "Gold paid for each new bounty. Bigger rewards draw more heroes, from farther away, and tempt veterans. Click to change (50, 100, 250, 500, 1000).";
            Locale.Add(RewardButtonId, name);
            Locale.Add(RewardButtonId + "_description", desc);
            try
            {
                LM.AddToCurrentLocale(RewardButtonId, name);
                LM.AddToCurrentLocale(RewardButtonId + "_description", desc);
            }
            catch (Exception e) { MfeLog.Throttled("bounty reward text", e); }
        }

        public static Sprite Icon(string pName)
        {
            return UiKit.Sprite("MedievalFantasy/Icons/Bounties/" + pName) ?? UiKit.Sprite("MedievalFantasy/Icons/Categories/spawn");
        }

        /// <summary>Selected-power icon in the toolbar (our icons don't live under ui/Icons).</summary>
        [HarmonyLib.HarmonyPatch(typeof(GodPower), "getIconSprite")]
        internal static class IconPatch
        {
            private static bool Prefix(GodPower __instance, ref Sprite __result)
            {
                Sprite icon;
                if (__instance == null || __instance.id == null || !_icons.TryGetValue(__instance.id, out icon) || icon == null) return true;
                __result = icon;
                return false;
            }
        }
    }
}
