using System.Windows.Controls;
using Officina.WPF.ViewModels;

namespace Officina.WPF.Views
{
    // Le classi con XAML sono nei rispettivi file .xaml.cs
    // Qui rimangono solo le pagine senza XAML

    public class CollaudoPage : Page
    {
        private readonly CollaudoViewModel _vm;
        public CollaudoPage()
        {
            _vm = App.GetService<CollaudoViewModel>();
            DataContext = _vm;
        }
    }
}
