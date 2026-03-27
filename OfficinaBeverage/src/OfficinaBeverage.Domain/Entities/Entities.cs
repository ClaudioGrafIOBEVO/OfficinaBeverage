using OfficinaBeverage.Domain.Common;
using OfficinaBeverage.Domain.Enums;

namespace OfficinaBeverage.Domain.Entities;

// ─── CLIENTE ────────────────────────────────────────────────────────────────
public class Cliente : BaseEntity
{
    public string RagioneSociale { get; set; } = string.Empty;
    public string? PartitaIva { get; set; }
    public string? Indirizzo { get; set; }
    public string? Citta { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public string? CodiceAdHoc { get; set; }

    public ICollection<Impianto> Impianti { get; set; } = new List<Impianto>();
}

// ─── UTENTE ─────────────────────────────────────────────────────────────────
public class Utente : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public string Cognome { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public RuoloUtente Ruolo { get; set; }
    public bool Attivo { get; set; } = true;
    public string? Matricola { get; set; }

    public int? MagazzinoPersonaleId { get; set; }
    public Magazzino? MagazzinoPersonale { get; set; }

    public ICollection<OrdinelavOro> OrdiniAssegnati { get; set; } = new List<OrdinelavOro>();
    public ICollection<FaseLavorazione> FasiEseguite { get; set; } = new List<FaseLavorazione>();
}

// ─── IMPIANTO (unificato: bevande calde/fredde, banco, testa filtro) ────────────
public class Impianto : BaseEntity
{
    // ── Dati anagrafici (immutabili dopo creazione, solo superadmin può modificarli) ──
    public string Matricola { get; set; } = string.Empty;
    public TipologiaImpianto Tipologia { get; set; }

    // ── Dati base modificabili ────────────────────────────────────────────────────
    public string? Marca { get; set; }
    public string? Modello { get; set; }
    public bool ImpiantoNuovo { get; set; } = false;
    public int? ValutazioneStato { get; set; }       // 1-5
    public string? Note { get; set; }

    // ── Stato (3 stati: Disponibile, InLavorazione, NonDisponibile) ──────────────
    public StatoImpianto Stato { get; set; } = StatoImpianto.Disponibile;

    // ── Specifiche bevande fredde ─────────────────────────────────────────────────
    public TipologiaValvole? TipologiaValvole { get; set; }
    public string? TipologiaFrontale { get; set; }
    public int? NumeroAcque { get; set; }
    public int? NumeroBibite { get; set; }

    // ── Specifiche bevande calde ──────────────────────────────────────────────────
    public TipoPorta? TipoPorta { get; set; }
    public int? NumeroCaffeGrani { get; set; }
    public int? NumeroSolubili { get; set; }

    // ── Assieme: associazione con altri impianti ──────────────────────────────────
    public int? AssiemeImpiantoId { get; set; }
    public Impianto? AssiemeImpianto { get; set; }
    public ICollection<Impianto> ComponentiAssieme { get; set; } = new List<Impianto>();

    // ── Audit immutabile ──────────────────────────────────────────────────────────
    public int? CreatoDAId { get; set; }             // ID utente che ha creato il record

    // ── Relazioni ─────────────────────────────────────────────────────────────────
    public int? ClienteId { get; set; }
    public Cliente? Cliente { get; set; }

    public ICollection<OrdinelavOro> OrdiniLavoro { get; set; } = new List<OrdinelavOro>();
    public ICollection<Allegato> Allegati { get; set; } = new List<Allegato>();
    public ICollection<ModificaImpianto> Modifiche { get; set; } = new List<ModificaImpianto>();
}

// ─── LOG MODIFICHE IMPIANTO ──────────────────────────────────────────────────
public class ModificaImpianto : BaseEntity
{
    public int ImpiantoId { get; set; }
    public Impianto Impianto { get; set; } = null!;
    public int UtenteId { get; set; }
    public string NomeUtente { get; set; } = string.Empty;
    public string Campo { get; set; } = string.Empty;
    public string? ValorePrecedente { get; set; }
    public string? NuovoValore { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}


// ─── ORDINE DI LAVORO ────────────────────────────────────────────────────────
public class OrdinelavOro : BaseEntity
{
    public string Numero { get; set; } = string.Empty;       // es. OL-2026-0001
    public TipoLavoro TipoLavoro { get; set; }
    public StatoOrdine Stato { get; set; } = StatoOrdine.Aperto;
    public string? Descrizione { get; set; }
    public string? Note { get; set; }
    public int Priorita { get; set; } = 0;                   // 0=normale, 1=urgente, 2=critico

    public DateTime DataApertura { get; set; } = DateTime.UtcNow;
    public DateTime? DataChiusuraPrevista { get; set; }
    public DateTime? DataChiusuraEffettiva { get; set; }

    public int ImpiantoId { get; set; }
    public Impianto Impianto { get; set; } = null!;

    public int TecnicoId { get; set; }
    public Utente Tecnico { get; set; } = null!;

    public int? ResponsabileId { get; set; }
    public Utente? Responsabile { get; set; }

    public ICollection<FaseLavorazione> Fasi { get; set; } = new List<FaseLavorazione>();
    public ICollection<Collaudo> Collaudi { get; set; } = new List<Collaudo>();
    public ICollection<MovimentoMagazzino> Movimenti { get; set; } = new List<MovimentoMagazzino>();
    public ICollection<Allegato> Allegati { get; set; } = new List<Allegato>();
}

// ─── FASE LAVORAZIONE ────────────────────────────────────────────────────────
public class FaseLavorazione : BaseEntity
{
    public int Ordine { get; set; }                           // sequenza
    public string Titolo { get; set; } = string.Empty;
    public string? Descrizione { get; set; }
    public StatoFase Stato { get; set; } = StatoFase.DaFare;
    public string? Note { get; set; }

