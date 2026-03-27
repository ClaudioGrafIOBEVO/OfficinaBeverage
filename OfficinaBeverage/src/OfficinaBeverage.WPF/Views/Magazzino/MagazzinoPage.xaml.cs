using System.Windows;
using System.Windows.Controls;
using Officina.WPF.ViewModels;

namespace Officina.WPF.Views
{
    public partial class MagazzinoPage : Page
    {
        private readonly MagazzinoViewModel _vm;
        public MagazzinoPage()
        {
            InitializeComponent();
            _vm = App.GetService<MagazzinoViewModel>();
            DataContext = _vm;
            Loaded += async (_, _) => await _vm.CaricaAsync();
        }

        private async void BtnAggiorna_Click(object sender, RoutedEventArgs e)
            => await _vm.CaricaAsync();
    }
}
