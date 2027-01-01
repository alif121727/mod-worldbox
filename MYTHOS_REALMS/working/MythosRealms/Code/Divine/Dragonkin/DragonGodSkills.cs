using System;
using UnityEngine;

namespace DivineGodMod
{
    /// <summary>The Dragon God's six unlimited techniques. They fire from the
    /// Dragon God's attacks and from six dedicated power buttons.</summary>
    public static class DragonGodSkills
    {
        public static readonly string[] Ids =
        {
            "cataclysm_breath", "divine_roar", "dragon_god_wrath",
            "creation_roar", "oblivion_domain", "dragon_god_judgment"
        };

        public static readonly string[] DisplayNames =
        {
            "Cataclysm Breath", "Divine Roar", "Dragon God Wrath",
            "Creation Roar", "Oblivion Domain", "Dragon God Judgment"
        };

        public static bool TriggerSkill(int index, Vector2 position)
        {
            if (index < 1 || index > Ids.Length)
            {
                Main.LogWarning("Dragon God skill index out of range: " + index);
                return false;
            }
            if (World.world == null)
            {
                return false;
            }
            WorldTile tile = World.world.GetTile((int)position.x, (int)position.y);
            if (tile == null)
            {
                Main.LogWarning("Dragon God skill skipped: no tile at " + position.x + "," + position.y);
                return false;
            }
            return TriggerAt(tile, Ids[index - 1]);
        }

        public static void OnAttack(Actor self, Actor target, string elementId)
        {
            if (self == null || target == null || target.current_tile == null) return;
            try
            {
                Main.LogDebug("Dragon God attack: self=" + self.id + " target=" + target.id
                    + " element=" + elementId);
                // Skill 1 always replaces the ordinary breath.
                CataclysmBreath(self, target, elementId);
                if (Randy.randomChance(0.35f))
                {
                    string skill = Ids[Randy.randomInt(1, Ids.Length)];
                    Trigger(self, target, skill, elementId);
                }
            }
            catch (Exception e)
            {
                Main.LogWarning("Dragon God skill skipped: " + e.Message);
            }
        }

        public static bool TriggerAt(WorldTile tile, string skillId)
        {
            Actor dragon = FindDragonGod(tile, 30f);
            if (dragon == null)
            {
                Main.LogWarning("Dragon God skill skipped: no Dragon God near the click");
                return false;
            }
            Trigger(dragon, null, skillId, DragonkinVisual.ElementOf(dragon));
            return true;
        }

        private static void Trigger(Actor self, Actor target, string skillId, string elementId)
        {
            if (self == null || self.current_tile == null) return;
            WorldTile at = target != null && target.current_tile != null ? target.current_tile : self.current_tile;
            switch (skillId)
            {
                case "cataclysm_breath":
                    CataclysmBreath(self, target, elementId);
                    break;
                case "divine_roar":
                    DivineEffects.AreaBlast(at, 15f, 120f, self);
                    DivineEffects.ApplyStatusArea(at, 15f, "fear");
                    DivineEffects.ApplyStatusArea(at, 15f, "stun");
                    break;
                case "dragon_god_wrath":
                    DivineEffects.AreaBlast(at, 12f, 250f, self);
                    break;
                case "creation_roar":
                    DragonkinSummoner.Summon(DragonkinRanks.Adult, string.IsNullOrEmpty(elementId) ? "fire" : elementId, at);
                    break;
                case "oblivion_domain":
                    DivineEffects.AreaBlast(at, 10f, 100f, self);
                    DivineEffects.HealArea(at, self);
                    break;
                case "dragon_god_judgment":
                    DivineEffects.LightningStrike(at, 10, self);
                    DivineEffects.AreaBlast(at, 10f, 300f, self);
                    break;
            }
            Main.LogInfo("Dragon God skill: " + skillId);
        }

        private static void CataclysmBreath(Actor self, Actor target, string elementId)
        {
            if (target == null || target.current_tile == null) return;
            DivineEffects.AreaBlast(target.current_tile, 6f, 300f, self);
            DragonkinVisual.ApplyAttackVisual(self, target, elementId);
        }

        private static Actor FindDragonGod(WorldTile tile, float radius)
        {
            if (tile == null) return null;
            try
            {
                foreach (Actor actor in Finder.getUnitsFromChunk(tile, 1, radius))
                {
                    if (actor != null && actor.isAlive() && actor.hasTrait("dragon_god_immortal"))
                    {
                        return actor;
                    }
                }
            }
            catch (Exception) { }
            return null;
        }
    }
}
