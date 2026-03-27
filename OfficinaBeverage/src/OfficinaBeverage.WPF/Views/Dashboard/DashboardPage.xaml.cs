using System.Windows.Controls;
using Officina.WPF.ViewModels;

namespace Officina.WPF.Views.Dashboard
{
    public partial class DashboardPage : Page
    {
        private readonly DashboardViewModel _vm;

        public DashboardPage()
        {
            InitializeComponent();
            _vm = App.GetService<DashboardViewModel>();
            DataContext = _vm;
            Loaded += async (_, _) => await _vm.CaricaAsync();
        }
    }
}
