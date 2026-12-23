using Controllers.Helpers;
using Data.Objects;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Controllers.Controllers
{
    /// <summary>Classes and subclasses (collections "classes", "subclasses"): the imported ones and your homebrew.</summary>
    public static class ClassesDataController
    {
        private const string Classes = "classes";
        private const string Subclasses = "subclasses";

        public static List<CharacterClass> LoadClasses()
        {
            using (var db = DatabaseHelper.GetDatabase())
                return db.GetCollection<CharacterClass>(Classes).FindAll().OrderBy(c => c.Name).ThenBy(c => c.Source).ToList();
        }

        public static List<Subclass> LoadSubclasses()
        {
            using (var db = DatabaseHelper.GetDatabase())
                return db.GetCollection<Subclass>(Subclasses).FindAll().OrderBy(s => s.Name).ToList();
        }

        /// <summary>Creates or updates a class.</summary>
        public static void SaveClass(CharacterClass cls)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<CharacterClass>(Classes).Upsert(cls);
        }

        /// <summary>Deletes the class and all its subclasses.</summary>
        public static void DeleteClass(Guid classId)
        {
            using (var db = DatabaseHelper.GetDatabase())
            {
                db.GetCollection<Subclass>(Subclasses).DeleteMany(s => s.ClassId == classId);
                db.GetCollection<CharacterClass>(Classes).Delete(classId);
            }
        }

        /// <summary>Creates or updates a subclass.</summary>
        public static void SaveSubclass(Subclass subclass)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<Subclass>(Subclasses).Upsert(subclass);
        }

        public static void DeleteSubclass(Guid subclassId)
        {
            using (var db = DatabaseHelper.GetDatabase())
                db.GetCollection<Subclass>(Subclasses).Delete(subclassId);
        }
    }
}
