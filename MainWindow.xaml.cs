using System.Windows;
using System.Windows.Controls;

namespace projet_fleet_manager
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigate(new VehiculesPage());
            SetActiveNav(BtnNavVehicules);

            // Affichage utilisateur connecte
            TxtUserName.Text = Session.UserName;
            TxtUserRole.Text = Session.Role.ToUpper();

            // Tout le monde voit les locations
            // (user = creer ses propres locations, autres = voir toutes les locations)
            BtnNavLocations.IsEnabled = true;

            // Rapports : superadmin et admin uniquement
            BtnNavRapports.IsEnabled = Session.Role == "superadmin" || Session.Role == "admin";

            // Utilisateurs : superadmin, admin, agent (lecture seule pour agent)
            BtnNavUtilisateurs.IsEnabled = Session.Role == "superadmin" || Session.Role == "admin" || Session.Role == "agent";
        }

        private void SetActiveNav(Button active)
        {
            BtnNavVehicules.Tag = false;
            BtnNavLocations.Tag = false;
            BtnNavRapports.Tag = false;
            BtnNavUtilisateurs.Tag = false;
            active.Tag = true;
        }

        private void GoVehicules(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new VehiculesPage());
            SetActiveNav(BtnNavVehicules);
        }
        private void GoLocations(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new LocationsPage());
            SetActiveNav(BtnNavLocations);
        }
        private void GoRapports(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new RapportsPage());
            SetActiveNav(BtnNavRapports);
        }
        private void GoUtilisateurs(object sender, RoutedEventArgs e)
        {
            MainFrame.Navigate(new UtilisateursPage());
            SetActiveNav(BtnNavUtilisateurs);
        }

        private void BtnChangerMdp_Click(object sender, RoutedEventArgs e)
        {
            var fenetre = new ChangerMotDePasse();
            fenetre.Owner = this;
            fenetre.ShowDialog();
        }

        private void BtnDeconnexion_Click(object sender, RoutedEventArgs e)
        {
            Session.Token = "";
            Session.UserId = 0;
            Session.UserName = "";
            Session.Role = "";

            var connexion = new Connexion();
            connexion.Show();
            this.Close();
        }
    }
}