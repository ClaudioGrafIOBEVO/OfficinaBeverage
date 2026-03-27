using System.Windows;
using Officina.WPF.ViewModels;

namespace Officina.WPF.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow(LoginViewModel vm)
        {
            InitializeComponent();
            DataContext = vm;
            vm.LoginSuccess += OnLoginSuccess;
        }

        private void OnLoginSuccess(object? sender, EventArgs e)
        {
            var main = App.GetService<MainWindow>();
            main.Show();
            Close();
        }

        private void Header_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
            else
                DragMove();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            if (DataContext is LoginViewModel vm)
            {
                vm.Password = PwdPassword.Password;
                vm.LoginCommand.Execute(null);
            }
        }
    }
}
