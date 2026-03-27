using MediatR;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Domain.Enums;

namespace OfficinaBeverage.Application.Features.OrdiniLavoro;

public record GetOrdiniQuery(
    StatoOrdine? Stato = null,
    int? TecnicoId = null,
    int? ImpiantoId = null,
    int PageNumber = 1,
    int PageSize = 20
) : IRequest<PagedResult<OrdineDto>>;

public record GetOrdineByIdQuery(int Id) : IRequest<OrdineDto?>;

public record GetOrdiniByTecnicoQuery(int TecnicoId) : IRequest<IEnumerable<OrdineDto>>;

public record CreaOrdineCommand(CreaOrdineDto Dto) : IRequest<OrdineDto>;

public record AvanzaFaseCommand(AvanzaFaseDto Dto) : IRequest<FaseDto>;

public record AssegnaTecnicoCommand(int OrdineId, int NuovoTecnicoId) : IRequest<OrdineDto>;

public record ChiudiOrdineCommand(int OrdineId, string? Note) : IRequest<OrdineDto>;

public record AnnullaOrdineCommand(int OrdineId, string Motivazione) : IRequest<bool>;

public record PagedResult<T>(
    IEnumerable<T> Items,
    int TotalCount,
    int PageNumber,
    int PageSize
)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasNextPage => PageNumber < TotalPages;
    public bool HasPreviousPage => PageNumber > 1;
}
