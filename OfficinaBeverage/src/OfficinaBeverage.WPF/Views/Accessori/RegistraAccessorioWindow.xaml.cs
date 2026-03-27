using System.Net.Http.Json;
using System.Windows;
using Officina.WPF.Services;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Domain.Enums;

namespace Officina.WPF.Views
{
    public partial class RegistraAccessorioWindow : Window
    {
        private readonly System.Net.Http.HttpClient _http;

        public RegistraAccessorioWindow()
        {
            InitializeComponent();
            _http = App.GetService<ApiClient>().GetHttpClient();
        }

        private async void BtnRegistra_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtMatricola.Text))
            { MessageBox.Show("La matricola è obbligatoria.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (CmbTipo.SelectedIndex < 0)
            { MessageBox.Show("Seleziona il tipo.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            var tipo = CmbTipo.SelectedIndex == 0
                ? TipoAccessorio.BancoDiAppoggio
                : TipoAccessorio.TestaFiltro;

            var dto = new CreaAccessorioDto(
                TxtMatricola.Text.Trim(),
                tipo,
                string.IsNullOrWhiteSpace(TxtModello.Text) ? null : TxtModello.Text.Trim(),
                ChkNuovo.IsChecked == true,
                CmbValutazione.SelectedIndex >= 0 ? CmbValutazione.SelectedIndex + 1 : null,
                string.IsNullOrWhiteSpace(TxtNote.Text) ? null : TxtNote.Text.Trim()
            );

            try
            {
                var resp = await _http.PostAsJsonAsync("api/accessori", dto);
                if (resp.IsSuccessStatusCode)
                {
                    MessageBox.Show($"Accessorio {dto.Matricola} registrato con successo!",
                        "OK", MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                }
                else
                {
                    var msg = await resp.Content.ReadAsStringAsync();
                    MessageBox.Show($"Errore: {msg}", "Errore", MessageBoxButton.OK, MessageBoxImage.Error);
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
