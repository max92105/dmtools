using Controllers.Helpers;
using Data.Objects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Controllers.Controllers
{
    /// <summary>Feats (collection "feats"): the imported ones and your homebrew.</summary>
    public static class FeatsDataController
    {
        private const string Feats = "feats";

        public static List<Feat> LoadFeats()
        {
            using (var db = DatabaseHelper.GetDatabase())
                return db.GetCollection<Feat>(Feats).FindAll().OrderBy(f => f.Name).ToList();
        }

        /// <summary>Creates or updates a feat.</summary>
        public static void SaveFeat(Feat feat)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<Feat>(Feats).Upsert(feat);
        }

        public static void DeleteFeat(Guid featId)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<Feat>(Feats).Delete(featId);
        }
    }
}
