using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace projet_fleet_manager
{
    public partial class ChangerMotDePasse : Window
    {
        public ChangerMotDePasse()
        {
            InitializeComponent();
        }

        // --- Boutons œil ---
        private void ToggleAncien_Click(object sender, RoutedEventArgs e)
            => Toggle(txtAncien, txtAncienVisible);

        private void ToggleNouveau_Click(object sender, RoutedEventArgs e)
            => Toggle(txtNouveau, txtNouveauVisible);

        private void ToggleConfirm_Click(object sender, RoutedEventArgs e)
            => Toggle(txtConfirm, txtConfirmVisible);

        private void Toggle(PasswordBox pb, TextBox tb)
        {
            if (pb.Visibility == Visibility.Visible)
            {
                tb.Text = pb.Password;
                pb.Visibility = Visibility.Collapsed;
                tb.Visibility = Visibility.Visible;
            }
            else
            {
                pb.Password = tb.Text;
                tb.Visibility = Visibility.Collapsed;
                pb.Visibility = Visibility.Visible;
            }
        }

        // Lecture du mot de passe peu importe lequel est visible
        private string GetPassword(PasswordBox pb, TextBox tb)
            => pb.Visibility == Visibility.Visible ? pb.Password.Trim() : tb.Text.Trim();

        // --- Valider ---
        private async void BtnValider_Click(object sender, RoutedEventArgs e)
        {
            string ancien = GetPassword(txtAncien, txtAncienVisible);
            string nouveau = GetPassword(txtNouveau, txtNouveauVisible);
            string confirm = GetPassword(txtConfirm, txtConfirmVisible);

            if (string.IsNullOrWhiteSpace(ancien) || string.IsNullOrWhiteSpace(nouveau) || string.IsNullOrWhiteSpace(confirm))
            {
                MessageBox.Show("Veuillez remplir tous les champs.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (nouveau != confirm)
            {
                MessageBox.Show("Les deux nouveaux mots de passe ne correspondent pas.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (nouveau.Length < 6)
            {
                MessageBox.Show("Le nouveau mot de passe doit contenir au moins 6 caractères.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            BtnValider.IsEnabled = false;
            try
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                var payload = new
                {
                    current_password = ancien,
                    password = nouveau,
                    password_confirmation = confirm
                };

                var url = $"{Session.BaseUrl}/api/users/{Session.UserId}/password";
                var json = JsonSerializer.Serialize(payload);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await http.PutAsync(url, content);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Modification refusée : " + responseBody, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                MessageBox.Show("Mot de passe modifié avec succès.", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                BtnValider.IsEnabled = true;
            }
        }
    }
}