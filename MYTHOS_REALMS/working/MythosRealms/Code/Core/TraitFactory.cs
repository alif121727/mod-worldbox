namespace MedievalFantasy
{
    /// <summary>
    /// Creates ActorTraits the same way the game's own ActorTraitLibrary does, and registers their
    /// display name/description through NML's locale manager (key format "trait_&lt;id&gt;" / "trait_&lt;id&gt;_info").
    /// Traits made here are never inherited, never given at birth and never randomly acquired:
    /// this mod's systems decide who has them.
    /// </summary>
    public static class TraitFactory
    {
        public static void AddGroup(string pId, string pColor)
        {
            if (AssetManager.trait_groups.get(pId) != null) return;
            AssetManager.trait_groups.add(new ActorTraitGroupAsset
            {
                id = pId,
                name = "trait_group_" + pId,
                color = pColor
            });
        }

        public static ActorTrait Create(string pId, string pIcon, string pGroup, int pPriority)
        {
            return new ActorTrait
            {
                id = pId,
                path_icon = pIcon,
                group_id = pGroup,
                type = TraitType.Other,
                rarity = Rarity.R0_Normal,
                priority = pPriority,
                unlocked_with_achievement = false,
                needs_to_be_explored = false,
                show_for_unlockables_ui = true,
                rate_birth = 0,
                rate_inherit = 0,
                rate_acquire_grow_up = 0,
                spawn_random_trait_allowed = false,
                can_be_in_book = false,
                has_description_2 = false,
                can_be_given = true,
                can_be_removed = true,
                is_mutation_box_allowed = false,
                in_training_dummy_combat_pot = false,
                base_stats = new BaseStats()
            };
        }

        public static ActorTrait Add(ActorTrait pTrait, string pName, string pDescription)
        {
            if (AssetManager.traits.get(pTrait.id) != null) return AssetManager.traits.get(pTrait.id);
            AssetManager.traits.add(pTrait);
            if (pTrait.combat_actions_ids != null && pTrait.combat_actions_ids.Count > 0) pTrait.linkCombatActions();
            if (pTrait.spells_ids != null && pTrait.spells_ids.Count > 0) pTrait.linkSpells();
            Locale.Add("trait_" + pTrait.id, pName);
            Locale.Add("trait_" + pTrait.id + "_info", pDescription);
            return pTrait;
        }
    }
}