    public DateTime? DataInizio { get; set; }
    public DateTime? DataFine { get; set; }

    public int OrdineId { get; set; }
    public OrdinelavOro OrdineLavoro { get; set; } = null!;

    public int? TecnicoId { get; set; }
    public Utente? Tecnico { get; set; }
}

// ─── COLLAUDO ────────────────────────────────────────────────────────────────
public class Collaudo : BaseEntity
{
    public EsitoCollaudo Esito { get; set; } = EsitoCollaudo.NonEseguito;
    public string? NoteCollaudo { get; set; }
    public string? ParametriTestati { get; set; }             // JSON con valori misurati
    public DateTime DataCollaudo { get; set; } = DateTime.UtcNow;

    public int OrdineId { get; set; }
    public OrdinelavOro OrdineLavoro { get; set; } = null!;

    public int TecnicoId { get; set; }
    public Utente Tecnico { get; set; } = null!;

    public ICollection<Allegato> Allegati { get; set; } = new List<Allegato>();
}

// ─── MAGAZZINO ───────────────────────────────────────────────────────────────
public class Magazzino : BaseEntity
{
    public string Nome { get; set; } = string.Empty;
    public TipoMagazzino Tipo { get; set; }
    public string? Ubicazione { get; set; }

    public ICollection<Giacenza> Giacenze { get; set; } = new List<Giacenza>();
}

// ─── ARTICOLO ────────────────────────────────────────────────────────────────
public class Articolo : BaseEntity
{
    public string Codice { get; set; } = string.Empty;
    public string? CodiceAdHoc { get; set; }                 // codice sincronizzato con Zucchetti
    public string Descrizione { get; set; } = string.Empty;
    public string? Categoria { get; set; }
    public string? UnitaMisura { get; set; }
    public int SogliaMinima { get; set; } = 0;
    public string? Note { get; set; }
    public bool Attivo { get; set; } = true;

    public ICollection<Giacenza> Giacenze { get; set; } = new List<Giacenza>();
    public ICollection<MovimentoMagazzino> Movimenti { get; set; } = new List<MovimentoMagazzino>();
}

// ─── GIACENZA ────────────────────────────────────────────────────────────────
public class Giacenza : BaseEntity
{
    public int Quantita { get; set; }
    public int? QuantitaRiservata { get; set; }              // riservata per ordini aperti

    public int MagazzinoId { get; set; }
    public Magazzino Magazzino { get; set; } = null!;

    public int ArticoloId { get; set; }
    public Articolo Articolo { get; set; } = null!;
}

// ─── MOVIMENTO MAGAZZINO ─────────────────────────────────────────────────────
public class MovimentoMagazzino : BaseEntity
{
    public TipoMovimento Tipo { get; set; }
    public int Quantita { get; set; }
    public string? Note { get; set; }
    public DateTime DataMovimento { get; set; } = DateTime.UtcNow;

    public int ArticoloId { get; set; }
    public Articolo Articolo { get; set; } = null!;

    public int? MagazzinoDaId { get; set; }
    public Magazzino? MagazzinoDa { get; set; }

    public int? MagazzinoAId { get; set; }
    public Magazzino? MagazzinoA { get; set; }

    public int? OrdineId { get; set; }
    public OrdinelavOro? OrdineLavoro { get; set; }

    public int UtenteId { get; set; }                        // chi ha eseguito il movimento
}

// ─── ALLEGATO ─────────────────────────────────────────────────────────────────
public class Allegato : BaseEntity
{
    public TipoAllegato Tipo { get; set; }
    public string NomeFile { get; set; } = string.Empty;
    public string Percorso { get; set; } = string.Empty;
    public long DimensioneBytes { get; set; }
    public string? Descrizione { get; set; }

    public int? ImpiantoId { get; set; }
    public Impianto? Impianto { get; set; }

    public int? OrdineId { get; set; }
    public OrdinelavOro? OrdineLavoro { get; set; }

    public int? CollaudoId { get; set; }
    public Collaudo? Collaudo { get; set; }
}

// ─── ALERT SCORTE ─────────────────────────────────────────────────────────────
public class AlertScorte : BaseEntity
{
    public int ArticoloId { get; set; }
    public Articolo Articolo { get; set; } = null!;

    public int MagazzinoId { get; set; }
    public Magazzino Magazzino { get; set; } = null!;

    public int QuantitaAttuale { get; set; }
    public int SogliaMinima { get; set; }
    public bool Gestito { get; set; } = false;
    public DateTime? DataGestione { get; set; }
}

// ─── ACCESSORIO (Banco appoggio / Testa filtro) ───────────────────────────────
public class Accessorio : BaseEntity
{
    public string Matricola { get; set; } = string.Empty;
    public TipoAccessorio Tipo { get; set; }
    public string? Modello { get; set; }
    public bool ImpiantoNuovo { get; set; } = false;
    public int? ValutazioneStato { get; set; }       // 1-5
    public string? Note { get; set; }
    public StatoImpianto Stato { get; set; } = StatoImpianto.InAttesa;

    // Associazione opzionale a un impianto (creata dal tecnico in lavorazione)
    public int? ImpiantoAssiemeId { get; set; }
    public Impianto? ImpiantoAssieme { get; set; }

    // Associazione opzionale a un ordine di lavoro
    public int? OrdineId { get; set; }
    public OrdinelavOro? OrdineLavoro { get; set; }

    public DateTime DataIngresso { get; set; } = DateTime.UtcNow;
    public DateTime? DataUscita { get; set; }
}
