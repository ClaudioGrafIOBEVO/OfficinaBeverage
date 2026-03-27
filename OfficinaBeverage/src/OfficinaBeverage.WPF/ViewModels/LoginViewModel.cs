using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Officina.WPF.Services;

namespace Officina.WPF.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly ApiClient _api;

    public event EventHandler? LoginSuccess;

    [ObservableProperty] private string email = string.Empty;
    [ObservableProperty] private string password = string.Empty;
    [ObservableProperty] private string errorMessage = string.Empty;
    [ObservableProperty] private bool hasError;
    [ObservableProperty] private bool isLoading;

    public LoginViewModel(ApiClient api) => _api = api;

    [RelayCommand]
    public async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Inserisci email e password.";
            HasError = true;
            return;
        }

        IsLoading = true;
        HasError = false;

        try
        {
            var token = await _api.LoginAsync(Email, Password);

            if (token is null)
            {
                ErrorMessage = "Credenziali non valide. Riprova.";
                HasError = true;
                return;
            }

            SessioneUtente.Corrente = token.Utente;
            LoginSuccess?.Invoke(this, EventArgs.Empty);
        }
        catch (HttpRequestException ex)
        {
            ErrorMessage = $"Errore connessione: {ex.Message}";
            HasError = true;
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Errore: {ex.Message}";
            HasError = true;
        }
        finally
        {
            IsLoading = false;
        }
    }
}
