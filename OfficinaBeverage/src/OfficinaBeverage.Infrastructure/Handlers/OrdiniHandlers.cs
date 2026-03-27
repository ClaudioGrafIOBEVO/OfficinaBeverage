using MediatR;
using Microsoft.EntityFrameworkCore;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Application.Features.OrdiniLavoro;
using OfficinaBeverage.Domain.Enums;
using OfficinaBeverage.Infrastructure.Persistence;

namespace OfficinaBeverage.Infrastructure.Handlers;

public class GetOrdiniInfraHandler : IRequestHandler<GetOrdiniQuery, PagedResult<OrdineDto>>
{
    private readonly AppDbContext _db;
    public GetOrdiniInfraHandler(AppDbContext db) => _db = db;

    public async Task<PagedResult<OrdineDto>> Handle(GetOrdiniQuery request, CancellationToken ct)
    {
        var query = _db.OrdiniLavoro
            .Include(o => o.Impianto)
            .Include(o => o.Tecnico)
            .Include(o => o.Fasi)
            .Include(o => o.Collaudi)
            .AsQueryable();

        if (request.Stato.HasValue)
            query = query.Where(o => o.Stato == request.Stato.Value);
        if (request.TecnicoId.HasValue)
            query = query.Where(o => o.TecnicoId == request.TecnicoId.Value);
        if (request.ImpiantoId.HasValue)
            query = query.Where(o => o.ImpiantoId == request.ImpiantoId.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(o => o.DataApertura)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(ct);

        var dtos = items.Select(o => new OrdineDto(
            o.Id, o.Numero, o.TipoLavoro, o.Stato, o.Descrizione, o.Priorita,
            o.DataApertura, o.DataChiusuraPrevista, o.DataChiusuraEffettiva,
            o.ImpiantoId, o.Impianto?.Matricola ?? "", o.Impianto?.Tipologia.ToString() ?? "",
            o.TecnicoId, $"{o.Tecnico?.Nome} {o.Tecnico?.Cognome}",
            o.Fasi.OrderBy(f => f.Ordine).Select(f => new FaseDto(
                f.Id, f.Ordine, f.Titolo, f.Descrizione, f.Stato,
                f.Note, f.DataInizio, f.DataFine, null)).ToList(),
            o.Collaudi.Select(c => new CollaudoDto(
                c.Id, c.Esito, c.NoteCollaudo, c.DataCollaudo, "")).ToList()
        )).ToList();

        return new PagedResult<OrdineDto>(dtos, total, request.PageNumber, request.PageSize);
    }
}

public class GetOrdineByIdInfraHandler : IRequestHandler<GetOrdineByIdQuery, OrdineDto?>
{
    private readonly AppDbContext _db;
    public GetOrdineByIdInfraHandler(AppDbContext db) => _db = db;

    public async Task<OrdineDto?> Handle(GetOrdineByIdQuery request, CancellationToken ct)
    {
        var o = await _db.OrdiniLavoro
            .Include(o => o.Impianto)
            .Include(o => o.Tecnico)
            .Include(o => o.Fasi).ThenInclude(f => f.Tecnico)
            .Include(o => o.Collaudi).ThenInclude(c => c.Tecnico)
            .FirstOrDefaultAsync(o => o.Id == request.Id, ct);

        if (o == null) return null;

        return new OrdineDto(
            o.Id, o.Numero, o.TipoLavoro, o.Stato, o.Descrizione, o.Priorita,
            o.DataApertura, o.DataChiusuraPrevista, o.DataChiusuraEffettiva,
            o.ImpiantoId, o.Impianto?.Matricola ?? "", o.Impianto?.Tipologia.ToString() ?? "",
            o.TecnicoId, $"{o.Tecnico?.Nome} {o.Tecnico?.Cognome}",
            o.Fasi.OrderBy(f => f.Ordine).Select(f => new FaseDto(
                f.Id, f.Ordine, f.Titolo, f.Descrizione, f.Stato, f.Note,
                f.DataInizio, f.DataFine,
                f.Tecnico != null ? $"{f.Tecnico.Nome} {f.Tecnico.Cognome}" : null)).ToList(),
            o.Collaudi.Select(c => new CollaudoDto(
                c.Id, c.Esito, c.NoteCollaudo, c.DataCollaudo,
                c.Tecnico != null ? $"{c.Tecnico.Nome} {c.Tecnico.Cognome}" : "")).ToList()
        );
    }
}

public class GetOrdiniByTecnicoInfraHandler : IRequestHandler<GetOrdiniByTecnicoQuery, IEnumerable<OrdineDto>>
{
    private readonly AppDbContext _db;
    public GetOrdiniByTecnicoInfraHandler(AppDbContext db) => _db = db;

    public async Task<IEnumerable<OrdineDto>> Handle(GetOrdiniByTecnicoQuery request, CancellationToken ct)
    {
        var result = await new GetOrdiniInfraHandler(_db)
            .Handle(new GetOrdiniQuery(TecnicoId: request.TecnicoId), ct);
        return result.Items;
    }
}

public class CreaOrdineInfraHandler : IRequestHandler<CreaOrdineCommand, OrdineDto>
{
    private readonly AppDbContext _db;
    public CreaOrdineInfraHandler(AppDbContext db) => _db = db;

