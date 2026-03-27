using MediatR;
using Microsoft.EntityFrameworkCore;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Application.Features.Magazzino;
using OfficinaBeverage.Application.Features.OrdiniLavoro;
using OfficinaBeverage.Infrastructure.Persistence;

namespace OfficinaBeverage.Infrastructure.Handlers;

public class GetGiacenzeInfraHandler : IRequestHandler<GetGiacenzeQuery, IEnumerable<GiacenzaDto>>
{
    private readonly AppDbContext _db;
    public GetGiacenzeInfraHandler(AppDbContext db) => _db = db;

    public async Task<IEnumerable<GiacenzaDto>> Handle(GetGiacenzeQuery request, CancellationToken ct)
    {
        var query = _db.Giacenze
            .Include(g => g.Articolo)
            .Include(g => g.Magazzino)
            .AsQueryable();

        if (request.MagazzinoId.HasValue)
            query = query.Where(g => g.MagazzinoId == request.MagazzinoId.Value);
        if (!string.IsNullOrEmpty(request.CategoriaFiltro))
            query = query.Where(g => g.Articolo.Categoria == request.CategoriaFiltro);

        var list = await query.ToListAsync(ct);

        var dtos = list.Select(g => new GiacenzaDto(
            g.ArticoloId,
            g.Articolo.Codice,
            g.Articolo.Descrizione,
            g.MagazzinoId,
            g.Magazzino.Nome,
            g.Quantita,
            g.Quantita < g.Articolo.SogliaMinima
        ));

        if (request.SoloSottoSoglia)
            dtos = dtos.Where(g => g.SottoSoglia);

        return dtos.ToList();
    }
}

public class GetMovimentiInfraHandler : IRequestHandler<GetMovimentiQuery, PagedResult<MovimentoDto>>
{
    private readonly AppDbContext _db;
    public GetMovimentiInfraHandler(AppDbContext db) => _db = db;

    public async Task<PagedResult<MovimentoDto>> Handle(GetMovimentiQuery request, CancellationToken ct)
    {
        var query = _db.MovimentiMagazzino
            .Include(m => m.Articolo)
            .Include(m => m.MagazzinoDa)
            .Include(m => m.MagazzinoA)
            .Include(m => m.OrdineLavoro)
            .AsQueryable();

        if (request.MagazzinoId.HasValue)
            query = query.Where(m => m.MagazzinoDaId == request.MagazzinoId || m.MagazzinoAId == request.MagazzinoId);
        if (request.ArticoloId.HasValue)
            query = query.Where(m => m.ArticoloId == request.ArticoloId);
        if (request.Dal.HasValue)
            query = query.Where(m => m.DataMovimento >= request.Dal);
        if (request.Al.HasValue)
            query = query.Where(m => m.DataMovimento <= request.Al);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(m => m.DataMovimento)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(ct);

        var dtos = items.Select(m => new MovimentoDto(
            m.Id, m.Tipo, m.Quantita,
            m.Articolo.Codice, m.Articolo.Descrizione,
            m.MagazzinoDa?.Nome, m.MagazzinoA?.Nome,
            m.OrdineLavoro?.Numero,
            m.DataMovimento, m.Note
        )).ToList();

        return new PagedResult<MovimentoDto>(dtos, total, request.PageNumber, request.PageSize);
    }
}

public class GetAlertScorteInfraHandler : IRequestHandler<GetAlertScorteQuery, IEnumerable<GiacenzaDto>>
{
    private readonly AppDbContext _db;
    public GetAlertScorteInfraHandler(AppDbContext db) => _db = db;

    public async Task<IEnumerable<GiacenzaDto>> Handle(GetAlertScorteQuery request, CancellationToken ct)
    {
        return await new GetGiacenzeInfraHandler(_db)
            .Handle(new GetGiacenzeQuery(SoloSottoSoglia: true), ct);
    }
}

public class RegistraMovimentoInfraHandler : IRequestHandler<RegistraMovimentoCommand, MovimentoDto>
{
    private readonly AppDbContext _db;
    public RegistraMovimentoInfraHandler(AppDbContext db) => _db = db;

    public async Task<MovimentoDto> Handle(RegistraMovimentoCommand request, CancellationToken ct)
    {
        var dto = request.Dto;

        var movimento = new Domain.Entities.MovimentoMagazzino
        {
            Tipo = dto.Tipo,
            ArticoloId = dto.ArticoloId,
            Quantita = dto.Quantita,
            MagazzinoDaId = dto.MagazzinoDaId,
            MagazzinoAId = dto.MagazzinoAId,
            OrdineId = dto.OrdineId,
            Note = dto.Note,
            UtenteId = request.UtenteId,
            DataMovimento = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _db.MovimentiMagazzino.Add(movimento);

        // Aggiorna giacenze
        if (dto.MagazzinoDaId.HasValue)
        {
            var gDa = await _db.Giacenze.FirstOrDefaultAsync(
                g => g.ArticoloId == dto.ArticoloId && g.MagazzinoId == dto.MagazzinoDaId, ct);
            if (gDa != null) gDa.Quantita = Math.Max(0, gDa.Quantita - dto.Quantita);
        }
        if (dto.MagazzinoAId.HasValue)
        {
            var gA = await _db.Giacenze.FirstOrDefaultAsync(
                g => g.ArticoloId == dto.ArticoloId && g.MagazzinoId == dto.MagazzinoAId, ct);
            if (gA != null)
                gA.Quantita += dto.Quantita;
            else
                _db.Giacenze.Add(new Domain.Entities.Giacenza
                {
                    ArticoloId = dto.ArticoloId,
                    MagazzinoId = dto.MagazzinoAId.Value,
                    Quantita = dto.Quantita,
                    CreatedAt = DateTime.UtcNow
                });
        }

        await _db.SaveChangesAsync(ct);

        var art = await _db.Articoli.FindAsync(dto.ArticoloId, ct);
        return new MovimentoDto(movimento.Id, movimento.Tipo, movimento.Quantita,
            art?.Codice ?? "", art?.Descrizione ?? "", null, null, null,
            movimento.DataMovimento, movimento.Note);
    }
}

public class SincronizzaAdHocInfraHandler : IRequestHandler<SincronizzaArticoliAdHocCommand, SyncResult>
{
    public Task<SyncResult> Handle(SincronizzaArticoliAdHocCommand request, CancellationToken ct)
        => Task.FromResult(new SyncResult(0, 0, 0, "Integrazione Ad Hoc Zucchetti non ancora configurata"));
}
