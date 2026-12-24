using DMTools.Core;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace DMTools.Pages
{
    /// <summary>
    /// Interaction logic for MainPage.xaml
    /// </summary>
    public partial class MainPage : Page
    {
        public MainPage()
        {
            try
            {
                InitializeComponent();
                tbVersion.Text = "v" + AppVersion.Of(typeof(MainPage).Assembly);
            }
            catch(Exception ex)
            {
                MessageBox.Show(ex.Message + Environment.NewLine + ex.StackTrace, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnMonsterManager_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new MonsterManagerPage());
        }

        private void btnInitiativeManager_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new InitiativeManagerPage());
        }

        private void btnPcManager_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new PcManagerPage());
        }

        private void btnEncounterBuilder_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new EncounterBuilderPage());
        }

        private void btnLootGenerator_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new LootGeneratorPage());
        }

        private void btnRaces_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new RacesPage());
        }

        private void btnClasses_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ClassesPage());
        }

        private void btnHouseRules_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new HouseRulesPage());
        }

        private void btnFeats_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new FeatsPage());
        }

        private void btnConfiguration_Click(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ConfigurationPage());
        }
    }
}
