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
    public partial class LocationsPage : Page
    {
        private static readonly HttpClient http = new HttpClient();
        private readonly ObservableCollection<LocationLine> mesLocations = new ObservableCollection<LocationLine>();

        public LocationsPage()
        {
            InitializeComponent();

            dgMesLocations.ItemsSource = mesLocations;

            bool canRent = Session.Role == "user";
            BtnLouer.IsEnabled = canRent;
            cbVehicles.IsEnabled = canRent;
            dpStart.IsEnabled = canRent;
            dpEnd.IsEnabled = canRent;

            Loaded += async (_, __) =>
            {
                await LoadVehiclesAsync();
                if (canRent)
                    await LoadMyRentalsAsync();
                else
                    await LoadAllRentalsAsync();
            };
        }

        private async Task LoadVehiclesAsync()
        {
            try
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                var url = $"{Session.BaseUrl}/api/vehicles";
                var response = await http.GetAsync(url);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Impossible de charger les vehicules.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    NumberHandling = JsonNumberHandling.AllowReadingFromString
                };
                var apiVehicles = JsonSerializer.Deserialize<ApiVehicleOption[]>(responseBody, options) ?? Array.Empty<ApiVehicleOption>();

                cbVehicles.ItemsSource = null;
                cbVehicles.DisplayMemberPath = "Label";
                cbVehicles.SelectedValuePath = "Id";

                var items = new ObservableCollection<VehicleOption>();
                foreach (var v in apiVehicles)
                {
                    items.Add(new VehicleOption
                    {
                        Id = v.id,
                        Label = $"{v.registration_number} - {v.brand} {v.model}"
                    });
                }

                cbVehicles.ItemsSource = items;
                if (cbVehicles.Items.Count > 0)
                    cbVehicles.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur chargement vehicules : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadMyRentalsAsync()
        {
            try
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                var url = $"{Session.BaseUrl}/api/rentals/my";
                var response = await http.GetAsync(url);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode) return;

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    NumberHandling = JsonNumberHandling.AllowReadingFromString
                };
                var apiRentals = JsonSerializer.Deserialize<ApiRental[]>(responseBody, options) ?? Array.Empty<ApiRental>();

                mesLocations.Clear();
                foreach (var r in apiRentals)
                {
                    mesLocations.Add(new LocationLine
                    {
                        Client = r.user != null ? (r.user.name ?? $"ID {r.user_id}") : $"ID {r.user_id}",
                        Vehicule = r.vehicle != null ? r.vehicle.registration_number : $"ID {r.vehicle_id}",
                        StartDate = r.start_date,
                        EndDate = r.end_date,
                        TotalAmount = r.total_amount
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur chargement locations : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadAllRentalsAsync()
        {
            try
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                var url = $"{Session.BaseUrl}/api/rentals";
                var response = await http.GetAsync(url);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode) return;

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true,
                    NumberHandling = JsonNumberHandling.AllowReadingFromString
                };
                var apiRentals = JsonSerializer.Deserialize<ApiRental[]>(responseBody, options) ?? Array.Empty<ApiRental>();

                mesLocations.Clear();
                foreach (var r in apiRentals)
                {
                    mesLocations.Add(new LocationLine
                    {
                        Client = r.user != null ? (r.user.name ?? $"ID {r.user_id}") : $"ID {r.user_id}",
                        Vehicule = r.vehicle != null ? r.vehicle.registration_number : $"ID {r.vehicle_id}",
                        StartDate = r.start_date,
                        EndDate = r.end_date,
                        TotalAmount = r.total_amount
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur chargement locations : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnLouer_Click(object sender, RoutedEventArgs e)
        {
            if (cbVehicles.SelectedValue == null ||
                dpStart.SelectedDate == null ||
                dpEnd.SelectedDate == null)
            {
                MessageBox.Show("Choisis un vehicule + dates debut/fin.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (dpEnd.SelectedDate <= dpStart.SelectedDate)
            {
                MessageBox.Show("La date de fin doit etre apres la date de debut.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (!int.TryParse(cbVehicles.SelectedValue.ToString(), out int vehicleId))
                    return;

                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                var url = $"{Session.BaseUrl}/api/rentals";
                var payload = new
                {
                    vehicle_id = vehicleId,
                    start_date = dpStart.SelectedDate.Value.ToString("yyyy-MM-dd"),
                    end_date = dpEnd.SelectedDate.Value.ToString("yyyy-MM-dd")
                };

                var json = JsonSerializer.Serialize(payload);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await http.PostAsync(url, content);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Creation location refusee.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                await LoadMyRentalsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur creation location : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class LocationLine
    {
        public string Client { get; set; } = "";
        public string Vehicule { get; set; } = "";
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal TotalAmount { get; set; }
    }

    public class VehicleOption
    {
        public int Id { get; set; }
        public string Label { get; set; } = "";
    }

    internal class ApiVehicleOption
    {
        [JsonPropertyName("id")]
        public int id { get; set; }

        [JsonPropertyName("registration_number")]
        public string registration_number { get; set; } = "";

        [JsonPropertyName("brand")]
        public string brand { get; set; } = "";

        [JsonPropertyName("model")]
        public string model { get; set; } = "";
    }

    internal class ApiRental
    {
        [JsonPropertyName("user_id")]
        public int user_id { get; set; }

        [JsonPropertyName("vehicle_id")]
        public int vehicle_id { get; set; }

        [JsonPropertyName("user")]
        public ApiRentalUser? user { get; set; }

        [JsonPropertyName("vehicle")]
        public ApiRentalVehicle? vehicle { get; set; }

        [JsonPropertyName("start_date")]
        public DateTime start_date { get; set; }

        [JsonPropertyName("end_date")]
        public DateTime end_date { get; set; }

        [JsonPropertyName("total_amount")]
        public decimal total_amount { get; set; }
    }

    internal class ApiRentalVehicle
    {
        [JsonPropertyName("registration_number")]
        public string registration_number { get; set; } = "";
    }

    internal class ApiRentalUser
    {
        [JsonPropertyName("name")]
        public string name { get; set; } = "";
    }
}