using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Application.Features.OrdiniLavoro;
using OfficinaBeverage.Domain.Enums;
using Officina.WPF.Services;

namespace Officina.WPF.ViewModels;

public partial class OrdiniViewModel : BaseViewModel
{
    private readonly ApiClient _api;

    // ── Lista ─────────────────────────────────────────────────────────────────
    [ObservableProperty] private List<OrdineDto> ordini = new();
    [ObservableProperty] private OrdineDto? ordineSelezionato;
    [ObservableProperty] private int paginaCorrente = 1;
    [ObservableProperty] private int totalePagine;
    [ObservableProperty] private int totaleOrdini;

    // ── Filtri ────────────────────────────────────────────────────────────────
    [ObservableProperty] private StatoOrdine? filtroStato;
    [ObservableProperty] private string testoCerca = string.Empty;

    // ── Nuovo ordine ──────────────────────────────────────────────────────────
    [ObservableProperty] private int nuovoImpiantoId;
    [ObservableProperty] private TipoLavoro nuovoTipoLavoro = TipoLavoro.Assemblaggio;
    [ObservableProperty] private int nuovoTecnicoId;
    [ObservableProperty] private string nuovaDescrizione = string.Empty;
    [ObservableProperty] private int nuovaPriorita;
    [ObservableProperty] private DateTime? nuovaDataPrevista;

    // ── Fase selezionata ──────────────────────────────────────────────────────
    [ObservableProperty] private FaseDto? faseSelezionata;
    [ObservableProperty] private string noteFase = string.Empty;

    // ── Enums per ComboBox ────────────────────────────────────────────────────
    public IEnumerable<StatoOrdine?> StatiOrdine =>
        new StatoOrdine?[] { null }.Concat(Enum.GetValues<StatoOrdine>().Cast<StatoOrdine?>());

    public IEnumerable<TipoLavoro> TipiLavoro => Enum.GetValues<TipoLavoro>();
    public IEnumerable<StatoFase> StatiFase => Enum.GetValues<StatoFase>();

    public bool CanModify => SessioneUtente.IsAdmin;
    public bool CanAvanzaFase => OrdineSelezionato != null && SessioneUtente.IsTecnico;

    public OrdiniViewModel(ApiClient api) => _api = api;

    // ── CARICA ────────────────────────────────────────────────────────────────
    [RelayCommand]
    public async Task CaricaAsync()
    {
        await RunAsync(async () =>
        {
            var tecnicoId = SessioneUtente.IsAdmin ? null : (int?)SessioneUtente.Corrente?.Id;
            var result = await _api.GetOrdiniAsync(FiltroStato, tecnicoId, PaginaCorrente);

            if (result != null)
            {
                Ordini = result.Items.ToList();
                TotaleOrdini = result.TotalCount;
                TotalePagine = result.TotalPages;
            }
        }, "Caricamento ordini...");
    }

    [RelayCommand]
    public async Task CercaAsync() { PaginaCorrente = 1; await CaricaAsync(); }

    [RelayCommand]
    public async Task PaginaPrecedenteAsync()
    {
        if (PaginaCorrente > 1) { PaginaCorrente--; await CaricaAsync(); }
    }

    [RelayCommand]
    public async Task PaginaSuccessivaAsync()
    {
        if (PaginaCorrente < TotalePagine) { PaginaCorrente++; await CaricaAsync(); }
    }

    // ── SELEZIONE ─────────────────────────────────────────────────────────────
    [RelayCommand]
    public async Task SelezionaOrdineAsync(OrdineDto ordine)
    {
        await RunAsync(async () =>
        {
            OrdineSelezionato = await _api.GetOrdineAsync(ordine.Id);
            FaseSelezionata = null;
        });
    }

    // ── CREA ORDINE ───────────────────────────────────────────────────────────
    [RelayCommand(CanExecute = nameof(CanModify))]
    public async Task CreaOrdineAsync()
    {
        if (NuovoImpiantoId == 0 || NuovoTecnicoId == 0)
        {
            SetError("Seleziona impianto e tecnico.");
            return;
        }

        await RunAsync(async () =>
        {
            var dto = new CreaOrdineDto(
                NuovoImpiantoId,
                NuovoTipoLavoro,
                NuovoTecnicoId,
                NuovaDescrizione,
                NuovaPriorita,
                NuovaDataPrevista
            );

            var nuovo = await _api.CreaOrdineAsync(dto);
            if (nuovo != null)
            {
                SetStatus($"Ordine {nuovo.Numero} creato con successo.");
                await CaricaAsync();
                OrdineSelezionato = nuovo;
            }
        }, "Creazione ordine...");
    }

    // ── AVANZA FASE ───────────────────────────────────────────────────────────
    [RelayCommand(CanExecute = nameof(CanAvanzaFase))]
    public async Task AvanzaFaseAsync(StatoFase nuovoStato)
    {
        if (OrdineSelezionato == null || FaseSelezionata == null) return;

        await RunAsync(async () =>
        {
            var dto = new AvanzaFaseDto(OrdineSelezionato.Id, FaseSelezionata.Id, nuovoStato, NoteFase);
            var aggiornata = await _api.AvanzaFaseAsync(dto);

            if (aggiornata != null)
            {
                SetStatus($"Fase '{aggiornata.Titolo}' aggiornata a {nuovoStato}.");
                // Ricarica dettaglio ordine
                OrdineSelezionato = await _api.GetOrdineAsync(OrdineSelezionato.Id);
                NoteFase = string.Empty;
            }
        }, "Aggiornamento fase...");
    }

    // ── CHIUDI ORDINE ─────────────────────────────────────────────────────────
    [RelayCommand(CanExecute = nameof(CanModify))]
    public async Task ChiudiOrdineAsync()
    {
        if (OrdineSelezionato == null) return;
        await RunAsync(async () =>
        {
            // POST to API — TODO: mostra dialog conferma
            SetStatus($"Ordine {OrdineSelezionato.Numero} chiuso.");
            await CaricaAsync();
        });
    }
}
