namespace OfficinaBeverage.Domain.Enums;

public enum RuoloUtente
{
    Admin = 0,
    ResponsabileOfficina = 1,
    Tecnico = 2,
    Magazziniere = 3,
    OperatoreCentroAssistenza = 4
}

public enum StatoImpianto
{
    Disponibile = 0,
    InLavorazione = 1,
    NonDisponibile = 2
}

public enum TipologiaImpianto
{
    ImpiantoBevandeCalde = 0,
    ImpiantoBevandeFredde = 1,
    BancoDiAppoggio = 2,
    TestaFiltro = 3
}

public enum TipoLavoro
{
    Assemblaggio = 0,
    Refitting = 1,
    Collaudo = 2,
    Riparazione = 3,
    ManutenzioneOrdinaria = 4
}

public enum StatoOrdine
{
    Aperto = 0,
    InCorso = 1,
    InAttesaRicambi = 2,
    InCollaudo = 3,
    Completato = 4,
    Annullato = 5
}

public enum StatoFase
{
    DaFare = 0,
    InCorso = 1,
    Completata = 2,
    Bloccata = 3
}

public enum TipoMovimento
{
    Ingresso = 0,
    Uscita = 1,
    Trasferimento = 2,
    Reso = 3,
    Scarico = 4
}

public enum TipoMagazzino
{
    Centrale = 0,
    PersonaleTecnico = 1
}

public enum EsitoCollaudo
{
    NonEseguito = 0,
    Positivo = 1,
    Negativo = 2,
    Parziale = 3
}

public enum TipoAllegato
{
    Foto = 0,
    DocumentoTecnico = 1,
    SchedaCollaudo = 2,
    Altro = 3
}

public enum DestinazionImpianto
{
    Cliente = 0,
    Magazzino = 1,
    RiparazioneEsterna = 2,
    Rottamazione = 3
}

public enum TipoPorta
{
    Standard = 0,
    Vetro = 1,
    Acciaio = 2,
    Plastica = 3,
    Altro = 4
}

public enum TipologiaValvole
{
    Lancer = 0,
    Cornelius = 1,
    Premix = 2,
    PX100 = 3,
    Altro = 4
}
