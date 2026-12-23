using Data.Objects;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace DMTools.Helpers
{
    /// <summary>Shows / edits a class table (levels 1-20) in a DataGrid, through a DataTable.</summary>
    public static class ClassTableHelper
    {
        public static readonly string[] SlotLevels = { "1st", "2nd", "3rd", "4th", "5th", "6th", "7th", "8th", "9th" };

        public static int ProficiencyBonus(int level) => 2 + (Math.Max(1, level) - 1) / 4;

        /// <summary>Grid column key of the class table column at <paramref name="index"/>.</summary>
        public static string Key(int index) => "c" + index;

        /// <summary>
        /// Fills <paramref name="grid"/>: Level, [Proficiency Bonus, Features,] then one column per class table column.
        /// Editable when <paramref name="editBoxStyle"/> is given (the Level column never is).
        /// </summary>
        public static DataTable Fill(DataGrid grid, IList<ClassTableColumn> columns, IEnumerable<ClassFeature> features = null,
            Style editBoxStyle = null)
        {
            bool showFeatures = features != null;
            var table = new DataTable();
            table.Columns.Add("Level", typeof(string));
            if (showFeatures)
            {
                table.Columns.Add("Prof", typeof(string));
                table.Columns.Add("Features", typeof(string));
            }
            for (int i = 0; i < columns.Count; i++) table.Columns.Add(Key(i), typeof(string));

            var byLevel = (features ?? Enumerable.Empty<ClassFeature>()).GroupBy(f => f.Level).ToDictionary(g => g.Key, g => g.ToList());
            for (int level = 1; level <= ClassTableColumn.Levels; level++)
            {
                var row = table.NewRow();
                row["Level"] = Spell.Ordinal(level);
                if (showFeatures)
                {
                    row["Prof"] = "+" + ProficiencyBonus(level);
                    row["Features"] = byLevel.TryGetValue(level, out var list) ? string.Join(", ", list.Select(f => f.Name)) : "—";
                }
                for (int i = 0; i < columns.Count; i++)
                    row[Key(i)] = level - 1 < columns[i].Values.Count ? columns[i].Values[level - 1] : "";
                table.Rows.Add(row);
            }

            bool editable = editBoxStyle != null;
            grid.IsReadOnly = !editable;
            grid.Columns.Clear();
            grid.Columns.Add(TextColumn("Level", "Level", true, null));
            if (showFeatures)
            {
                grid.Columns.Add(TextColumn("Proficiency\nBonus", "Prof", true, null));
                var featuresColumn = TextColumn("Features", "Features", true, null);
                featuresColumn.Width = new DataGridLength(1, DataGridLengthUnitType.Star);
                featuresColumn.MinWidth = 200;
                featuresColumn.ElementStyle = new Style(typeof(TextBlock))
                {
                    Setters = { new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap) }
                };
                grid.Columns.Add(featuresColumn);
            }
            for (int i = 0; i < columns.Count; i++)
            {
                var c = columns[i];
                var column = TextColumn(c.Name, Key(i), false, editBoxStyle);
                if (!string.IsNullOrEmpty(c.Group))
                    column.Header = new TextBlock { Text = c.Name, ToolTip = c.Group };
                grid.Columns.Add(column);
            }

            grid.ItemsSource = table.DefaultView;
            return table;
        }

        private static DataGridTextColumn TextColumn(string header, string key, bool readOnly, Style editBoxStyle)
            => new DataGridTextColumn
            {
                Header = header,
                Binding = new Binding(key) { UpdateSourceTrigger = UpdateSourceTrigger.LostFocus },
                IsReadOnly = readOnly,
                EditingElementStyle = editBoxStyle,
            };

        /// <summary>Copies the (edited) grid values back into the columns.</summary>
        public static void ReadBack(DataTable table, IList<ClassTableColumn> columns)
        {
            for (int i = 0; i < columns.Count; i++)
            {
                columns[i].Values = new List<string>();
                for (int level = 0; level < ClassTableColumn.Levels; level++)
                    columns[i].Values.Add((table.Rows[level][Key(i)] as string ?? "").Trim());
            }
        }

        // ── Copies (the editors work on copies; Cancel leaves the original untouched) ──

        public static List<ClassTableColumn> CopyColumns(IEnumerable<ClassTableColumn> columns)
            => (columns ?? Enumerable.Empty<ClassTableColumn>())
                .Select(c => new ClassTableColumn { Name = c.Name, Group = c.Group, Values = new List<string>(c.Values ?? new List<string>()) })
                .ToList();

        public static List<ClassFeature> CopyFeatures(IEnumerable<ClassFeature> features)
            => (features ?? Enumerable.Empty<ClassFeature>())
                .Select(f => new ClassFeature { Level = f.Level, Name = f.Name, Description = f.Description, GainsSubclassFeature = f.GainsSubclassFeature })
                .ToList();

        public static CharacterClass Copy(CharacterClass c, Guid id) => new CharacterClass
        {
            Id = id, Name = c.Name, Source = c.Source, HitDie = c.HitDie, SubclassTitle = c.SubclassTitle,
            SavingThrows = c.SavingThrows, ArmorProficiencies = c.ArmorProficiencies, WeaponProficiencies = c.WeaponProficiencies,
            ToolProficiencies = c.ToolProficiencies, Skills = c.Skills, StartingEquipment = c.StartingEquipment,
            Multiclassing = c.Multiclassing, SpellcastingAbility = c.SpellcastingAbility, CasterProgression = c.CasterProgression,
            Description = c.Description, Columns = CopyColumns(c.Columns), Features = CopyFeatures(c.Features),
        };

        public static Subclass Copy(Subclass s, Guid id, Guid classId) => new Subclass
        {
            Id = id, ClassId = classId, Name = s.Name, ShortName = s.ShortName, Source = s.Source,
            SpellcastingAbility = s.SpellcastingAbility, CasterProgression = s.CasterProgression, Description = s.Description,
            Columns = CopyColumns(s.Columns), Features = CopyFeatures(s.Features),
        };
    }
}
