using System;
using System.Collections.Generic;

namespace MedievalFantasy
{
    /// <summary>
    /// City storage for every <see cref="Good"/>.
    ///  * Goods with a vanilla resource id live in the city's real stockpiles (so vanilla citizens eat, trade and
    ///    build with them as usual, and the city window shows them).
    ///  * Mod-only goods are kept on the city's save data as "mfe_g_&lt;id&gt;" (saved with the world; ignored by the
    ///    game if the mod is removed).
    /// </summary>
    public static class Ledger
    {
        public const string KeyPrefix = "mfe_g_";
        public const int ModGoodCap = 999;

        private static readonly Dictionary<string, bool> _vanillaCache = new Dictionary<string, bool>();

        /// <summary>Does WorldBox have a resource with this id (bread, fish, cider...)?</summary>
        public static bool VanillaExists(string pResourceId)
        {
            if (string.IsNullOrEmpty(pResourceId)) return false;
            bool exists;
            if (_vanillaCache.TryGetValue(pResourceId, out exists)) return exists;
            exists = AssetManager.resources != null && AssetManager.resources.get(pResourceId) != null;
            _vanillaCache[pResourceId] = exists;
            return exists;
        }

        private static string VanillaOf(string pGood)
        {
            Good good = Goods.Get(pGood);
            string id = good != null ? good.VanillaId : null;
            return id != null && VanillaExists(id) ? id : null;
        }

        public static int Get(City pCity, string pGood)
        {
            if (!Mfe.IsAlive(pCity) || string.IsNullOrEmpty(pGood)) return 0;
            string vanilla = VanillaOf(pGood);
            if (vanilla != null) return pCity.getResourcesAmount(vanilla);
            int amount;
            pCity.data.get(KeyPrefix + pGood, out amount, 0);
            return amount;
        }

        public static bool Has(City pCity, string pGood, int pAmount)
        {
            return pAmount <= 0 || Get(pCity, pGood) >= pAmount;
        }

        /// <summary>Add goods; returns how many were actually stored.</summary>
        public static int Add(City pCity, string pGood, int pAmount)
        {
            if (!Mfe.IsAlive(pCity) || pAmount <= 0 || string.IsNullOrEmpty(pGood)) return 0;
            string vanilla = VanillaOf(pGood);
            if (vanilla != null)
            {
                if (!pCity.hasStockpiles()) return 0;
                int before = pCity.getResourcesAmount(vanilla);
                pCity.addResourcesToRandomStockpile(vanilla, pAmount);
                return Math.Max(0, pCity.getResourcesAmount(vanilla) - before);
            }
            int have = Get(pCity, pGood);
            int stored = Math.Min(pAmount, ModGoodCap - have);
            if (stored <= 0) return 0;
            pCity.data.set(KeyPrefix + pGood, have + stored);
            return stored;
        }

        /// <summary>Take goods if the city has enough; returns false (and takes nothing) otherwise.</summary>
        public static bool Take(City pCity, string pGood, int pAmount)
        {
            if (pAmount <= 0) return true;
            if (!Has(pCity, pGood, pAmount)) return false;
            string vanilla = VanillaOf(pGood);
            if (vanilla != null)
            {
                pCity.takeResource(vanilla, pAmount);
                return true;
            }
            pCity.data.set(KeyPrefix + pGood, Get(pCity, pGood) - pAmount);
            return true;
        }

        /// <summary>Take a whole bill of goods, or nothing at all.</summary>
        public static bool TakeAll(City pCity, IList<KeyValuePair<string, int>> pCost)
        {
            if (pCost == null) return true;
            for (int i = 0; i < pCost.Count; i++)
                if (!Has(pCity, pCost[i].Key, pCost[i].Value)) return false;
            for (int i = 0; i < pCost.Count; i++)
                Take(pCity, pCost[i].Key, pCost[i].Value);
            return true;
        }

        /// <summary>Total trade value of the city's mod-tracked goods (used by the economy overview).</summary>
        public static int Wealth(City pCity)
        {
            int total = 0;
            foreach (Good good in Goods.All) total += Get(pCity, good.Id) * good.Value;
            return total;
        }
    }
}
