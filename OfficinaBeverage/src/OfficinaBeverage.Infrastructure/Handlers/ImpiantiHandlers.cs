using Microsoft.EntityFrameworkCore;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Domain.Enums;
using OfficinaBeverage.Infrastructure.Persistence;

namespace OfficinaBeverage.Infrastructure.Handlers;

public class ImpiantiService
{
    private readonly AppDbContext _db;
    public ImpiantiService(AppDbContext db) => _db = db;

    // ── Query ─────────────────────────────────────────────────────────────────────

    public async Task<IEnumerable<ImpiantoDto>> GetImpiantiAsync(
        TipologiaImpianto? tipologia = null,
        StatoImpianto? stato = null,
        string? cerca = null,
        CancellationToken ct = default)
    {
        var query = _db.Impianti
            .Include(i => i.Cliente)
            .Include(i => i.AssiemeImpianto)
            .AsQueryable();

        if (tipologia.HasValue) query = query.Where(i => i.Tipologia == tipologia.Value);
        if (stato.HasValue)     query = query.Where(i => i.Stato == stato.Value);
        if (!string.IsNullOrEmpty(cerca))
            query = query.Where(i => i.Matricola.Contains(cerca) ||
                                     (i.Marca != null && i.Marca.Contains(cerca)) ||
                                     (i.Modello != null && i.Modello.Contains(cerca)));

        var list = await query.OrderByDescending(i => i.CreatedAt).ToListAsync(ct);
        return list.Select(MapToDto);
    }

    public async Task<ImpiantoDto?> GetByMatricola(string matricola, CancellationToken ct = default)
    {
        var i = await _db.Impianti
            .Include(x => x.Cliente)
            .Include(x => x.AssiemeImpianto)
            .FirstOrDefaultAsync(x => x.Matricola == matricola, ct);
        return i == null ? null : MapToDto(i);
    }

    public async Task<ImpiantoDto?> GetById(int id, CancellationToken ct = default)
    {
        var i = await _db.Impianti
            .Include(x => x.Cliente)
            .Include(x => x.AssiemeImpianto)
            .Include(x => x.ComponentiAssieme)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        return i == null ? null : MapToDto(i);
    }

    public async Task<IEnumerable<OrdineDto>> GetStoricoLavorazioniAsync(int impiantoId, CancellationToken ct = default)
    {
        var ordini = await _db.OrdiniLavoro
            .Include(o => o.Tecnico)
            .Include(o => o.Fasi)
            .Include(o => o.Collaudi)
            .Include(o => o.Impianto)
            .Where(o => o.ImpiantoId == impiantoId)
            .OrderByDescending(o => o.DataApertura)
            .ToListAsync(ct);

        return ordini.Select(o => new OrdineDto(
            o.Id, o.Numero, o.TipoLavoro, o.Stato, o.Descrizione, o.Priorita,
            o.DataApertura, o.DataChiusuraPrevista, o.DataChiusuraEffettiva,
            o.ImpiantoId, o.Impianto?.Matricola ?? "", o.Impianto?.Tipologia.ToString() ?? "",
            o.TecnicoId, $"{o.Tecnico?.Nome} {o.Tecnico?.Cognome}",
            o.Fasi.OrderBy(f => f.Ordine).Select(f => new FaseDto(
                f.Id, f.Ordine, f.Titolo, f.Descrizione, f.Stato,
                f.Note, f.DataInizio, f.DataFine, null)).ToList(),
            o.Collaudi.Select(c => new CollaudoDto(
                c.Id, c.Esito, c.NoteCollaudo, c.DataCollaudo, "")).ToList()
        ));
    }

    public async Task<IEnumerable<ModificaImpiantoDto>> GetStoricoModificheAsync(int impiantoId, CancellationToken ct = default)
    {
        var modifiche = await _db.ModificheImpianto
            .Where(m => m.ImpiantoId == impiantoId)
            .OrderByDescending(m => m.Timestamp)
            .ToListAsync(ct);

        return modifiche.Select(m => new ModificaImpiantoDto(
            m.ImpiantoId, m.Campo, m.ValorePrecedente, m.NuovoValore,
            m.NomeUtente, m.Timestamp));
    }

    // ── Verifica matricola in tempo reale ─────────────────────────────────────────

    public async Task<VerificaMatricolaDto> VerificaMatricolaAsync(string matricola, CancellationToken ct = default)
    {
        var imp = await _db.Impianti
            .FirstOrDefaultAsync(i => i.Matricola == matricola, ct);

        if (imp == null)
            return new VerificaMatricolaDto(false, null, null, null, "Matricola disponibile");

        return new VerificaMatricolaDto(
            true, imp.Id,
            imp.Tipologia.ToString(),
            imp.Stato.ToString(),
            $"Matricola già registrata — {imp.Tipologia} · stato: {imp.Stato}"
        );
    }

    // ── Creazione (solo magazziniere, responsabile, superadmin) ──────────────────

