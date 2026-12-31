using System.Text;
using UnityEngine;

namespace MedievalFantasy
{
    /// <summary>
    /// Diagnostic: logs the pixel size, pivot and fundament of vanilla building sprites so custom art can be authored at the
    /// right scale. Runs once per world load when the "Diagnostics" setting is on (see MfeConfig.Diagnostics).
    /// </summary>
    internal static class SpriteProbe
    {
        private static bool _done;

        public static void Run()
        {
            if (_done) return;
            _done = true;
            try
            {
                string[] ids =
                {
                    "house_human_0", "house_human_3", "watch_tower_human", "barracks_human", "hall_human_0", "hall_human_2", "temple_human",
                    "library_human", "market_human", "windmill_human_0", "statue", "tent_human", "mine", "stockpile", "bonfire",
                    "house_elf_0", "watch_tower_elf", "hall_elf_0", "house_dwarf_0", "watch_tower_dwarf", "hall_dwarf_0",
                    "house_orc_0", "watch_tower_orc", "hall_orc_0", "wall_human", "gate_human"
                };
                StringBuilder sb = new StringBuilder("sprite probe:");
                foreach (BuildingAsset asset in AssetManager.buildings.list)
                {
                    if (asset == null || asset.isTemplateAsset()) continue;
                    if (asset.id.StartsWith("mfe_")) continue;
                    asset.checkSpritesAreLoaded();
                    BuildingSprites bs = asset.building_sprites;
                    string line = "\n  " + asset.id + " path=" + (string.IsNullOrEmpty(asset.sprite_path) ? asset.main_path + asset.id : asset.sprite_path)
                                  + " fund=" + (asset.fundament == null ? "-" : asset.fundament.left + "," + asset.fundament.right + "," + asset.fundament.top + "," + asset.fundament.bottom)
                                  + " shadow=" + asset.shadow + " tower=" + asset.tower;
                    if (bs != null && bs.animation_data.Count > 0 && bs.animation_data[0] != null && bs.animation_data[0].main != null && bs.animation_data[0].main.Length > 0)
                    {
                        Sprite s = bs.animation_data[0].main[0];
                        line += " main0 rect=" + s.rect.width + "x" + s.rect.height + " pivot=" + s.pivot.x + "," + s.pivot.y + " ppu=" + s.pixelsPerUnit
                                + " frames=" + bs.animation_data[0].main.Length + " variants=" + bs.animation_data.Count;
                    }
                    else line += " (no main sprite)";
                    sb.Append(line);
                }
                MfeLog.Info(sb.ToString());
            }
            catch (System.Exception e) { MfeLog.Warn("sprite probe failed: " + e.Message); }
        }
    }
}
