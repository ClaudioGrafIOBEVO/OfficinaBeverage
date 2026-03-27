using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Officina.WPF.Services;
using Officina.WPF.ViewModels;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Domain.Enums;

namespace Officina.WPF.Views
{
    public partial class NuovoOrdineWindow : Window
    {
        private readonly HttpClient _http;
        private int? _impiantoId;

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };

        public NuovoOrdineWindow()
        {
            InitializeComponent();
            _http = App.GetService<ApiClient>().GetHttpClient();

            // Nascondi pannello tecnico se non è responsabile
            PanelTecnico.Visibility = SessioneUtente.IsAdmin
                ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void BtnCercaImpianto_Click(object sender, RoutedEventArgs e)
        {
            var seriale = TxtSeriale.Text.Trim();
            if (string.IsNullOrEmpty(seriale)) return;

            try
            {
                var resp = await _http.GetAsync($"api/impianti/seriale/{seriale}");
                if (!resp.IsSuccessStatusCode)
                {
                    TxtImpiantoInfo.Text = "Impianto non trovato";
                    TxtImpiantoInfo.Foreground = System.Windows.Media.Brushes.Red;
                    _impiantoId = null;
                    return;
                }
                var json = await resp.Content.ReadAsStringAsync();
                var imp = JsonSerializer.Deserialize<ImpiantoDto>(json, JsonOpts);
                if (imp != null)
                {
                    _impiantoId = imp.Id;
                    TxtImpiantoInfo.Text = $"✓ {imp.Tipo} — {imp.Marca} {imp.Modello} | Stato: {imp.Stato}";
                    TxtImpiantoInfo.Foreground = System.Windows.Media.Brushes.Green;
                }
            }
            catch (Exception ex)
            {
                TxtImpiantoInfo.Text = $"Errore: {ex.Message}";
            }
        }

        private async void BtnApri_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtSeriale.Text))
            { MessageBox.Show("Inserisci il seriale impianto.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (_impiantoId == null)
            { MessageBox.Show("Verifica il seriale impianto con il bottone ?", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (CmbTipoLavoro.SelectedIndex < 0)
            { MessageBox.Show("Seleziona il tipo di lavoro.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            // Tecnico: usa ID corrente se non è admin
            int tecnicoId;
            if (SessioneUtente.IsAdmin)
            {
                if (!int.TryParse(TxtTecnicoId.Text, out tecnicoId))
                { MessageBox.Show("Inserisci un ID tecnico valido.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            }
            else
            {
                tecnicoId = SessioneUtente.Corrente?.Id ?? 0;
            }

            var dto = new CreaOrdineDto(
                _impiantoId.Value,
                (TipoLavoro)CmbTipoLavoro.SelectedIndex,
                tecnicoId,
                string.IsNullOrWhiteSpace(TxtDescrizione.Text) ? null : TxtDescrizione.Text.Trim(),
                CmbPriorita.SelectedIndex,
                DtPrevista.SelectedDate
            );

            try
            {
                var resp = await _http.PostAsJsonAsync("api/ordini", dto);
                if (resp.IsSuccessStatusCode)
                {
                    var json = await resp.Content.ReadAsStringAsync();
                    var ordine = JsonSerializer.Deserialize<OrdineDto>(json, JsonOpts);
                    MessageBox.Show($"Ordine {ordine?.Numero} aperto con successo!",
                        "OK", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                }
                else
                {
                    var msg = await resp.Content.ReadAsStringAsync();
                    MessageBox.Show($"Errore: {msg}", "Errore", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Errore: {ex.Message}", "Errore", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnAnnulla_Click(object sender, RoutedEventArgs e)
            => DialogResult = false;
    }
}
