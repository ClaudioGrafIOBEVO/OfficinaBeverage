using Microsoft.EntityFrameworkCore;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Domain.Enums;
using OfficinaBeverage.Infrastructure.Persistence;

namespace OfficinaBeverage.Infrastructure.Handlers;

public class AccessoriService
{
    private readonly AppDbContext _db;
    public AccessoriService(AppDbContext db) => _db = db;

    public async Task<IEnumerable<AccessorioDto>> GetAccessoriAsync(
        TipoAccessorio? tipo = null,
        StatoImpianto? stato = null,
        int? ordineId = null,
        CancellationToken ct = default)
    {
        var query = _db.Accessori
            .Include(a => a.ImpiantoAssieme)
            .AsQueryable();

        if (tipo.HasValue)   query = query.Where(a => a.Tipo == tipo.Value);
        if (stato.HasValue)  query = query.Where(a => a.Stato == stato.Value);
        if (ordineId.HasValue) query = query.Where(a => a.OrdineId == ordineId.Value);

        var list = await query.OrderByDescending(a => a.DataIngresso).ToListAsync(ct);
        return list.Select(MapToDto);
    }

    public async Task<AccessorioDto?> GetByMatricola(string matricola, CancellationToken ct = default)
    {
        var a = await _db.Accessori
            .Include(x => x.ImpiantoAssieme)
            .FirstOrDefaultAsync(x => x.Matricola == matricola, ct);
        return a == null ? null : MapToDto(a);
    }

    public async Task<AccessorioDto> CreaAsync(CreaAccessorioDto dto, CancellationToken ct = default)
    {
        var acc = new Domain.Entities.Accessorio
        {
            Matricola = dto.Matricola,
            Tipo = dto.Tipo,
            Modello = dto.Modello,
            ImpiantoNuovo = dto.ImpiantoNuovo,
            ValutazioneStato = dto.ValutazioneStato,
            Note = dto.Note,
            Stato = StatoImpianto.Disponibile,
            DataIngresso = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };
        _db.Accessori.Add(acc);
        await _db.SaveChangesAsync(ct);
        return MapToDto(acc);
    }

    public async Task<AccessorioDto?> AssociaAsync(AssociaAccessorioDto dto, CancellationToken ct = default)
    {
        var acc = await _db.Accessori
            .Include(a => a.ImpiantoAssieme)
            .FirstOrDefaultAsync(a => a.Id == dto.AccessorioId, ct);
        if (acc == null) return null;

        acc.ImpiantoAssiemeId = dto.ImpiantoAssiemeId;
        acc.OrdineId = dto.OrdineId;

        // Se associato a un ordine, passa InLavorazione
        if (dto.OrdineId.HasValue)
            acc.Stato = StatoImpianto.InLavorazione;
        else if (!dto.ImpiantoAssiemeId.HasValue)
            acc.Stato = StatoImpianto.Disponibile;

        acc.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return MapToDto(acc);
    }

    public async Task<AccessorioDto?> AggiornaAsync(
        int id, int? valutazione, string? note, bool? nuovo, string? modello,
        CancellationToken ct = default)
    {
        var acc = await _db.Accessori.FindAsync(new object[] { id }, ct);
        if (acc == null) return null;

        if (valutazione.HasValue) acc.ValutazioneStato = valutazione;
        if (note != null) acc.Note = note;
        if (nuovo.HasValue) acc.ImpiantoNuovo = nuovo.Value;
        if (modello != null) acc.Modello = modello;
        acc.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return MapToDto(acc);
    }

    // Restituisce il riepilogo assieme per un ordine
    public async Task<AssiemeDto> GetAssiemeOrdineAsync(int ordineId, CancellationToken ct = default)
    {
        var ordine = await _db.OrdiniLavoro
            .Include(o => o.Impianto)
            .FirstOrDefaultAsync(o => o.Id == ordineId, ct);

        var accessori = await _db.Accessori
            .Include(a => a.ImpiantoAssieme)
            .Where(a => a.OrdineId == ordineId)
            .ToListAsync(ct);

        return new AssiemeDto(
            ordineId,
            ordine?.Numero ?? "",
            ordine?.Impianto?.Seriale,
            ordine?.Impianto?.Tipo,
            accessori.Select(MapToDto).ToList()
        );
    }

    private static AccessorioDto MapToDto(Domain.Entities.Accessorio a) => new(
        a.Id, a.Matricola, a.Tipo, a.Modello, a.ImpiantoNuovo,
        a.ValutazioneStato, a.Note, a.Stato,
        a.ImpiantoAssiemeId, a.ImpiantoAssieme?.Seriale,
        a.OrdineId, a.DataIngresso, a.DataUscita
    );
}

public record AssiemeDto(
    int OrdineId,
    string NumeroOrdine,
    string? ImpiantoSeriale,
    string? ImpiantoTipo,
    List<AccessorioDto> Accessori
);
