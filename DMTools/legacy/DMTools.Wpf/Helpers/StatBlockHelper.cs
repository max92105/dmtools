using DMTools.Core.Persistence;
using DMTools.Core.StatBlocks;
using DMTools.Domain.Monsters;
using DMTools.Pages;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Windows;

namespace DMTools.Helpers
{
    /// <summary>Shows a saved monster's stat block, rendered by DMTools.Core from the stat block read through the repository.</summary>
    public static class StatBlockHelper
    {
        /// <summary>The stat block page of the monster.</summary>
        /// <exception cref="InvalidOperationException">The monster no longer exists.</exception>
        public static string GenerateMonsterWithId(Guid monsterId)
        {
            MonsterStatBlock statBlock = App.Services.GetRequiredService<IMonsterRepository>().FindStatBlock(monsterId)
                ?? throw new InvalidOperationException("This monster no longer exists.");
            return StatBlockRenderer.Render(statBlock);
        }

        /// <summary>Opens the monster's stat block in its own window.</summary>
        public static void ShowStatBlockWithMonsterId(Guid monsterId)
        {
            try
            {
                new StatBlockWindow(GenerateMonsterWithId(monsterId)).Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Stat block", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
