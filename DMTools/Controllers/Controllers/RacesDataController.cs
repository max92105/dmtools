using Controllers.Helpers;
using Data.Objects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Controllers.Controllers
{
    /// <summary>Race Points system (collections "races", "raceTraits").</summary>
    public static class RacesDataController
    {
        private const string Races = "races";
        private const string Traits = "raceTraits";

        public static List<Race> LoadRaces()
        {
            using (var db = DatabaseHelper.GetDatabase())
                return db.GetCollection<Race>(Races).FindAll().OrderBy(r => r.SortOrder).ThenBy(r => r.Name).ToList();
        }

        public static List<RaceTrait> LoadTraits()
        {
            using (var db = DatabaseHelper.GetDatabase())
                return db.GetCollection<RaceTrait>(Traits).FindAll().OrderBy(t => t.SortOrder).ThenBy(t => t.Name).ToList();
        }

        public static void SaveRace(Race race)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<Race>(Races).Upsert(race);
        }

        /// <summary>Deletes the race and all its traits.</summary>
        public static void DeleteRace(Guid raceId)
        {
            using (var db = DatabaseHelper.GetDatabase())
            {
                db.GetCollection<RaceTrait>(Traits).DeleteMany(t => t.RaceId == raceId);
                db.GetCollection<Race>(Races).Delete(raceId);
            }
        }

        public static void SaveTrait(RaceTrait trait)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<RaceTrait>(Traits).Upsert(trait);
        }

        public static void DeleteTrait(Guid traitId)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<RaceTrait>(Traits).Delete(traitId);
        }
    }
}
