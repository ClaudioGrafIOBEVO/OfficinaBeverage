using MediatR;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Application.Features.OrdiniLavoro;

namespace OfficinaBeverage.Application.Features.Magazzino;

public record GetGiacenzeQuery(
    int? MagazzinoId = null,
    string? CategoriaFiltro = null,
    bool SoloSottoSoglia = false
) : IRequest<IEnumerable<GiacenzaDto>>;

public record GetMovimentiQuery(
    int? MagazzinoId = null,
    int? ArticoloId = null,
    DateTime? Dal = null,
    DateTime? Al = null,
    int PageNumber = 1,
    int PageSize = 50
) : IRequest<PagedResult<MovimentoDto>>;

public record GetAlertScorteQuery(bool SoloNonGestiti = true)
    : IRequest<IEnumerable<GiacenzaDto>>;

public record RegistraMovimentoCommand(CreaMovimentoDto Dto, int UtenteId)
    : IRequest<MovimentoDto>;

public record RichiediRifornimentoCommand(
    int ArticoloId,
    int MagazzinoPersonaleId,
    int QuantitaRichiesta,
    int TecnicoId,
    string? Note
) : IRequest<bool>;

public record ApprovRifornimentoCommand(
    int RichiestaId,
    bool Approvata,
    string? Motivazione,
    int MagazziniereId
) : IRequest<bool>;

public record SincronizzaArticoliAdHocCommand() : IRequest<SyncResult>;

public record SyncResult(int ArticoliImportati, int ArticoliAggiornati, int Errori, string? Messaggio);

public interface IMagazzinoService
{
    Task<MovimentoDto> RegistraMovimentoAsync(CreaMovimentoDto dto, int utenteId, CancellationToken ct);
    Task<GiacenzaDto?> GetGiacenzaAsync(int articoloId, int magazzinoId, CancellationToken ct);
    Task<IEnumerable<GiacenzaDto>> GetGiacenzeSottoSogliaAsync(CancellationToken ct);
}

public interface INotificaService
{
    Task InviaAlertScorteAsync(GiacenzaDto giacenza, CancellationToken ct);
    Task InviaNotificaAvanzamentoOrdineAsync(OrdineDto ordine, CancellationToken ct);
}

public interface IAdHocZucchettiService
{
    Task<IEnumerable<ArticoloDto>> ImportaArticoliAsync(CancellationToken ct);
    Task<bool> EsportaOrdineFornitoreAsync(int articoloId, int quantita, CancellationToken ct);
    Task<bool> TestConnessioneAsync(CancellationToken ct);
}
