using Officina.WPF.Controls;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Officina.WPF.Services;
using OfficinaBeverage.Domain.Enums;

namespace Officina.WPF.Views
{
    public partial class ProceduraCaricoPage : Page
    {
        private readonly HttpClient _http;
        private int? _impiantoIdEsistente;

        private static readonly JsonSerializerOptions JsonOpts = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ProceduraCaricoPage()
        {
            InitializeComponent();
            _http = App.GetService<ApiClient>().GetHttpClient();
            Loaded += async (_, _) => await CaricaDisponibili();
        }

        private void CmbCategoria_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PanelCalde == null || PanelFredde == null) return;
            var isCalde = CmbCategoria.SelectedIndex == 0;
            PanelCalde.Visibility = isCalde ? Visibility.Visible : Visibility.Collapsed;
            PanelFredde.Visibility = isCalde ? Visibility.Collapsed : Visibility.Visible;
        }

        private async void BtnVerifica_Click(object sender, RoutedEventArgs e)
        {
            var seriale = TxtSeriale.Text.Trim();
            if (string.IsNullOrEmpty(seriale)) return;

            LoadingBar.Visibility = Visibility.Visible;
            PanelEsito.Visibility = Visibility.Collapsed;
            PanelDati.Visibility = Visibility.Collapsed;
            PanelSuccesso.Visibility = Visibility.Collapsed;

            try
            {
                var resp = await _http.GetAsync($"api/ProceduraCarico/verifica/{seriale}");
                var json = await resp.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<JsonElement>(json, JsonOpts);

                var esiste = result.GetProperty("esiste").GetBoolean();
                var messaggio = result.GetProperty("messaggio").GetString();

                PanelEsito.Visibility = Visibility.Visible;
                TxtEsito.Text = messaggio;

                if (esiste)
                {
                    _impiantoIdEsistente = result.GetProperty("impiantoId").GetInt32();
                    PanelEsito.Background = new SolidColorBrush(Color.FromRgb(230, 241, 251));
                    TxtEsito.Foreground = new SolidColorBrush(Color.FromRgb(12, 68, 124));
                    TxtTipo.Text = result.TryGetProperty("tipo", out var t) ? t.GetString() ?? "" : "";
                    TxtMarca.Text = result.TryGetProperty("marca", out var m) ? m.GetString() ?? "" : "";
                    TxtModello.Text = result.TryGetProperty("modello", out var mo) ? mo.GetString() ?? "" : "";
                }
                else
                {
                    _impiantoIdEsistente = null;
                    PanelEsito.Background = new SolidColorBrush(Color.FromRgb(225, 245, 238));
                    TxtEsito.Foreground = new SolidColorBrush(Color.FromRgb(8, 80, 65));
                }

                PanelDati.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                PanelEsito.Visibility = Visibility.Visible;
                PanelEsito.Background = new SolidColorBrush(Color.FromRgb(252, 235, 235));
                TxtEsito.Text = $"Errore: {ex.Message}";
                TxtEsito.Foreground = new SolidColorBrush(Color.FromRgb(121, 31, 31));
            }
            finally
            {
                LoadingBar.Visibility = Visibility.Collapsed;
            }
        }

        private async void BtnConferma_Click(object sender, RoutedEventArgs e)
        {
            var seriale = TxtSeriale.Text.Trim();
            if (string.IsNullOrEmpty(seriale)) return;

            // Validazione obbligatori
            if (string.IsNullOrWhiteSpace(TxtModello.Text))
            { MessageBox.Show("Il modello è obbligatorio.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (string.IsNullOrWhiteSpace(TxtMatricola.Text))
            { MessageBox.Show("La matricola è obbligatoria.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (CmbCategoria.SelectedIndex < 0)
            { MessageBox.Show("Seleziona la categoria.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (CmbValutazione.SelectedIndex < 0)
            { MessageBox.Show("Seleziona la valutazione stato.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            LoadingBar.Visibility = Visibility.Visible;

            try
            {
                // Step 1: carica impianto base
                var dtoCarico = new
                {
                    seriale,
                    impiantoId = _impiantoIdEsistente,
                    tipo = TxtTipo.Text.Trim(),
                    marca = TxtMarca.Text.Trim(),
                    modello = TxtModello.Text.Trim(),
                    clienteId = (int?)null,
                    note = TxtNote.Text.Trim()
                };

                var respCarico = await _http.PostAsJsonAsync("api/ProceduraCarico/carica", dtoCarico);
                if (!respCarico.IsSuccessStatusCode)
                {
                    MessageBox.Show("Errore nel carico impianto.", "Errore", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var jsonCarico = await respCarico.Content.ReadAsStringAsync();
                var resultCarico = JsonSerializer.Deserialize<JsonElement>(jsonCarico, JsonOpts);
                var impiantoId = resultCarico.GetProperty("impiantoId").GetInt32();

                // Step 2: salva scheda tecnica
                var categoria = CmbCategoria.SelectedIndex == 0
                    ? CategoriaImpianto.BevandeCalde
                    : CategoriaImpianto.BevandeFredde;

                var dtoTecnica = new
                {
                    impiantoId,
                    categoria = (int)categoria,
                    matricola = TxtMatricola.Text.Trim(),
                    valutazioneStato = CmbValutazione.SelectedIndex + 1,
                    impiantoNuovo = ChkNuovo.IsChecked == true,
                    tipologiaValvole = categoria == CategoriaImpianto.BevandeFredde && CmbValvole.SelectedIndex >= 0
                        ? (int?)CmbValvole.SelectedIndex : null,
                    tipologiaFrontale = categoria == CategoriaImpianto.BevandeFredde
                        ? TxtFrontale.Text.Trim() : null,
                    numeroAcque = categoria == CategoriaImpianto.BevandeFredde && int.TryParse(TxtNumAcque.Text, out var na) ? (int?)na : null,
                    numeroBibite = categoria == CategoriaImpianto.BevandeFredde && int.TryParse(TxtNumBibite.Text, out var nb) ? (int?)nb : null,
                    tipoPorta = categoria == CategoriaImpianto.BevandeCalde && CmbTipoPorta.SelectedIndex >= 0
                        ? (int?)CmbTipoPorta.SelectedIndex : null,
                    numeroCaffeGrani = categoria == CategoriaImpianto.BevandeCalde && int.TryParse(TxtNumCaffe.Text, out var nc) ? (int?)nc : null,
                    numeroSolubili = categoria == CategoriaImpianto.BevandeCalde && int.TryParse(TxtNumSolubili.Text, out var ns) ? (int?)ns : null
                };

                await _http.PutAsJsonAsync($"api/impianti/{impiantoId}/tecnica", dtoTecnica);

                PanelDati.Visibility = Visibility.Collapsed;
                PanelEsito.Visibility = Visibility.Collapsed;
                PanelSuccesso.Visibility = Visibility.Visible;
                TxtSuccesso.Text = $"Impianto {seriale} caricato — categoria: {categoria}, valutazione: {CmbValutazione.SelectedIndex + 1}/5";

                await CaricaDisponibili();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Errore: {ex.Message}", "Errore", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                LoadingBar.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            TxtSeriale.Text = "";
            TxtTipo.Text = "";
            TxtMarca.Text = "";
            TxtModello.Text = "";
            TxtMatricola.Text = "";
            TxtNote.Text = "";
            TxtFrontale.Text = "";
            TxtNumAcque.Text = "";
            TxtNumBibite.Text = "";
            TxtNumCaffe.Text = "";
            TxtNumSolubili.Text = "";
            CmbCategoria.SelectedIndex = -1;
            CmbValutazione.SelectedIndex = -1;
            CmbValvole.SelectedIndex = -1;
            CmbTipoPorta.SelectedIndex = -1;
            ChkNuovo.IsChecked = false;
            PanelEsito.Visibility = Visibility.Collapsed;
            PanelDati.Visibility = Visibility.Collapsed;
            PanelSuccesso.Visibility = Visibility.Collapsed;
            PanelCalde.Visibility = Visibility.Collapsed;
            PanelFredde.Visibility = Visibility.Collapsed;
            _impiantoIdEsistente = null;
        }

        private async Task CaricaDisponibili()
        {
            try
            {
                var resp = await _http.GetAsync("api/ProceduraCarico/disponibili");
                if (!resp.IsSuccessStatusCode) return;
                var json = await resp.Content.ReadAsStringAsync();
                var list = JsonSerializer.Deserialize<List<JsonElement>>(json, JsonOpts);
                GridDisponibili.ItemsSource = list?.Select(x => new
                {
                    id = x.GetProperty("id").GetInt32(),
                    seriale = x.GetProperty("seriale").GetString(),
                    tipo = x.GetProperty("tipo").GetString(),
                    marca = x.TryGetProperty("marca", out var m) ? m.GetString() : "",
                    cliente = x.TryGetProperty("cliente", out var c) ? c.GetString() : "",
                    dataIngresso = x.GetProperty("dataIngresso").GetDateTime()
                }).ToList();
            }
            catch { }
        }

        private async void BtnAggiornaDispo_Click(object sender, RoutedEventArgs e)
            => await CaricaDisponibili();

        private async void BtnPrendiInCarico_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not int impiantoId) return;

            var dlg = new InputDialogWindow("Assegna tecnico",
                "Inserisci ID tecnico (es. 2 = Ferretti, 3 = Bruno):");
            dlg.Owner = Window.GetWindow(this);
            if (dlg.ShowDialog() != true) return;
            if (!int.TryParse(dlg.InputText, out int tecnicoId)) return;

            var adminId = Officina.WPF.ViewModels.SessioneUtente.Corrente?.Id ?? 0;
            LoadingBar.Visibility = Visibility.Visible;

            try
            {
                var dto = new
                {
                    impiantoId, tecnicoId, responsabileId = adminId,
                    tipoLavoro = 0, priorita = 0,
                    descrizione = (string?)null,
                    dataChiusuraPrevista = (DateTime?)null
                };

                var resp = await _http.PostAsJsonAsync("api/ProceduraCarico/prendi-in-carico", dto);
                var json = await resp.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<JsonElement>(json, JsonOpts);
                MessageBox.Show(result.GetProperty("messaggio").GetString(),
                    "Ordine creato", MessageBoxButton.OK, MessageBoxImage.Information);
                await CaricaDisponibili();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Errore: {ex.Message}", "Errore", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                LoadingBar.Visibility = Visibility.Collapsed;
            }
        }
    }
}