    public async Task<(ImpiantoDto? dto, string? errore)> CreaAsync(
        CreaImpiantoDto dto, int utenteId, string nomeUtente, CancellationToken ct = default)
    {
        // Blocco duplicati
        var esiste = await _db.Impianti.AnyAsync(i => i.Matricola == dto.Matricola, ct);
        if (esiste)
            return (null, $"Matricola '{dto.Matricola}' già esistente nel sistema");

        var imp = new Domain.Entities.Impianto
        {
            Matricola = dto.Matricola.Trim().ToUpper(),
            Tipologia = dto.Tipologia,
            Marca = dto.Marca,
            Modello = dto.Modello,
            ImpiantoNuovo = dto.ImpiantoNuovo,
            ValutazioneStato = dto.ValutazioneStato,
            Note = dto.Note,
            ClienteId = dto.ClienteId,
            Stato = StatoImpianto.Disponibile,
            CreatoDAId = utenteId,
            // Specifiche fredde
            TipologiaValvole = dto.TipologiaValvole,
            TipologiaFrontale = dto.TipologiaFrontale,
            NumeroAcque = dto.NumeroAcque,
            NumeroBibite = dto.NumeroBibite,
            // Specifiche calde
            TipoPorta = dto.TipoPorta,
            NumeroCaffeGrani = dto.NumeroCaffeGrani,
            NumeroSolubili = dto.NumeroSolubili,
            CreatedAt = DateTime.UtcNow
        };
        _db.Impianti.Add(imp);

        // Log creazione
        _db.ModificheImpianto.Add(new Domain.Entities.ModificaImpianto
        {
            Impianto = imp,
            UtenteId = utenteId,
            NomeUtente = nomeUtente,
            Campo = "CREAZIONE",
            ValorePrecedente = null,
            NuovoValore = $"Matricola: {imp.Matricola}, Tipologia: {imp.Tipologia}",
            Timestamp = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(ct);
        return (MapToDto(imp), null);
    }

    // ── Aggiornamento campi (NON matricola) ───────────────────────────────────────

    public async Task<(ImpiantoDto? dto, string? errore)> AggiornaAsync(
        AggiornaImpiantoDto dto, int utenteId, string nomeUtente,
        bool isSuperAdmin, CancellationToken ct = default)
    {
        var imp = await _db.Impianti
            .Include(i => i.Cliente)
            .Include(i => i.AssiemeImpianto)
            .FirstOrDefaultAsync(i => i.Id == dto.Id, ct);

        if (imp == null) return (null, "Impianto non trovato");

        var modifiche = new List<Domain.Entities.ModificaImpianto>();

        void LogSeCambiato(string campo, string? vecchio, string? nuovo)
        {
            if (vecchio == nuovo) return;
            modifiche.Add(new Domain.Entities.ModificaImpianto
            {
                ImpiantoId = imp.Id, UtenteId = utenteId, NomeUtente = nomeUtente,
                Campo = campo, ValorePrecedente = vecchio, NuovoValore = nuovo,
                Timestamp = DateTime.UtcNow, CreatedAt = DateTime.UtcNow
            });
        }

        LogSeCambiato("Marca", imp.Marca, dto.Marca);
        LogSeCambiato("Modello", imp.Modello, dto.Modello);
        LogSeCambiato("ValutazioneStato", imp.ValutazioneStato?.ToString(), dto.ValutazioneStato?.ToString());
        LogSeCambiato("Note", imp.Note, dto.Note);
        LogSeCambiato("ImpiantoNuovo", imp.ImpiantoNuovo.ToString(), dto.ImpiantoNuovo.ToString());

        imp.Marca = dto.Marca;
        imp.Modello = dto.Modello;
        imp.ImpiantoNuovo = dto.ImpiantoNuovo;
        imp.ValutazioneStato = dto.ValutazioneStato;
        imp.Note = dto.Note;
        imp.ClienteId = dto.ClienteId;
        imp.AssiemeImpiantoId = dto.AssiemeImpiantoId;
        imp.TipologiaValvole = dto.TipologiaValvole;
        imp.TipologiaFrontale = dto.TipologiaFrontale;
        imp.NumeroAcque = dto.NumeroAcque;
        imp.NumeroBibite = dto.NumeroBibite;
        imp.TipoPorta = dto.TipoPorta;
        imp.NumeroCaffeGrani = dto.NumeroCaffeGrani;
        imp.NumeroSolubili = dto.NumeroSolubili;
        imp.UpdatedAt = DateTime.UtcNow;

        if (modifiche.Any())
            _db.ModificheImpianto.AddRange(modifiche);

        await _db.SaveChangesAsync(ct);
        return (MapToDto(imp), null);
    }

    // ── Cambio stato automatico (chiamato dagli handler ordini) ──────────────────

    public async Task CambiaStatoAsync(int impiantoId, StatoImpianto nuovoStato, CancellationToken ct = default)
    {
        var imp = await _db.Impianti.FindAsync(new object[] { impiantoId }, ct);
        if (imp == null) return;
        imp.Stato = nuovoStato;
        imp.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
    }

    // ── Mapper ────────────────────────────────────────────────────────────────────

    public static ImpiantoDto MapToDto(Domain.Entities.Impianto i) => new(
        i.Id, i.Matricola, i.Tipologia, i.Marca, i.Modello,
        i.ImpiantoNuovo, i.ValutazioneStato, i.Note, i.Stato,
        i.ClienteId, i.Cliente?.RagioneSociale,
        i.TipologiaValvole, i.TipologiaFrontale, i.NumeroAcque, i.NumeroBibite,
        i.TipoPorta, i.NumeroCaffeGrani, i.NumeroSolubili,
        i.AssiemeImpiantoId, i.AssiemeImpianto?.Matricola,
        i.CreatoDAId, i.CreatedAt
    );
}
