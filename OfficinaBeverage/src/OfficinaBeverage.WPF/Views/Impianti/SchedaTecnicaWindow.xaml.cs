using System.Net.Http.Json;
using System.Windows;
using System.Windows.Controls;
using Officina.WPF.Services;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Domain.Enums;

namespace Officina.WPF.Views
{
    public partial class SchedaTecnicaWindow : Window
    {
        private readonly int _impiantoId;
        private readonly System.Net.Http.HttpClient _http;
        public bool Salvato { get; private set; }

        public SchedaTecnicaWindow(ImpiantoDto impianto)
        {
            InitializeComponent();
            _impiantoId = impianto.Id;
            _http = App.GetService<ApiClient>().GetHttpClient();

            // Intestazione
            TxtTitolo.Text = $"Impianto {impianto.Seriale}";
            TxtSottotitolo.Text = $"{impianto.Marca} {impianto.Modello} · Cliente: {impianto.ClienteNome ?? "N/D"}";

            // Precompila se esistono già dati
            TxtMatricola.Text = impianto.Matricola ?? "";
            TxtModello.Text = impianto.Modello ?? "";
            ChkNuovo.IsChecked = impianto.ImpiantoNuovo;

            if (impianto.ValutazioneStato.HasValue && impianto.ValutazioneStato > 0)
                CmbValutazione.SelectedIndex = impianto.ValutazioneStato.Value - 1;

            if (impianto.Categoria == CategoriaImpianto.BevandeCalde)
            {
                CmbCategoria.SelectedIndex = 0;
                if (impianto.TipoPorta.HasValue)
                    CmbTipoPorta.SelectedIndex = (int)impianto.TipoPorta.Value;
                TxtNumCaffe.Text = impianto.NumeroCaffeGrani?.ToString() ?? "";
                TxtNumSolubili.Text = impianto.NumeroSolubili?.ToString() ?? "";
            }
            else if (impianto.Categoria == CategoriaImpianto.BevandeFredde)
            {
                CmbCategoria.SelectedIndex = 1;
                if (impianto.TipologiaValvole.HasValue)
                    CmbValvole.SelectedIndex = (int)impianto.TipologiaValvole.Value;
                TxtFrontale.Text = impianto.TipologiaFrontale ?? "";
                TxtNumAcque.Text = impianto.NumeroAcque?.ToString() ?? "";
                TxtNumBibite.Text = impianto.NumeroBibite?.ToString() ?? "";
            }
        }

        private void CmbCategoria_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PanelCalde == null || PanelFredde == null) return;
            var isCalde = CmbCategoria.SelectedIndex == 0;
            PanelCalde.Visibility = isCalde ? Visibility.Visible : Visibility.Collapsed;
            PanelFredde.Visibility = isCalde ? Visibility.Collapsed : Visibility.Visible;
        }

        private async void BtnSalva_Click(object sender, RoutedEventArgs e)
        {
            // Validazione obbligatori
            if (string.IsNullOrWhiteSpace(TxtMatricola.Text))
            { MessageBox.Show("La matricola è obbligatoria.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (string.IsNullOrWhiteSpace(TxtModello.Text))
            { MessageBox.Show("Il modello è obbligatorio.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (CmbCategoria.SelectedIndex < 0)
            { MessageBox.Show("Seleziona la categoria.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (CmbValutazione.SelectedIndex < 0)
            { MessageBox.Show("Seleziona la valutazione stato.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            var categoria = CmbCategoria.SelectedIndex == 0
                ? CategoriaImpianto.BevandeCalde
                : CategoriaImpianto.BevandeFredde;

            var dto = new AggiornaTecnicaImpiantoDto(
                ImpiantoId: _impiantoId,
                Categoria: categoria,
                Matricola: TxtMatricola.Text.Trim(),
                ValutazioneStato: CmbValutazione.SelectedIndex + 1,
                ImpiantoNuovo: ChkNuovo.IsChecked == true,
                TipologiaValvole: categoria == CategoriaImpianto.BevandeFredde && CmbValvole.SelectedIndex >= 0
                    ? (TipologiaValvole)CmbValvole.SelectedIndex : null,
                TipologiaFrontale: categoria == CategoriaImpianto.BevandeFredde ? TxtFrontale.Text.Trim() : null,
                NumeroAcque: categoria == CategoriaImpianto.BevandeFredde && int.TryParse(TxtNumAcque.Text, out var na) ? na : null,
                NumeroBibite: categoria == CategoriaImpianto.BevandeFredde && int.TryParse(TxtNumBibite.Text, out var nb) ? nb : null,
                TipoPorta: categoria == CategoriaImpianto.BevandeCalde && CmbTipoPorta.SelectedIndex >= 0
                    ? (TipoPorta)CmbTipoPorta.SelectedIndex : null,
                NumeroCaffeGrani: categoria == CategoriaImpianto.BevandeCalde && int.TryParse(TxtNumCaffe.Text, out var nc) ? nc : null,
                NumeroSolubili: categoria == CategoriaImpianto.BevandeCalde && int.TryParse(TxtNumSolubili.Text, out var ns) ? ns : null
            );

            try
            {
                var resp = await _http.PutAsJsonAsync($"api/impianti/{_impiantoId}/tecnica", dto);
                if (resp.IsSuccessStatusCode)
                {
                    Salvato = true;
                    DialogResult = true;
                }
                else
                {
                    var msg = await resp.Content.ReadAsStringAsync();
                    MessageBox.Show($"Errore salvataggio: {msg}", "Errore", MessageBoxButton.OK, MessageBoxImage.Error);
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
