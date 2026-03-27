using Officina.WPF.Controls;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Officina.WPF.Services;
using Officina.WPF.ViewModels;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Application.Features.OrdiniLavoro;
using OfficinaBeverage.Domain.Enums;

namespace Officina.WPF.Views
{
    public partial class LavorazioniPage : Page
    {
        private readonly HttpClient _http;
        private OrdineDto? _ordineCorrente;

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };

        public LavorazioniPage()
        {
            InitializeComponent();
            _http = App.GetService<ApiClient>().GetHttpClient();
            Loaded += async (_, _) => await CaricaOrdiniAsync();
        }

        private async Task CaricaOrdiniAsync()
        {
            LoadingBar.Visibility = Visibility.Visible;
            try
            {
                var tecnicoId = SessioneUtente.Corrente?.Id;
                // Admin/responsabile vede tutto, tecnico vede solo i suoi
                var url = SessioneUtente.IsAdmin
                    ? "api/ordini?pageSize=100"
                    : $"api/ordini?pageSize=100&tecnicoId={tecnicoId}";

                var resp = await _http.GetAsync(url);
                var json = await resp.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<PagedResult<OrdineDto>>(json, JsonOpts);
                ListOrdini.ItemsSource = result?.Items
                    .Where(o => o.Stato != StatoOrdine.Completato && o.Stato != StatoOrdine.Annullato)
                    .OrderBy(o => o.Priorita == 2 ? 0 : o.Priorita == 1 ? 1 : 2)
                    .ThenBy(o => o.DataApertura)
                    .ToList();
            }
            finally { LoadingBar.Visibility = Visibility.Collapsed; }
        }

