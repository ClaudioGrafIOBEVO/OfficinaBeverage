using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Officina.WPF.Services;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Domain.Enums;

namespace Officina.WPF.Views
{
    public partial class AccessoriPage : Page
    {
        private readonly HttpClient _http;
        private AccessorioDto? _selezionato;

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };

        public AccessoriPage()
        {
            InitializeComponent();
            _http = App.GetService<ApiClient>().GetHttpClient();
            Loaded += async (_, _) => await CaricaAsync();
        }

        private async Task CaricaAsync(TipoAccessorio? filtro = null)
        {
            LoadingBar.Visibility = Visibility.Visible;
            try
            {
                var url = filtro.HasValue
                    ? $"api/accessori?tipo={filtro}"
                    : "api/accessori";
                var resp = await _http.GetAsync(url);
                var json = await resp.Content.ReadAsStringAsync();
                var list = JsonSerializer.Deserialize<List<AccessorioDto>>(json, JsonOpts);
                GridAccessori.ItemsSource = list;
            }
            finally { LoadingBar.Visibility = Visibility.Collapsed; }
        }

        private async void BtnTutti_Click(object sender, RoutedEventArgs e)
            => await CaricaAsync();
        private async void BtnBanchi_Click(object sender, RoutedEventArgs e)
            => await CaricaAsync(TipoAccessorio.BancoDiAppoggio);
        private async void BtnTeste_Click(object sender, RoutedEventArgs e)
            => await CaricaAsync(TipoAccessorio.TestaFiltro);

        private void GridAccessori_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selezionato = GridAccessori.SelectedItem as AccessorioDto;
            if (_selezionato == null)
            {
                TxtNessuno.Visibility = Visibility.Visible;
                ScrollDettaglio.Visibility = Visibility.Collapsed;
                return;
            }

            TxtNessuno.Visibility = Visibility.Collapsed;
            ScrollDettaglio.Visibility = Visibility.Visible;

            TxtMatricola.Text = _selezionato.Matricola;
            TxtModello.Text = _selezionato.Modello ?? "—";
            TxtValutazione.Text = _selezionato.ValutazioneStato.HasValue
                ? $"{_selezionato.ValutazioneStato}/5"
                : "—";
            BadgeNuovo.Visibility = _selezionato.ImpiantoNuovo
                ? Visibility.Visible : Visibility.Collapsed;

            if (_selezionato.Tipo == TipoAccessorio.BancoDiAppoggio)
            {
                BadgeTipo.Background = new SolidColorBrush(Color.FromRgb(238, 237, 254));
                TxtTipo.Text = "Banco di appoggio";
                TxtTipo.Foreground = new SolidColorBrush(Color.FromRgb(60, 52, 137));
            }
            else
            {
                BadgeTipo.Background = new SolidColorBrush(Color.FromRgb(225, 245, 238));
                TxtTipo.Text = "Testa filtro";
                TxtTipo.Foreground = new SolidColorBrush(Color.FromRgb(8, 80, 65));
            }

            if (_selezionato.ImpiantoAssiemeSeriale != null)
                TxtAssieme.Text = $"Assieme a impianto: {_selezionato.ImpiantoAssiemeSeriale}";
            else if (_selezionato.OrdineId.HasValue)
                TxtAssieme.Text = $"Associato a ordine ID: {_selezionato.OrdineId}";
            else
                TxtAssieme.Text = "Nessuna associazione";

            TxtOrdineId.Text = _selezionato.OrdineId?.ToString() ?? "";
        }

        private async void BtnAssocia_Click(object sender, RoutedEventArgs e)
        {
            if (_selezionato == null) return;
            if (!int.TryParse(TxtOrdineId.Text, out int ordineId))
            {
                MessageBox.Show("Inserisci un ID ordine valido.", "Attenzione",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var dto = new AssociaAccessorioDto(_selezionato.Id, null, ordineId);
            var resp = await _http.PutAsJsonAsync($"api/accessori/{_selezionato.Id}/associa", dto);
            if (resp.IsSuccessStatusCode)
            {
                MessageBox.Show($"Accessorio associato all'ordine {ordineId}.",
                    "OK", MessageBoxButton.OK, MessageBoxImage.Information);
                await CaricaAsync();
            }
            else
                MessageBox.Show("Errore nell'associazione.", "Errore",
                    MessageBoxButton.OK, MessageBoxImage.Error);
        }

        private async void BtnRimuoviAssociazione_Click(object sender, RoutedEventArgs e)
        {
            if (_selezionato == null) return;
            var dto = new AssociaAccessorioDto(_selezionato.Id, null, null);
            var resp = await _http.PutAsJsonAsync($"api/accessori/{_selezionato.Id}/associa", dto);
            if (resp.IsSuccessStatusCode)
            {
                MessageBox.Show("Associazione rimossa.", "OK",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                await CaricaAsync();
            }
        }

        private void BtnNuovo_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new RegistraAccessorioWindow { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true)
                _ = CaricaAsync();
        }
    }
}
