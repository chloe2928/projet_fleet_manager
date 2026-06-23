using System;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace projet_fleet_manager
{
    public partial class UtilisateursPage : Page
    {
        private static readonly HttpClient http = new HttpClient();
        private readonly ObservableCollection<ApiUser> users = new ObservableCollection<ApiUser>();
        private int? selectedId = null;

        public UtilisateursPage()
        {
            InitializeComponent();

            dgUsers.ItemsSource = users;

            bool canEdit = Session.Role == "superadmin" || Session.Role == "admin";
            bool isSuperAdmin = Session.Role == "superadmin";

            BtnAdd.IsEnabled = canEdit;
            BtnUpdate.IsEnabled = canEdit;

            // Seul le superadmin peut supprimer
            BtnDelete.IsEnabled = isSuperAdmin;

            // Seul le superadmin peut creer un superadmin
            // On retire l'option superadmin du cbRole si pas superadmin
            if (!isSuperAdmin)
            {
                foreach (ComboBoxItem item in cbRole.Items)
                {
                    if (item.Content?.ToString() == "superadmin")
                    {
                        cbRole.Items.Remove(item);
                        break;
                    }
                }
            }

            if (!canEdit)
            {
                txtPassword.IsEnabled = false;
                cbRole.IsEnabled = false;
            }

            Loaded += async (_, __) => await LoadUsersAsync();
        }

        private async Task LoadUsersAsync()
        {
            try
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                var url = $"{Session.BaseUrl}/api/users";
                var response = await http.GetAsync(url);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Impossible de charger les utilisateurs.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var apiUsers = JsonSerializer.Deserialize<ApiUser[]>(responseBody, options) ?? Array.Empty<ApiUser>();

                users.Clear();
                foreach (var u in apiUsers)
                    users.Add(u);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur chargement utilisateurs : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void dgUsers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgUsers.SelectedItem is not ApiUser u) return;

            selectedId = u.id;
            txtName.Text = u.name ?? "";
            txtEmail.Text = u.email ?? "";
            cbRole.SelectedItem = null;

            foreach (ComboBoxItem item in cbRole.Items)
            {
                if (string.Equals(item.Content?.ToString(), u.role, StringComparison.OrdinalIgnoreCase))
                {
                    cbRole.SelectedItem = item;
                    break;
                }
            }
        }

        private async void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            await CreateOrUpdateAsync(isUpdate: false);
        }

        private async void BtnUpdate_Click(object sender, RoutedEventArgs e)
        {
            await CreateOrUpdateAsync(isUpdate: true);
        }

        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (selectedId == null)
            {
                MessageBox.Show("Selectionne un utilisateur a supprimer.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show("Confirmer la suppression de cet utilisateur ?", "Confirmation",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            SetFormButtonsEnabled(false);
            try
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                var url = $"{Session.BaseUrl}/api/users/{selectedId}";
                var request = new HttpRequestMessage(HttpMethod.Delete, url);
                var response = await http.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Suppression refusee.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                ResetForm();
                await LoadUsersAsync();
                MessageBox.Show("Utilisateur supprimé avec succès.", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur suppression : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetFormButtonsEnabled(true);
            }
        }

        private async Task CreateOrUpdateAsync(bool isUpdate)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                MessageBox.Show("Nom et email sont requis.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string emailValue = txtEmail.Text.Trim();
            if (!emailValue.Contains("@") || !emailValue.Contains("."))
            {
                MessageBox.Show("Adresse email invalide.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string role = (cbRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "user";
            string password = txtPassword.Password.Trim();

            if (!isUpdate && string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Mot de passe requis pour creer un utilisateur.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (isUpdate && selectedId == null)
            {
                MessageBox.Show("Selectionne un utilisateur a modifier.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SetFormButtonsEnabled(false);
            try
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                if (!isUpdate)
                {
                    var payload = new { name = txtName.Text.Trim(), email = emailValue, password = password, role = role };
                    var url = $"{Session.BaseUrl}/api/users";
                    var json = JsonSerializer.Serialize(payload);
                    using var content = new StringContent(json, Encoding.UTF8, "application/json");
                    var response = await http.PostAsync(url, content);
                    var responseBody = await response.Content.ReadAsStringAsync();
                    if (!response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Ajout refuse : " + responseBody, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
                else
                {
                    var payload = new System.Collections.Generic.Dictionary<string, object?>
                    {
                        ["name"] = txtName.Text.Trim(),
                        ["email"] = emailValue,
                        ["role"] = role
                    };
                    if (!string.IsNullOrWhiteSpace(password)) payload["password"] = password;

                    var url = $"{Session.BaseUrl}/api/users/{selectedId}";
                    var json = JsonSerializer.Serialize(payload);
                    using var content = new StringContent(json, Encoding.UTF8, "application/json");
                    var request = new HttpRequestMessage(HttpMethod.Put, url) { Content = content };
                    var response = await http.SendAsync(request);
                    var responseBody = await response.Content.ReadAsStringAsync();
                    if (!response.IsSuccessStatusCode)
                    {
                        MessageBox.Show("Modification refusee : " + responseBody, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                ResetForm();
                await LoadUsersAsync();
                MessageBox.Show(isUpdate ? "Utilisateur modifié avec succès." : "Utilisateur ajouté avec succès.",
                    "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur utilisateur : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetFormButtonsEnabled(true);
            }
        }

        private void SetFormButtonsEnabled(bool enabled)
        {
            bool canEdit = Session.Role == "superadmin" || Session.Role == "admin";
            bool isSuperAdmin = Session.Role == "superadmin";

            BtnAdd.IsEnabled = enabled && canEdit;
            BtnUpdate.IsEnabled = enabled && canEdit;
            BtnDelete.IsEnabled = enabled && isSuperAdmin;
        }

        private void ResetForm()
        {
            selectedId = null;
            txtName.Text = "";
            txtEmail.Text = "";
            txtPassword.Password = "";
            cbRole.SelectedIndex = 0;
            dgUsers.SelectedItem = null;
        }
    }

    internal class ApiUser
    {
        [JsonPropertyName("id")]
        public int id { get; set; }

        [JsonPropertyName("name")]
        public string name { get; set; } = "";

        [JsonPropertyName("email")]
        public string email { get; set; } = "";

        [JsonPropertyName("role")]
        public string role { get; set; } = "";
    }
}