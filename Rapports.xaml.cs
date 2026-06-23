using System;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace projet_fleet_manager
{
    public partial class RapportsPage : Page
    {
        private readonly ObservableCollection<RevenueRow> rows = new ObservableCollection<RevenueRow>();

        public RapportsPage()
        {
            InitializeComponent();

            dgRevenue.ItemsSource = rows;

            var now = DateTime.Now;
            txtYear.Text = now.Year.ToString();
            txtFromYear.Text = (now.Year - 4).ToString();
            txtToYear.Text = now.Year.ToString();
        }

        private async void BtnAfficher_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(Session.Token))
                {
                    MessageBox.Show("Session expirée. Reconnecte-toi.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                rows.Clear();

                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Session.Token);

                var selectedType = (cbType.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Semaine";

                int year = int.TryParse(txtYear.Text, out var y) ? y : DateTime.Now.Year;
                int fromYear = int.TryParse(txtFromYear.Text, out var fy) ? fy : (DateTime.Now.Year - 4);
                int toYear = int.TryParse(txtToYear.Text, out var ty) ? ty : DateTime.Now.Year;

                string url;
                string periodProperty;
                Func<int, string> labelFactory;

                if (selectedType == "Mois")
                {
                    url = $"{Session.BaseUrl}/api/reports/revenue/monthly?year={year}";
                    periodProperty = "month";
                    labelFactory = v => $"Mois {v}";
                }
                else if (selectedType == "Année")
                {
                    url = $"{Session.BaseUrl}/api/reports/revenue/yearly?from={fromYear}&to={toYear}";
                    periodProperty = "year";
                    labelFactory = v => $"Année {v}";
                }
                else
                {
                    url = $"{Session.BaseUrl}/api/reports/revenue/weekly?year={year}";
                    periodProperty = "week";
                    labelFactory = v => $"Semaine {v}";
                }

                var response = await http.GetAsync(url);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Impossible de charger le rapport (permissions/validation).", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                using var doc = JsonDocument.Parse(responseBody);
                var items = doc.RootElement.GetProperty("items");

                foreach (var item in items.EnumerateArray())
                {
                    int period = item.GetProperty(periodProperty).GetInt32();
                    decimal total = item.GetProperty("total").GetDecimal();
                    rows.Add(new RevenueRow { Label = labelFactory(period), Total = total });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erreur rapport : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class RevenueRow
    {
        public string Label { get; set; } = "";
        public decimal Total { get; set; }
    }
}

