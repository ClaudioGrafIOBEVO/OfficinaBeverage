using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Officina.WPF.Services;
using Officina.WPF.ViewModels;
using OfficinaBeverage.Domain.Enums;

namespace Officina.WPF.Views
{
    public partial class OrdiniPage : Page
    {
        private readonly OrdiniViewModel _vm;

        public OrdiniPage()
        {
            InitializeComponent();
            _vm = App.GetService<OrdiniViewModel>();
            DataContext = _vm;
            Loaded += async (_, _) => await _vm.CaricaAsync();
        }

        private async void BtnAggiorna_Click(object sender, RoutedEventArgs e)
            => await _vm.CaricaAsync();

        private async void BtnNuovoOrdine_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new NuovoOrdineWindow { Owner = Window.GetWindow(this) };
            if (dlg.ShowDialog() == true)
                await _vm.CaricaAsync();
        }

        private async void GridOrdini_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_vm.OrdineSelezionato == null)
            {
                TxtNessunOrdine.Visibility = Visibility.Visible;
                ScrollDettaglio.Visibility = Visibility.Collapsed;
                return;
            }

            TxtNessunOrdine.Visibility = Visibility.Collapsed;
            ScrollDettaglio.Visibility = Visibility.Visible;

            var o = _vm.OrdineSelezionato;
            TxtNumero.Text = o.Numero;
            TxtTipoImpianto.Text = $"{o.TipoLavoro} · {o.ImpiantoSeriale} ({o.ImpiantoTipo})";
            TxtStato.Text = o.Stato.ToString();
            TxtTecnico.Text = o.TecnicoNome;
            TxtApertura.Text = o.DataApertura.ToString("dd/MM/yyyy");
            ListFasi.ItemsSource = o.Fasi;
        }

        private async void BtnAvanzaFase_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int faseId && _vm.OrdineSelezionato != null)
            {
                var fase = _vm.OrdineSelezionato.Fasi.FirstOrDefault(f => f.Id == faseId);
                if (fase == null) return;

                var nuovoStato = fase.Stato == StatoFase.DaFare
                    ? StatoFase.InCorso
                    : StatoFase.Completata;

                await _vm.AvanzaFaseAsync(nuovoStato);

                if (_vm.OrdineSelezionato != null)
                    ListFasi.ItemsSource = _vm.OrdineSelezionato.Fasi;
            }
        }

        private async void BtnAggiungiFrigo_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.OrdineSelezionato == null) return;

            var http = App.GetService<ApiClient>().GetHttpClient();
            var resp = await http.PostAsync(
                $"api/ProceduraCarico/aggiungi-frigo/{_vm.OrdineSelezionato.Id}", null);

            if (resp.IsSuccessStatusCode)
            {
                await _vm.SelezionaOrdineAsync(_vm.OrdineSelezionato);
                if (_vm.OrdineSelezionato != null)
                    ListFasi.ItemsSource = _vm.OrdineSelezionato.Fasi;
                MessageBox.Show("Fase 'Riparazione frigo' aggiunta!",
                    "OK", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                var msg = await resp.Content.ReadAsStringAsync();
                MessageBox.Show($"Errore: {msg}", "Errore", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