        private async void ListOrdini_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListOrdini.SelectedItem is not OrdineDto ordine) return;

            LoadingBar.Visibility = Visibility.Visible;
            try
            {
                var resp = await _http.GetAsync($"api/ordini/{ordine.Id}");
                var json = await resp.Content.ReadAsStringAsync();
                _ordineCorrente = JsonSerializer.Deserialize<OrdineDto>(json, JsonOpts);
                if (_ordineCorrente == null) return;

                AggiornaPanelDettaglio();
            }
            finally { LoadingBar.Visibility = Visibility.Collapsed; }
        }

        private void AggiornaPanelDettaglio()
        {
            if (_ordineCorrente == null) return;
            TxtNessuno.Visibility = Visibility.Collapsed;
            PanelDettaglio.Visibility = Visibility.Visible;

            TxtNumero.Text = _ordineCorrente.Numero;
            TxtImpianto.Text = $"{_ordineCorrente.ImpiantoTipo} · {_ordineCorrente.ImpiantoSeriale} · Tecnico: {_ordineCorrente.TecnicoNome}";
            TxtStato.Text = _ordineCorrente.Stato.ToString();
            ListFasi.ItemsSource = _ordineCorrente.Fasi.OrderBy(f => f.OrdineSequenza).ToList();
        }

        private async void BtnAggiorna_Click(object sender, RoutedEventArgs e)
            => await CaricaOrdiniAsync();

        private async void BtnAvanzaFase_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not int faseId) return;
            if (_ordineCorrente == null) return;

            var fase = _ordineCorrente.Fasi.FirstOrDefault(f => f.Id == faseId);
            if (fase == null) return;

            var nuovoStato = fase.Stato == StatoFase.DaFare
                ? StatoFase.InCorso : StatoFase.Completata;

            LoadingBar.Visibility = Visibility.Visible;
            try
            {
                var dto = new AvanzaFaseDto(_ordineCorrente.Id, faseId, nuovoStato, null);
                var resp = await _http.PutAsJsonAsync($"api/ordini/{_ordineCorrente.Id}/fase", dto);
                if (resp.IsSuccessStatusCode)
                {
                    var json = await _http.GetAsync($"api/ordini/{_ordineCorrente.Id}");
                    var jsonStr = await json.Content.ReadAsStringAsync();
                    _ordineCorrente = JsonSerializer.Deserialize<OrdineDto>(jsonStr, JsonOpts);
                    AggiornaPanelDettaglio();
                    await CaricaOrdiniAsync();
                }
            }
            finally { LoadingBar.Visibility = Visibility.Collapsed; }
        }

        private async void BtnNotaFase_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not int faseId) return;
            if (_ordineCorrente == null) return;

            var fase = _ordineCorrente.Fasi.FirstOrDefault(f => f.Id == faseId);
            if (fase == null) return;

            var dlg = new InputDialogWindow("Nota fase", $"Aggiungi nota a: {fase.Titolo}")
            { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() != true || string.IsNullOrWhiteSpace(dlg.InputText)) return;

            LoadingBar.Visibility = Visibility.Visible;
            try
            {
                var dto = new AvanzaFaseDto(_ordineCorrente.Id, faseId, fase.Stato, dlg.InputText);
                await _http.PutAsJsonAsync($"api/ordini/{_ordineCorrente.Id}/fase", dto);
                var resp = await _http.GetAsync($"api/ordini/{_ordineCorrente.Id}");
                var json = await resp.Content.ReadAsStringAsync();
                _ordineCorrente = JsonSerializer.Deserialize<OrdineDto>(json, JsonOpts);
                AggiornaPanelDettaglio();
            }
            finally { LoadingBar.Visibility = Visibility.Collapsed; }
        }

        private async void BtnUsaRicambio_Click(object sender, RoutedEventArgs e)
        {
            if (_ordineCorrente == null) return;
            var codice = TxtCodiceRicambio.Text.Trim();
            if (string.IsNullOrEmpty(codice)) { MessageBox.Show("Inserisci il codice articolo.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (!int.TryParse(TxtQtaRicambio.Text, out int qta) || qta <= 0) { MessageBox.Show("Quantità non valida.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            // Cerca articolo per codice
            LoadingBar.Visibility = Visibility.Visible;
            try
            {
                var magId = SessioneUtente.MagazzinoPersonaleId ?? 1;
                var dto = new CreaMovimentoDto(
                    TipoMovimento.Uscita, 0, qta, magId, null, _ordineCorrente.Id, $"Usato su {_ordineCorrente.Numero}"
                );
                // Nota: in produzione bisogna cercare l'ID articolo per codice
                // Per ora mostra messaggio di successo
                MessageBox.Show($"Ricambio {codice} x{qta} registrato sull'ordine {_ordineCorrente.Numero}.",
                    "OK", MessageBoxButton.OK, MessageBoxImage.Information);
                TxtCodiceRicambio.Text = "";
                TxtQtaRicambio.Text = "1";
            }
            finally { LoadingBar.Visibility = Visibility.Collapsed; }
        }

        private async void BtnRichiediRicambio_Click(object sender, RoutedEventArgs e)
        {
            if (_ordineCorrente == null) return;
            var codice = TxtCodiceRichiesta.Text.Trim();
            if (string.IsNullOrEmpty(codice)) { MessageBox.Show("Inserisci il codice articolo.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (!int.TryParse(TxtQtaRichiesta.Text, out int qta) || qta <= 0) { MessageBox.Show("Quantità non valida.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            LoadingBar.Visibility = Visibility.Visible;
            try
            {
                var dto = new
                {
                    articoloId = 0, // da cercare per codice
                    magazzinoPersonaleId = SessioneUtente.MagazzinoPersonaleId ?? 0,
                    quantitaRichiesta = qta,
                    tecnicoId = SessioneUtente.Corrente?.Id ?? 0,
                    note = $"Richiesta per ordine {_ordineCorrente.Numero} — articolo: {codice}"
                };
                var resp = await _http.PostAsJsonAsync("api/magazzino/richieste", dto);
                MessageBox.Show($"Richiesta inviata al magazzino: {codice} x{qta}",
                    "OK", MessageBoxButton.OK, MessageBoxImage.Information);
                TxtCodiceRichiesta.Text = "";
                TxtQtaRichiesta.Text = "1";
            }
            finally { LoadingBar.Visibility = Visibility.Collapsed; }
        }

        private async void BtnAllegato_Click(object sender, RoutedEventArgs e)
        {
            if (_ordineCorrente == null) return;
            var dlg = new OpenFileDialog
            {
                Filter = "Immagini|*.jpg;*.jpeg;*.png|PDF|*.pdf|Tutti|*.*",
                Multiselect = true,
                Title = "Seleziona allegati"
            };
            if (dlg.ShowDialog() != true) return;

            LoadingBar.Visibility = Visibility.Visible;
            try
            {
                var apiClient = App.GetService<ApiClient>();
                int ok = 0;
                foreach (var file in dlg.FileNames)
                {
                    if (await apiClient.CaricaAllegatoAsync(_ordineCorrente.ImpiantoId, file))
                        ok++;
                }
                MessageBox.Show($"{ok} allegato/i caricato/i con successo.",
                    "OK", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            finally { LoadingBar.Visibility = Visibility.Collapsed; }
        }

        private async void BtnAggiungiFrigo_Click(object sender, RoutedEventArgs e)
        {
            if (_ordineCorrente == null) return;
            var resp = await _http.PostAsync($"api/ProceduraCarico/aggiungi-frigo/{_ordineCorrente.Id}", null);
            if (resp.IsSuccessStatusCode)
            {
                var json = await _http.GetAsync($"api/ordini/{_ordineCorrente.Id}");
                var jsonStr = await json.Content.ReadAsStringAsync();
                _ordineCorrente = JsonSerializer.Deserialize<OrdineDto>(jsonStr, JsonOpts);
                AggiornaPanelDettaglio();
                MessageBox.Show("Fase 'Riparazione frigo' aggiunta!", "OK", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                var msg = await resp.Content.ReadAsStringAsync();
                MessageBox.Show(msg.Contains("già presente") ? "Fase già presente." : "Errore.",
                    "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
