using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Officina.WPF.ViewModels;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Domain.Enums;

namespace Officina.WPF.Views
{
    public partial class ImpiantiPage : Page
    {
        private readonly ImpiantiViewModel _vm;

        public ImpiantiPage()
        {
            InitializeComponent();
            _vm = App.GetService<ImpiantiViewModel>();
            DataContext = _vm;
            Loaded += async (_, _) => await _vm.CaricaAsync();
        }

        private async void BtnCerca_Click(object sender, RoutedEventArgs e)
            => await _vm.CercaPerSerialeAsync();

        private async void BtnTutti_Click(object sender, RoutedEventArgs e)
        {
            _vm.CercaSeriale = string.Empty;
            await _vm.CaricaAsync();
        }

        private void GridImpianti_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var imp = _vm.ImpiantoSelezionato;
            if (imp == null)
            {
                TxtNessuno.Visibility = Visibility.Visible;
                ScrollDettaglio.Visibility = Visibility.Collapsed;
                return;
            }

            TxtNessuno.Visibility = Visibility.Collapsed;
            ScrollDettaglio.Visibility = Visibility.Visible;

            TxtSeriale.Text = imp.Seriale;
            TxtMarcaModello.Text = $"{imp.Marca} {imp.Modello}";
            TxtMatricola.Text = imp.Matricola ?? "—";
            TxtValutazione.Text = imp.ValutazioneStato.HasValue
                ? $"{imp.ValutazioneStato}/5 {new string('★', imp.ValutazioneStato.Value)}{new string('☆', 5 - imp.ValutazioneStato.Value)}"
                : "—";

            BadgeNuovo.Visibility = imp.ImpiantoNuovo ? Visibility.Visible : Visibility.Collapsed;

            if (imp.Categoria == CategoriaImpianto.BevandeCalde)
            {
                BadgeCategoria.Background = new SolidColorBrush(Color.FromRgb(250, 238, 218));
                TxtCategoria.Text = "☕ Bevande calde";
                TxtCategoria.Foreground = new SolidColorBrush(Color.FromRgb(99, 56, 6));
                var parti = new List<string>();
                if (imp.TipoPorta.HasValue) parti.Add($"Porta: {imp.TipoPorta}");
                if (imp.NumeroCaffeGrani.HasValue) parti.Add($"Caffè grani: {imp.NumeroCaffeGrani}");
                if (imp.NumeroSolubili.HasValue) parti.Add($"Solubili: {imp.NumeroSolubili}");
                TxtSpecifiche.Text = parti.Count > 0 ? string.Join(" · ", parti) : "Nessuna specifica inserita";
            }
            else if (imp.Categoria == CategoriaImpianto.BevandeFredde)
            {
                BadgeCategoria.Background = new SolidColorBrush(Color.FromRgb(225, 245, 238));
                TxtCategoria.Text = "🧊 Bevande fredde";
                TxtCategoria.Foreground = new SolidColorBrush(Color.FromRgb(8, 80, 65));
                var parti = new List<string>();
                if (imp.TipologiaValvole.HasValue) parti.Add($"Valvole: {imp.TipologiaValvole}");
                if (!string.IsNullOrEmpty(imp.TipologiaFrontale)) parti.Add($"Frontale: {imp.TipologiaFrontale}");
                if (imp.NumeroAcque.HasValue) parti.Add($"Acque: {imp.NumeroAcque}");
                if (imp.NumeroBibite.HasValue) parti.Add($"Bibite: {imp.NumeroBibite}");
                TxtSpecifiche.Text = parti.Count > 0 ? string.Join(" · ", parti) : "Nessuna specifica inserita";
            }
            else
            {
                BadgeCategoria.Background = new SolidColorBrush(Color.FromRgb(241, 239, 232));
                TxtCategoria.Text = "Categoria non impostata";
                TxtCategoria.Foreground = new SolidColorBrush(Color.FromRgb(68, 68, 65));
                TxtSpecifiche.Text = "Apri la scheda tecnica per inserire le specifiche";
            }
        }

        private async void BtnSchedaTecnica_Click(object sender, RoutedEventArgs e)
        {
            if (_vm.ImpiantoSelezionato == null) return;

            var dlg = new SchedaTecnicaWindow(_vm.ImpiantoSelezionato)
            {
                Owner = Window.GetWindow(this)
            };

            if (dlg.ShowDialog() == true)
            {
                await _vm.CaricaAsync();
                // Riseleziona lo stesso impianto per aggiornare il pannello
                var aggiornato = _vm.Impianti.FirstOrDefault(
                    i => i.Id == _vm.ImpiantoSelezionato?.Id);
                if (aggiornato != null)
                {
                    _vm.ImpiantoSelezionato = aggiornato;
                    GridImpianti_SelectionChanged(sender, null!);
                }
            }
        }
    }
}
