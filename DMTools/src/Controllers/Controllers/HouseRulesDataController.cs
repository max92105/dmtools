using Controllers.Helpers;
using Data.Objects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Controllers.Controllers
{
    /// <summary>House rules (collection "houseRules").</summary>
    public static class HouseRulesDataController
    {
        private const string HouseRules = "houseRules";

        public static List<HouseRule> LoadRules()
        {
            using (var db = DatabaseHelper.GetDatabase())
                return db.GetCollection<HouseRule>(HouseRules).FindAll().OrderBy(r => r.SortOrder).ThenBy(r => r.Title).ToList();
        }

        /// <summary>Creates or updates a rule.</summary>
        public static void SaveRule(HouseRule rule)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<HouseRule>(HouseRules).Upsert(rule);
        }

        /// <summary>Saves the order of the rules (their SortOrder becomes their position in the list).</summary>
        public static void SaveOrder(IList<HouseRule> rules)
        {
            using (var db = DatabaseHelper.GetDatabase())
            {
                var col = db.GetCollection<HouseRule>(HouseRules);
                for (int i = 0; i < rules.Count; i++)
                {
                    rules[i].SortOrder = i;
                    col.Update(rules[i]);
                }
            }
        }

        public static void DeleteRule(Guid ruleId)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<HouseRule>(HouseRules).Delete(ruleId);
        }
    }
}
