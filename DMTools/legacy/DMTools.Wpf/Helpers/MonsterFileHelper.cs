using DMTools.Core.Monsters;
using DMTools.Core.Persistence;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Forms;

namespace DMTools.Helpers
{
    /// <summary>The monster archive buttons of the Monster Manager: the file dialogs, then DMTools.Core's MonsterArchive.</summary>
    public static class MonsterFileHelper
    {
        private const string ArchiveFileName = "MonsterExport" + MonsterArchive.FileExtension;

        /// <summary>
        /// Asks for a folder and writes the monsters there as MonsterExport.dmtm, as DM Tools 1.x did. The archive is made
        /// in memory first, so a failed export leaves an archive already in the folder as it was.
        /// </summary>
        public static void ExportMonsters(List<Guid> monsterIds)
        {
            using (var folderDialog = new FolderBrowserDialog())
            {
                if (folderDialog.ShowDialog() != DialogResult.OK || string.IsNullOrWhiteSpace(folderDialog.SelectedPath)) return;

                using (var archive = new MemoryStream())
                {
                    if (Archive().Export(monsterIds, archive) == 0)
                    {
                        System.Windows.MessageBox.Show("The selected monsters no longer exist: nothing was exported.", "Exportation",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    File.WriteAllBytes(Path.Combine(folderDialog.SelectedPath, ArchiveFileName), archive.ToArray());
                }
            }

            NotificationHelper.NewNotification("Exportation", "Exportation Succeeded", Notifications.Wpf.NotificationType.Success);
        }

        /// <summary>Asks for an archive and adds its monsters, all or none; returns false when nothing was imported.</summary>
        public static bool ImportMonsters()
        {
            using (var fileDialog = new OpenFileDialog { Filter = "Monster archives (*.dmtm)|*.dmtm", FilterIndex = 1 })
            {
                if (fileDialog.ShowDialog() != DialogResult.OK || string.IsNullOrEmpty(fileDialog.FileName)) return false;

                try
                {
                    using (var file = File.OpenRead(fileDialog.FileName))
                    {
                        Archive().Import(file);
                    }
                }
                catch (Exception ex) when (ex is InvalidDataException || ex is IOException || ex is LiteException)
                {
                    System.Windows.MessageBox.Show("Nothing was imported. " + ex.Message, "Importation", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }

            NotificationHelper.NewNotification("Importation", "Importation Succeeded", Notifications.Wpf.NotificationType.Success);
            return true;
        }

        private static MonsterArchive Archive() => new MonsterArchive(
            App.Services.GetRequiredService<IMonsterRepository>(),
            App.Services.GetRequiredService<IMonsterTypeRepository>());
    }
}
