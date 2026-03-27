using System.Windows;
using System.Windows.Threading;
using Officina.WPF.ViewModels;
using Officina.WPF.Views.Dashboard;

namespace Officina.WPF.Views
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer _orologio = new() { Interval = TimeSpan.FromSeconds(30) };

        public MainWindow()
        {
            InitializeComponent();

            if (SessioneUtente.Corrente != null)
            {
                TxtNomeUtente.Text = $"{SessioneUtente.Corrente.Nome} {SessioneUtente.Corrente.Cognome}";
                TxtRuoloUtente.Text = SessioneUtente.Corrente.Ruolo.ToString();
            }

            _orologio.Tick += (_, _) => TxtOra.Text = DateTime.Now.ToString("HH:mm");
            TxtOra.Text = DateTime.Now.ToString("HH:mm");
            _orologio.Start();

            NavigaA("Dashboard");
        }

        private void NavButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button btn && btn.Tag is string tag)
                NavigaA(tag);
        }

        private void NavigaA(string pagina)
        {
            TxtPaginaTitolo.Text = pagina switch
            {
                "Dashboard" => "Dashboard",
                "Impianti"  => "Gestione Impianti",
                "Ordini"    => "Ordini di Lavoro",
                "Magazzino" => "Magazzino",
                "Collaudo"  => "Collaudo & Test",
                "Carico"    => "Carico magazzino",
                "Accessori"   => "Accessori (Banchi e Teste filtro)",
                "Lavorazioni" => "Le mie lavorazioni",
                _           => pagina
            };

            System.Windows.Controls.Page page = pagina switch
            {
                "Dashboard" => new DashboardPage(),
                "Impianti"  => new ImpiantiPage(),
                "Ordini"    => new OrdiniPage(),
                "Magazzino" => new MagazzinoPage(),
                "Collaudo"  => new CollaudoPage(),
                "Carico"    => new ProceduraCaricoPage(),
                "Accessori"   => new AccessoriPage(),
                "Lavorazioni" => new LavorazioniPage(),
                _           => new DashboardPage()
            };

            ContentFrame.Navigate(page);
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            App.GetService<Services.ApiClient>().Logout();
            var login = App.GetService<LoginWindow>();
            login.Show();
            Close();
        }
    }
}
