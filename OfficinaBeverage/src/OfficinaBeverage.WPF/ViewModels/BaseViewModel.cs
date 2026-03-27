using CommunityToolkit.Mvvm.ComponentModel;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Domain.Enums;

namespace Officina.WPF.ViewModels;

// ── Sessione utente corrente ──────────────────────────────────────────────────
public static class SessioneUtente
{
    public static UtenteDto? Corrente { get; set; }
    public static bool IsAdmin => Corrente?.Ruolo is RuoloUtente.Admin or RuoloUtente.ResponsabileOfficina;
    public static bool IsMagazziniere => Corrente?.Ruolo == RuoloUtente.Magazziniere || IsAdmin;
    public static bool IsTecnico => Corrente?.Ruolo == RuoloUtente.Tecnico || IsAdmin;
    public static int? MagazzinoPersonaleId => Corrente?.MagazzinoPersonaleId;
}

// ── Base ViewModel con supporto loading/errori ────────────────────────────────
public abstract partial class BaseViewModel : ObservableObject
{
    [ObservableProperty] private bool isLoading;
    [ObservableProperty] private string? errorMessage;
    [ObservableProperty] private bool hasError;
    [ObservableProperty] private string? statusMessage;

    protected void SetError(string msg)
    {
        ErrorMessage = msg;
        HasError = true;
        StatusMessage = null;
    }

    protected void ClearError()
    {
        ErrorMessage = null;
        HasError = false;
    }

    protected void SetStatus(string msg)
    {
        StatusMessage = msg;
        ClearError();
    }

    protected async Task RunAsync(Func<Task> action, string? loadingMsg = null)
    {
        IsLoading = true;
        ClearError();
        if (loadingMsg != null) StatusMessage = loadingMsg;

        try
        {
            await action();
        }
        catch (HttpRequestException)
        {
            SetError("Errore di connessione. Verifica che il server sia raggiungibile.");
        }
        catch (UnauthorizedAccessException)
        {
            SetError("Sessione scaduta. Effettua nuovamente il login.");
        }
        catch (Exception ex)
        {
            SetError($"Errore: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }
}
