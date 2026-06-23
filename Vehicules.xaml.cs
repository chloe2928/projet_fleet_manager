using System;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace projet_fleet_manager
{
    public partial class VehiculesPage : Page
    {
        private static readonly HttpClient http = new HttpClient();
        private readonly ObservableCollection<Vehicule> vehicules;
        private int? selectedVehicleId = null;

        public VehiculesPage()
        {
            InitializeComponent();

            vehicules = new ObservableCollection<Vehicule>();
            dgVehicules.ItemsSource = vehicules;

            var canEdit = Session.Role == "superadmin" || Session.Role == "admin" || Session.Role == "agent";
            BtnAjouterVehicule.IsEnabled = canEdit;
            BtnModifierVehicule.IsEnabled = canEdit;
            BtnSupprimerVehicule.IsEnabled = canEdit;

            Loaded += async (_, __) => await LoadVehiculesAsync();
        }

        private async Task LoadVehiculesAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(Session.Token))
                {
                    MessageBox.Show("Session expirée. Reconnecte-toi.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                var url = $"{Session.BaseUrl}/api/vehicles";
                var response = await http.GetAsync(url);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Impossible de charger les véhicules.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    NumberHandling = JsonNumberHandling.AllowReadingFromString
                };
                var apiVehicles = JsonSerializer.Deserialize<ApiVehicle[]>(responseBody, options);

                vehicules.Clear();
                if (apiVehicles == null) return;

                foreach (var v in apiVehicles)
                {
                    vehicules.Add(new Vehicule
                    {
                        Id = v.id,
                        Immatriculation = v.registration_number,
                        Marque = v.brand,
                        Modele = v.model,
                        Kilometrage = v.mileage,
                        DateAchat = v.purchase_date,
                        DailyRate = v.daily_rate,
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur chargement véhicules : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnAjouterVehicule_Click(object sender, RoutedEventArgs e)
        {
            if (!TryReadVehicleForm(out var payload)) return;

            SetFormButtonsEnabled(false);
            try
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                var url = $"{Session.BaseUrl}/api/vehicles";
                var json = JsonSerializer.Serialize(payload);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await http.PostAsync(url, content);
                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Création véhicule refusée (permissions/validation).", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                ResetForm();
                await LoadVehiculesAsync();
                MessageBox.Show("Véhicule ajouté avec succès.", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur ajout véhicule : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetFormButtonsEnabled(true);
            }
        }

        private async void BtnModifierVehicule_Click(object sender, RoutedEventArgs e)
        {
            if (selectedVehicleId == null)
            {
                MessageBox.Show("Sélectionne un véhicule dans la liste à modifier.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TryReadVehicleForm(out var payload)) return;

            SetFormButtonsEnabled(false);
            try
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                var url = $"{Session.BaseUrl}/api/vehicles/{selectedVehicleId}";
                var json = JsonSerializer.Serialize(payload);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");

                var request = new HttpRequestMessage(HttpMethod.Put, url) { Content = content };
                var response = await http.SendAsync(request);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Modification refusée : " + responseBody, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                ResetForm();
                await LoadVehiculesAsync();
                MessageBox.Show("Véhicule modifié avec succès.", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur modification véhicule : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetFormButtonsEnabled(true);
            }
        }

        private async void BtnSupprimerVehicule_Click(object sender, RoutedEventArgs e)
        {
            if (selectedVehicleId == null)
            {
                MessageBox.Show("Sélectionne un véhicule dans la liste à supprimer.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show("Confirmer la suppression de ce véhicule ?", "Confirmation",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            SetFormButtonsEnabled(false);
            try
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                var url = $"{Session.BaseUrl}/api/vehicles/{selectedVehicleId}";
                var request = new HttpRequestMessage(HttpMethod.Delete, url);
                var response = await http.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Suppression refusée.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                ResetForm();
                await LoadVehiculesAsync();
                MessageBox.Show("Véhicule supprimé avec succès.", "Succès", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur suppression véhicule : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                SetFormButtonsEnabled(true);
            }
        }

        private void dgVehicules_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgVehicules.SelectedItem is not Vehicule v)
            {
                selectedVehicleId = null;
                return;
            }

            selectedVehicleId = v.Id;
            txtImmatriculation.Text = v.Immatriculation ?? "";
            txtMarque.Text = v.Marque ?? "";
            txtModele.Text = v.Modele ?? "";
            txtKilometrage.Text = v.Kilometrage.ToString();
            txtDailyRate.Text = v.DailyRate.ToString(CultureInfo.InvariantCulture);
            dpDateAchat.SelectedDate = v.DateAchat?.Date ?? DateTime.Now;
        }

        private void SetFormButtonsEnabled(bool enabled)
        {
            var canEdit = Session.Role == "superadmin" || Session.Role == "admin" || Session.Role == "agent";
            BtnAjouterVehicule.IsEnabled = enabled && canEdit;
            BtnModifierVehicule.IsEnabled = enabled && canEdit;
            BtnSupprimerVehicule.IsEnabled = enabled && canEdit;
        }

        private void ResetForm()
        {
            selectedVehicleId = null;
            txtImmatriculation.Text = "";
            txtMarque.Text = "";
            txtModele.Text = "";
            txtKilometrage.Text = "";
            txtDailyRate.Text = "";
            dpDateAchat.SelectedDate = null;
            dgVehicules.SelectedItem = null;
        }

        private bool TryReadVehicleForm(out object payload)
        {
            payload = new { };

            if (string.IsNullOrWhiteSpace(txtImmatriculation.Text) ||
                string.IsNullOrWhiteSpace(txtMarque.Text) ||
                string.IsNullOrWhiteSpace(txtModele.Text) ||
                string.IsNullOrWhiteSpace(txtKilometrage.Text) ||
                dpDateAchat.SelectedDate == null)
            {
                MessageBox.Show("Veuillez remplir tous les champs.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (!int.TryParse(txtKilometrage.Text, out int km))
            {
                MessageBox.Show("Kilométrage invalide.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            decimal dailyRate = 0;
            if (!string.IsNullOrWhiteSpace(txtDailyRate.Text))
            {
                var raw = txtDailyRate.Text.Trim().Replace(',', '.');
                if (!decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out dailyRate))
                {
                    MessageBox.Show("Taux/jour invalide.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }

            payload = new
            {
                registration_number = txtImmatriculation.Text.Trim(),
                brand = txtMarque.Text.Trim(),
                model = txtModele.Text.Trim(),
                mileage = km,
                purchase_date = dpDateAchat.SelectedDate.Value.ToString("yyyy-MM-dd"),
                daily_rate = dailyRate
            };

            return true;
        }
    }

    public class Vehicule
    {
        public int Id { get; set; }
        public string Immatriculation { get; set; } = "";
        public string Marque { get; set; } = "";
        public string Modele { get; set; } = "";
        public int Kilometrage { get; set; }
        public DateTime? DateAchat { get; set; }
        public decimal DailyRate { get; set; }
    }

    internal class ApiVehicle
    {
        [JsonPropertyName("id")]
        public int id { get; set; }

        [JsonPropertyName("registration_number")]
        public string registration_number { get; set; } = "";

        [JsonPropertyName("brand")]
        public string brand { get; set; } = "";

        [JsonPropertyName("model")]
        public string model { get; set; } = "";

        [JsonPropertyName("mileage")]
        public int mileage { get; set; }

        [JsonPropertyName("purchase_date")]
        public DateTime? purchase_date { get; set; }

        [JsonPropertyName("daily_rate")]
        public decimal daily_rate { get; set; }
    }
}