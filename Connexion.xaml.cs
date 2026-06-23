using System;
using System.Windows;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace projet_fleet_manager
{
    public partial class Connexion : Window
    {
        public Connexion()
        {
            InitializeComponent();
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string nom = txtNom.Text.Trim();
            string motDePasse = txtPassword.Password.Trim();

            if (string.IsNullOrEmpty(nom) || string.IsNullOrEmpty(motDePasse))
            {
                MessageBox.Show("Veuillez entrer votre nom et mot de passe.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using var http = new HttpClient();
                var url = $"{Session.BaseUrl}/api/auth/login";

                var payload = new
                {
                    name = nom,
                    password = motDePasse
                };

                var json = JsonSerializer.Serialize(payload);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await http.PostAsync(url, content);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Nom ou mot de passe incorrect !", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                using var doc = JsonDocument.Parse(responseBody);
                Session.Token = doc.RootElement.GetProperty("token").GetString() ?? "";

                var user = doc.RootElement.GetProperty("user");
                Session.UserId = user.GetProperty("id").GetInt32();
                Session.UserName = user.GetProperty("name").GetString() ?? "";
                Session.Role = user.GetProperty("role").GetString() ?? "";

                MainWindow main = new MainWindow();
                main.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur de connexion : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}