using OfficinaBeverage.Domain.Enums;

namespace OfficinaBeverage.Application.DTOs;

// ─── IMPIANTO (unificato) ────────────────────────────────────────────────────
public record ImpiantoDto(
    int Id,
    string Matricola,
    TipologiaImpianto Tipologia,
    string? Marca,
    string? Modello,
    bool ImpiantoNuovo,
    int? ValutazioneStato,
    string? Note,
    StatoImpianto Stato,
    int? ClienteId,
    string? ClienteNome,
    // Specifiche bevande fredde
    TipologiaValvole? TipologiaValvole,
    string? TipologiaFrontale,
    int? NumeroAcque,
    int? NumeroBibite,
    // Specifiche bevande calde
    TipoPorta? TipoPorta,
    int? NumeroCaffeGrani,
    int? NumeroSolubili,
    // Assieme
    int? AssiemeImpiantoId,
    string? AssiemeImpiantoMatricola,
    // Audit
    int? CreatoDAId,
    DateTime CreatedAt
);

public record CreaImpiantoDto(
    string Matricola,
    TipologiaImpianto Tipologia,
    string? Marca,
    string? Modello,
    bool ImpiantoNuovo = false,
    int? ValutazioneStato = null,
    string? Note = null,
    int? ClienteId = null,
    // Specifiche fredde
    TipologiaValvole? TipologiaValvole = null,
    string? TipologiaFrontale = null,
    int? NumeroAcque = null,
    int? NumeroBibite = null,
    // Specifiche calde
    TipoPorta? TipoPorta = null,
    int? NumeroCaffeGrani = null,
    int? NumeroSolubili = null
);

public record AggiornaImpiantoDto(
    int Id,
    string? Marca,
    string? Modello,
    bool ImpiantoNuovo,
    int? ValutazioneStato,
    string? Note,
    int? ClienteId,
    int? AssiemeImpiantoId,
    TipologiaValvole? TipologiaValvole = null,
    string? TipologiaFrontale = null,
    int? NumeroAcque = null,
    int? NumeroBibite = null,
    TipoPorta? TipoPorta = null,
    int? NumeroCaffeGrani = null,
    int? NumeroSolubili = null
);

public record ModificaImpiantoDto(
    int ImpiantoId,
    string Campo,
    string? ValorePrecedente,
    string? NuovoValore,
    string NomeUtente,
    DateTime Timestamp
);

public record VerificaMatricolaDto(
    bool Esiste,
    int? ImpiantoId,
    string? Tipologia,
    string? Stato,
    string Messaggio
);

// ─── ORDINE LAVORO ───────────────────────────────────────────────────────────
public record OrdineDto(
    int Id,
    string Numero,
    TipoLavoro TipoLavoro,
    StatoOrdine Stato,
    string? Descrizione,
    int Priorita,
    DateTime DataApertura,
    DateTime? DataChiusuraPrevista,
    DateTime? DataChiusuraEffettiva,
    int ImpiantoId,
    string ImpiantoSeriale,
    string ImpiantoTipo,
    int TecnicoId,
    string TecnicoNome,
    List<FaseDto> Fasi,
    List<CollaudoDto> Collaudi
);

public record CreaOrdineDto(
    int ImpiantoId,
    TipoLavoro TipoLavoro,
    int TecnicoId,
    string? Descrizione,
    int Priorita,
    DateTime? DataChiusuraPrevista
);

public record AvanzaFaseDto(
    int OrdineId,
    int FaseId,
    StatoFase NuovoStato,
    string? Note
);

// ─── FASE ────────────────────────────────────────────────────────────────────
public record FaseDto(
    int Id,
    int OrdineSequenza,
    string Titolo,
    string? Descrizione,
    StatoFase Stato,
    string? Note,
    DateTime? DataInizio,
    DateTime? DataFine,
    string? TecnicoNome
);

// ─── COLLAUDO ────────────────────────────────────────────────────────────────
public record CollaudoDto(
    int Id,
    EsitoCollaudo Esito,
    string? NoteCollaudo,
    DateTime DataCollaudo,
    string TecnicoNome
);

public record CreaCollaudoDto(
    int OrdineId,
    EsitoCollaudo Esito,
    string? NoteCollaudo,
    string? ParametriTestati
);

// ─── MAGAZZINO / ARTICOLO ────────────────────────────────────────────────────
public record ArticoloDto(
    int Id,
    string Codice,
    string? CodiceAdHoc,
    string Descrizione,
    string? Categoria,
    string? UnitaMisura,
    int SogliaMinima,
    bool Attivo
);

public record GiacenzaDto(
    int ArticoloId,
    string ArticoloCodice,
    string ArticoloDescrizione,
    int MagazzinoId,
    string MagazzinoNome,
    int Quantita,
    bool SottoSoglia
);

public record MovimentoDto(
    int Id,
    TipoMovimento Tipo,
    int Quantita,
    string ArticoloCodice,
    string ArticoloDescrizione,
    string? MagazzinoDa,
    string? MagazzinoA,
    string? NumeroOrdine,
    DateTime DataMovimento,
    string? Note
);

public record CreaMovimentoDto(
    TipoMovimento Tipo,
    int ArticoloId,
    int Quantita,
    int? MagazzinoDaId,
    int? MagazzinoAId,
    int? OrdineId,
    string? Note
);

// ─── UTENTE ──────────────────────────────────────────────────────────────────
public record UtenteDto(
    int Id,
    string Nome,
    string Cognome,
    string Email,
    RuoloUtente Ruolo,
    bool Attivo,
    string? Matricola,
    int? MagazzinoPersonaleId
);

// ─── AUTH ────────────────────────────────────────────────────────────────────
public record LoginDto(string Email, string Password);
public record TokenDto(string AccessToken, string TokenType, int ExpiresIn, UtenteDto Utente);

// ─── DASHBOARD ───────────────────────────────────────────────────────────────
public record DashboardDto(
    int OrdiniAperti,
    int OrdiniUrgenti,
    int OrdiniInCollaudo,
    int ImpiantiInOfficina,
    int ArticoliSottoSoglia,
    List<OrdineDto> UltimeAttivita
);
