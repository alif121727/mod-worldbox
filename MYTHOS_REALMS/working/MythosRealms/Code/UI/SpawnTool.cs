using System;

namespace MedievalFantasy
{
    /// <summary>
    /// The "Fantasy Realms Spawn Tool" god power. The spawn menu picks an entry, amount, rarity and mode, then
    /// selects this power; every click on the map spawns (or clears) that content at the clicked tile until the
    /// player picks another power. It behaves like any vanilla power (the camera can still be dragged).
    /// </summary>
    public static class SpawnTool
    {
        public const string PowerId = "mfe_spawn_tool";

        public static ContentEntry Selected { get; private set; }
        public static int Amount { get; private set; }
        public static int Rarity { get; private set; }
        public static bool ClearMode { get; private set; }

        private static GodPower _power;
        private static PowerButton _button;

        public static void Register()
        {
            if (AssetManager.powers.get(PowerId) != null) return;
            _power = new GodPower
            {
                id = PowerId,
                name = PowerId,
                path_icon = "MedievalFantasy/spawn_tool",
                can_drag_map = true,
                set_used_camera_drag_on_long_move = true,
                allow_unit_selection = false,
                click_action = new PowerActionWithID(OnClick)
            };
            AssetManager.powers.add(_power);
            Locale.Add(PowerId, "Fantasy Realms Spawn Tool");
            Locale.Add(PowerId + "_description", "Spawns the content chosen in the Fantasy Realms spawn menu where you click.");
        }

        /// <summary>The hidden power button used to select the tool (created with the tab).</summary>
        public static void SetButton(PowerButton pButton) { _button = pButton; }

        public static void Begin(ContentEntry pEntry, int pAmount, int pRarity, bool pClear)
        {
            if (pEntry == null) return;
            Selected = pEntry;
            Amount = Math.Max(1, pAmount);
            Rarity = pRarity;
            ClearMode = pClear && pEntry.CanClear;
            ScrollWindow.hideAllEvent(false);
            try
            {
                // clickPowerButton toggles: only press it when the tool is not already the selected power
                if (_button != null && !World.world.selected_buttons.isPowerSelected(_button)) World.world.selected_buttons.clickPowerButton(_button);
            }
            catch (Exception e)
            {
                MfeLog.Warn("could not select the spawn tool: " + e.Message);
            }
        }

        private static bool OnClick(WorldTile pTile, string pPowerId)
        {
            return Selected != null && Run(Selected, pTile, Amount, Rarity, ClearMode);
        }

        /// <summary>Spawn (or clear) one content entry at a map tile. Shared by the spawn tool and the spawn tabs.</summary>
        public static bool Run(ContentEntry pEntry, WorldTile pTile, int pAmount, int pRarity, bool pClear)
        {
            if (pTile == null || pEntry == null) return false;
            SpawnContext ctx = new SpawnContext
            {
                Tile = pTile, Amount = pAmount, Rarity = pRarity,
                City = pTile.zone != null ? pTile.zone.city : null,
                Unit = Spawner.NearestUnit(pTile, 3f)
            };
            if (ctx.City != null && !Mfe.IsAlive(ctx.City)) ctx.City = null;
            int done;
            try
            {
                done = pClear && pEntry.CanClear ? pEntry.Clear(ctx) : pEntry.Spawn(ctx);
            }
            catch (Exception e)
            {
                MfeLog.Warn("spawn of " + pEntry.Id + " failed: " + e);
                ctx.Result = "Could not spawn " + pEntry.Name + " here.";
                done = 0;
            }
            if (!string.IsNullOrEmpty(ctx.Result)) MfeLog.Info("spawn: " + ctx.Result); // no on-screen text
            return done > 0;
        }
    }
}
