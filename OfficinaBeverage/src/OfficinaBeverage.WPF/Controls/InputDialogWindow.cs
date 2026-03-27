using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Officina.WPF.Controls
{
    public class InputDialogWindow : Window
    {
        public string InputText { get; private set; } = "";
        private readonly TextBox _tb = new()
        {
            Margin = new Thickness(0, 0, 0, 12),
            Padding = new Thickness(8, 6, 8, 6),
            FontSize = 14
        };

        public InputDialogWindow(string title, string prompt)
        {
            Title = title;
            Width = 380;
            Height = 170;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;

            var panel = new StackPanel { Margin = new Thickness(20) };
            panel.Children.Add(new TextBlock
            {
                Text = prompt,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            });
            panel.Children.Add(_tb);

            var btnOk = new Button
            {
                Content = "OK",
                Width = 90,
                HorizontalAlignment = HorizontalAlignment.Right,
                Background = new SolidColorBrush(Color.FromRgb(83, 74, 183)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(0, 8, 0, 8),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            btnOk.Click += (_, _) => { InputText = _tb.Text; DialogResult = true; };
            panel.Children.Add(btnOk);

            Content = panel;
            Loaded += (_, _) => _tb.Focus();
        }
    }
}
