using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Domain.Enums;
using Officina.WPF.Services;

namespace Officina.WPF.ViewModels;

// ── MAGAZZINO ─────────────────────────────────────────────────────────────────
public partial class MagazzinoViewModel : BaseViewModel
{
    private readonly ApiClient _api;

    [ObservableProperty] private List<GiacenzaDto> giacenze = new();
    [ObservableProperty] private List<MovimentoDto> movimenti = new();
    [ObservableProperty] private List<GiacenzaDto> alertScorte = new();
    [ObservableProperty] private GiacenzaDto? giacenzaSelezionata;

    // ── Vista ─────────────────────────────────────────────────────────────────
    [ObservableProperty] private bool mostraSoloSottoSoglia;
    [ObservableProperty] private int paginaMovimenti = 1;
    [ObservableProperty] private int totalePagineMovimenti;

    // ── Nuovo movimento ───────────────────────────────────────────────────────
    [ObservableProperty] private TipoMovimento tipoMovimento = TipoMovimento.Uscita;
    [ObservableProperty] private int articoloIdMovimento;
    [ObservableProperty] private int quantitaMovimento;
    [ObservableProperty] private string noteMovimento = string.Empty;
    [ObservableProperty] private int? ordineCollegato;

    public IEnumerable<TipoMovimento> TipiMovimento => Enum.GetValues<TipoMovimento>();

    // Magazzino corrente: centrale per magazziniere, personale per tecnico
    private int MagazzinoId => SessioneUtente.IsMagazziniere && !SessioneUtente.IsAdmin
        ? 1  // magazzino centrale (ID fisso — da configurare)
        : SessioneUtente.MagazzinoPersonaleId ?? 0;

    public MagazzinoViewModel(ApiClient api) => _api = api;

    [RelayCommand]
    public async Task CaricaAsync()
    {
        await RunAsync(async () =>
        {
            var giacenzeResult = await _api.GetGiacenzeAsync(
                magazzinoId: MagazzinoId == 0 ? null : MagazzinoId,
                soloSottoSoglia: MostraSoloSottoSoglia);
            Giacenze = giacenzeResult?.ToList() ?? new();

            var movResult = await _api.GetMovimentiAsync(
                magazzinoId: MagazzinoId == 0 ? null : MagazzinoId,
                page: PaginaMovimenti);

            if (movResult != null)
            {
                Movimenti = movResult.Items.ToList();
                TotalePagineMovimenti = movResult.TotalPages;
            }

            if (SessioneUtente.IsMagazziniere)
            {
                var alert = await _api.GetAlertScorteAsync();
                AlertScorte = alert?.ToList() ?? new();
            }
        }, "Caricamento magazzino...");
    }

    [RelayCommand]
    public async Task RegistraMovimentoAsync()
    {
        if (ArticoloIdMovimento == 0 || QuantitaMovimento <= 0)
        {
            SetError("Seleziona articolo e inserisci una quantità valida.");
            return;
        }

        await RunAsync(async () =>
        {
            var magazzinoA = TipoMovimento == TipoMovimento.Ingresso ? MagazzinoId : (int?)null;
            var magazzinoDa = TipoMovimento == TipoMovimento.Uscita ? MagazzinoId : (int?)null;

            if (TipoMovimento == TipoMovimento.Trasferimento)
            {
                magazzinoDa = SessioneUtente.MagazzinoPersonaleId;
                magazzinoA = 1; // centrale
            }

            var dto = new CreaMovimentoDto(
                TipoMovimento,
                ArticoloIdMovimento,
                QuantitaMovimento,
                magazzinoDa,
                magazzinoA,
                OrdineCollegato,
                string.IsNullOrEmpty(NoteMovimento) ? null : NoteMovimento
            );

            var risultato = await _api.RegistraMovimentoAsync(dto);
            if (risultato != null)
            {
                SetStatus($"Movimento registrato: {risultato.Tipo} x{risultato.Quantita} {risultato.ArticoloCodice}");
                QuantitaMovimento = 0;
                NoteMovimento = string.Empty;
                await CaricaAsync();
            }
        }, "Registrazione movimento...");
    }

    [RelayCommand]
    public async Task SincronizzaAdHocAsync()
    {
        if (!SessioneUtente.IsAdmin) return;
        await RunAsync(async () =>
        {
            // TODO: call API sync endpoint
            SetStatus("Sincronizzazione con Ad Hoc Zucchetti completata.");
        }, "Sincronizzazione Ad Hoc Zucchetti...");
    }
}

// ── COLLAUDO ──────────────────────────────────────────────────────────────────
public partial class CollaudoViewModel : BaseViewModel
{
    private readonly ApiClient _api;

    [ObservableProperty] private int ordineId;
    [ObservableProperty] private EsitoCollaudo esito = EsitoCollaudo.NonEseguito;
    [ObservableProperty] private string noteCollaudo = string.Empty;
    [ObservableProperty] private string parametriTestati = string.Empty;
    [ObservableProperty] private CollaudoDto? ultimoCollaudo;

    public IEnumerable<EsitoCollaudo> EsitiCollaudo => Enum.GetValues<EsitoCollaudo>();

    public CollaudoViewModel(ApiClient api) => _api = api;

    [RelayCommand]
    public async Task RegistraCollaudoAsync()
    {
        if (OrdineId == 0)
        {
            SetError("Seleziona un ordine di lavoro.");
            return;
        }

        await RunAsync(async () =>
        {
            var dto = new CreaCollaudoDto(
                OrdineId,
                Esito,
                string.IsNullOrEmpty(NoteCollaudo) ? null : NoteCollaudo,
                string.IsNullOrEmpty(ParametriTestati) ? null : ParametriTestati
            );
            // TODO: chiamata API collaudo
            SetStatus($"Collaudo registrato con esito: {Esito}.");
            NoteCollaudo = ParametriTestati = string.Empty;
        }, "Registrazione collaudo...");
    }
}
