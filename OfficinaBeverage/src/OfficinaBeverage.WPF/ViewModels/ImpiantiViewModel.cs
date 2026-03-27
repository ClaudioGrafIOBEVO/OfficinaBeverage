using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Domain.Enums;
using Officina.WPF.Services;

namespace Officina.WPF.ViewModels;

public partial class ImpiantiViewModel : BaseViewModel
{
    private readonly ApiClient _api;

    [ObservableProperty] private List<ImpiantoDto> impianti = new();
    [ObservableProperty] private ImpiantoDto? impiantoSelezionato;

    // ── Filtri ────────────────────────────────────────────────────────────────
    [ObservableProperty] private StatoImpianto? filtroStato;
    [ObservableProperty] private string cercaSeriale = string.Empty;

    // ── Nuovo impianto ────────────────────────────────────────────────────────
    [ObservableProperty] private string nuovoSeriale = string.Empty;
    [ObservableProperty] private string nuovoTipo = string.Empty;
    [ObservableProperty] private string nuovaMarca = string.Empty;
    [ObservableProperty] private string nuovoModello = string.Empty;
    [ObservableProperty] private string nuovoAnnoProduzione = string.Empty;
    [ObservableProperty] private DestinazionImpianto nuovaDestinazione = DestinazionImpianto.Cliente;
    [ObservableProperty] private int? nuovoClienteId;
    [ObservableProperty] private string nuoveNote = string.Empty;

    public IEnumerable<StatoImpianto?> StatiImpianto =>
        new StatoImpianto?[] { null }.Concat(Enum.GetValues<StatoImpianto>().Cast<StatoImpianto?>());
    public IEnumerable<DestinazionImpianto> Destinazioni => Enum.GetValues<DestinazionImpianto>();

    public ImpiantiViewModel(ApiClient api) => _api = api;

    [RelayCommand]
    public async Task CaricaAsync()
    {
        await RunAsync(async () =>
        {
            var result = await _api.GetImpiantiAsync(FiltroStato);
            Impianti = result?.ToList() ?? new();
        }, "Caricamento impianti...");
    }

    [RelayCommand]
    public async Task CercaPerSerialeAsync()
    {
        if (string.IsNullOrWhiteSpace(CercaSeriale)) { await CaricaAsync(); return; }

        await RunAsync(async () =>
        {
            var trovato = await _api.GetImpiantoBySeriale(CercaSeriale.Trim());
            Impianti = trovato != null ? new List<ImpiantoDto> { trovato } : new();
        });
    }

    [RelayCommand]
    public async Task RegistraIngressoAsync()
    {
        if (string.IsNullOrWhiteSpace(NuovoSeriale) || string.IsNullOrWhiteSpace(NuovoTipo))
        {
            SetError("Seriale e tipo impianto sono obbligatori.");
            return;
        }

        await RunAsync(async () =>
        {
            var dto = new CreaImpiantoDto(
                NuovoSeriale.Trim(),
                NuovoTipo.Trim(),
                string.IsNullOrEmpty(NuovaMarca) ? null : NuovaMarca,
                string.IsNullOrEmpty(NuovoModello) ? null : NuovoModello,
                string.IsNullOrEmpty(NuovoAnnoProduzione) ? null : NuovoAnnoProduzione,
                NuovaDestinazione,
                NuovoClienteId,
                string.IsNullOrEmpty(NuoveNote) ? null : NuoveNote
            );

            var nuovo = await _api.CreaImpiantoAsync(dto);
            if (nuovo != null)
            {
                SetStatus($"Impianto {nuovo.Seriale} registrato con successo.");
                await CaricaAsync();
                ImpiantoSelezionato = nuovo;

                // Reset form
                NuovoSeriale = NuovoTipo = NuovaMarca = NuovoModello = NuoveNote = string.Empty;
                NuovoClienteId = null;
            }
        }, "Registrazione impianto...");
    }

    [RelayCommand]
    public async Task CaricaFotoAsync()
    {
        if (ImpiantoSelezionato == null) return;

        var dlg = new OpenFileDialog
        {
            Filter = "Immagini|*.jpg;*.jpeg;*.png|PDF|*.pdf|Tutti i file|*.*",
            Multiselect = true,
            Title = "Seleziona allegati per l'impianto"
        };

        if (dlg.ShowDialog() != true) return;

        await RunAsync(async () =>
        {
            foreach (var file in dlg.FileNames)
            {
                var ok = await _api.CaricaAllegatoAsync(ImpiantoSelezionato.Id, file);
                if (!ok) SetError($"Errore nel caricamento di {Path.GetFileName(file)}");
            }
            if (!HasError)
                SetStatus($"{dlg.FileNames.Length} allegato/i caricato/i con successo.");
        }, "Caricamento allegati...");
    }
}