    public async Task<OrdineDto> Handle(CreaOrdineCommand request, CancellationToken ct)
    {
        var dto = request.Dto;
        var count = await _db.OrdiniLavoro.CountAsync(ct);
        var numero = $"OL-{DateTime.UtcNow.Year}-{(count + 1):D4}";

        var ordine = new Domain.Entities.OrdinelavOro
        {
            Numero = numero,
            TipoLavoro = dto.TipoLavoro,
            ImpiantoId = dto.ImpiantoId,
            TecnicoId = dto.TecnicoId,
            Descrizione = dto.Descrizione,
            Priorita = dto.Priorita,
            DataChiusuraPrevista = dto.DataChiusuraPrevista,
            Stato = Domain.Enums.StatoOrdine.Aperto,
            CreatedAt = DateTime.UtcNow
        };

        _db.OrdiniLavoro.Add(ordine);

        // Aggiorna stato impianto
        var impianto = await _db.Impianti.FindAsync(dto.ImpiantoId, ct);
        if (impianto != null)
            impianto.Stato = Domain.Enums.Domain.Enums.StatoImpianto.InLavorazione;

        await _db.SaveChangesAsync(ct);

        return await new GetOrdineByIdInfraHandler(_db)
            .Handle(new GetOrdineByIdQuery(ordine.Id), ct) ?? throw new Exception("Errore creazione ordine");
    }
}

public class AvanzaFaseInfraHandler : IRequestHandler<AvanzaFaseCommand, FaseDto>
{
    private readonly AppDbContext _db;
    public AvanzaFaseInfraHandler(AppDbContext db) => _db = db;

    public async Task<FaseDto> Handle(AvanzaFaseCommand request, CancellationToken ct)
    {
        var fase = await _db.FasiLavorazione
            .Include(f => f.Tecnico)
            .FirstOrDefaultAsync(f => f.Id == request.Dto.FaseId, ct)
            ?? throw new KeyNotFoundException($"Fase {request.Dto.FaseId} non trovata");

        fase.Stato = request.Dto.NuovoStato;
        fase.Note = request.Dto.Note;
        if (request.Dto.NuovoStato == StatoFase.InCorso && fase.DataInizio == null)
            fase.DataInizio = DateTime.UtcNow;
        if (request.Dto.NuovoStato == StatoFase.Completata)
            fase.DataFine = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);

        return new FaseDto(fase.Id, fase.Ordine, fase.Titolo, fase.Descrizione,
            fase.Stato, fase.Note, fase.DataInizio, fase.DataFine,
            fase.Tecnico != null ? $"{fase.Tecnico.Nome} {fase.Tecnico.Cognome}" : null);
    }
}

public class ChiudiOrdineInfraHandler : IRequestHandler<ChiudiOrdineCommand, OrdineDto>
{
    private readonly AppDbContext _db;
    public ChiudiOrdineInfraHandler(AppDbContext db) => _db = db;

    public async Task<OrdineDto> Handle(ChiudiOrdineCommand request, CancellationToken ct)
    {
        var ordine = await _db.OrdiniLavoro.FindAsync(request.OrdineId, ct)
            ?? throw new KeyNotFoundException($"Ordine {request.OrdineId} non trovato");

        ordine.Stato = StatoOrdine.Completato;
        ordine.DataChiusuraEffettiva = DateTime.UtcNow;
        if (request.Note != null) ordine.Note = request.Note;

        var impianto = await _db.Impianti.FindAsync(ordine.ImpiantoId, ct);
        if (impianto != null) impianto.Stato = Domain.Enums.StatoImpianto.NonDisponibile;

        await _db.SaveChangesAsync(ct);
        return await new GetOrdineByIdInfraHandler(_db)
            .Handle(new GetOrdineByIdQuery(ordine.Id), ct) ?? throw new Exception();
    }
}

public class AnnullaOrdineInfraHandler : IRequestHandler<AnnullaOrdineCommand, bool>
{
    private readonly AppDbContext _db;
    public AnnullaOrdineInfraHandler(AppDbContext db) => _db = db;

    public async Task<bool> Handle(AnnullaOrdineCommand request, CancellationToken ct)
    {
        var ordine = await _db.OrdiniLavoro.FindAsync(request.OrdineId, ct);
        if (ordine == null) return false;
        ordine.Stato = StatoOrdine.Annullato;
        ordine.Note = request.Motivazione;
        await _db.SaveChangesAsync(ct);
        return true;
    }
}

public class AssegnaTecnicoInfraHandler : IRequestHandler<AssegnaTecnicoCommand, OrdineDto>
{
    private readonly AppDbContext _db;
    public AssegnaTecnicoInfraHandler(AppDbContext db) => _db = db;

    public async Task<OrdineDto> Handle(AssegnaTecnicoCommand request, CancellationToken ct)
    {
        var ordine = await _db.OrdiniLavoro.FindAsync(request.OrdineId, ct)
            ?? throw new KeyNotFoundException();
        ordine.TecnicoId = request.NuovoTecnicoId;
        await _db.SaveChangesAsync(ct);
        return await new GetOrdineByIdInfraHandler(_db)
            .Handle(new GetOrdineByIdQuery(ordine.Id), ct) ?? throw new Exception();
    }
}
