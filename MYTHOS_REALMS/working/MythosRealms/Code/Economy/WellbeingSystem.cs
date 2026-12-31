namespace MedievalFantasy
{
    /// <summary>
    /// Small quality-of-life effects of a living medieval city, applied during the shared unit pass:
    ///  * wounded fighters drink a Healing Potion from the city stores (made by alchemists);
    ///  * casters with low mana drink a Mana Potion;
    ///  * taverns, inns and festival grounds occasionally lift the mood of citizens (no fireworks);
    ///  * priests and healers sometimes cure the sick.
    /// </summary>
    public sealed class WellbeingSystem : IUnitVisitor
    {
        public bool Enabled { get { return MfeConfig.Economy; } }

        public void BeginPass() { }
        public void EndPass() { }

        public void Visit(Actor pActor)
        {
            if (pActor.isBaby()) return;
            City city = pActor.city;

            int max = pActor.getMaxHealth();
            if (max > 0 && pActor.getHealth() < max / 2 && (pActor.isWarrior() || AdventurerSystem.IsAdventurer(pActor)))
            {
                if (Ledger.Take(city, Goods.HealingPotion, 1)) pActor.restoreHealthPercent(0.5f);
            }

            if (MfeConfig.Magic && MagicSystem.IsCaster(pActor) && pActor.getMana() < pActor.getMaxMana() / 4 && Mfe.Chance(0.3f))
            {
                if (Ledger.Take(city, Goods.ManaPotion, 1)) pActor.restoreMana(pActor.getMaxMana() / 2);
            }

            int fun = FantasyBuildings.Count(city, FantasyBuildings.Tavern) + FantasyBuildings.Count(city, FantasyBuildings.Inn)
                      + FantasyBuildings.Count(city, FantasyBuildings.FestivalGround) * 2;
            // A quiet mood lift. (Not the vanilla "festive_spirit" status: units with it launch fireworks over the city.)
            if (fun > 0 && Mfe.Chance(0.004f * fun)) pActor.setHappiness(pActor.getHappiness() + 5, true);

            if (pActor.hasStatus("cough") || pActor.hasStatus("ash_fever"))
            {
                int healers = ProfessionSystem.Count(city, ProfessionLibrary.Healer) + ProfessionSystem.Count(city, ProfessionLibrary.Priest);
                if (healers > 0 && Mfe.Chance(0.05f * healers))
                {
                    pActor.finishStatusEffect("cough");
                    pActor.finishStatusEffect("ash_fever");
                }
            }
        }
    }
}
