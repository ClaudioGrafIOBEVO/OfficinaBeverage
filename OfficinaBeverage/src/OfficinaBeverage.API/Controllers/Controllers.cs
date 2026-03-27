using BCrypt.Net;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OfficinaBeverage.Application.DTOs;
using OfficinaBeverage.Application.Features.Magazzino;
using OfficinaBeverage.Application.Features.OrdiniLavoro;
using OfficinaBeverage.Domain.Enums;
using OfficinaBeverage.Infrastructure.Persistence;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace OfficinaBeverage.API.Controllers;

// ── AUTH ──────────────────────────────────────────────────────────────────────
[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    /// <summary>Crea l'utente admin iniziale (eseguire solo al primo avvio)</summary>
    [HttpPost("seed")]
    public async Task<IActionResult> SeedAdmin()
    {
        if (await _db.Utenti.AnyAsync(u => u.Email == "admin@officina.it"))
            return Ok(new { messaggio = "Utente admin già esistente", email = "admin@officina.it" });

        var magazzinoCentrale = new Domain.Entities.Magazzino
        {
            Nome = "Magazzino Centrale",
            Tipo = TipoMagazzino.Centrale,
            Ubicazione = "Officina principale",
            CreatedAt = DateTime.UtcNow
        };
        _db.Magazzini.Add(magazzinoCentrale);

        var utente = new Domain.Entities.Utente
        {
            Nome = "Admin",
            Cognome = "Officina",
            Email = "admin@officina.it",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
            Ruolo = RuoloUtente.Admin,
            Attivo = true,
            Matricola = "ADM001",
            CreatedAt = DateTime.UtcNow
        };
        _db.Utenti.Add(utente);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            messaggio = "Setup iniziale completato!",
            email = "admin@officina.it",
            password = "Admin123!",
            magazzino = "Magazzino Centrale creato"
        });
    }

    /// <summary>Login — restituisce JWT token</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var utente = await _db.Utenti
            .FirstOrDefaultAsync(u => u.Email == dto.Email && u.Attivo);

        if (utente == null || !BCrypt.Net.BCrypt.Verify(dto.Password, utente.PasswordHash))
            return Unauthorized(new { messaggio = "Credenziali non valide" });

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expMinutes = int.Parse(_config["Jwt:ExpiresInMinutes"] ?? "480");

        var claims = new[]
        {
            new Claim("sub", utente.Id.ToString()),
            new Claim("email", utente.Email),
            new Claim(ClaimTypes.Role, utente.Ruolo.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expMinutes),
            signingCredentials: creds
        );

        var tokenStr = new JwtSecurityTokenHandler().WriteToken(token);
        var utenteDto = new UtenteDto(
            utente.Id, utente.Nome, utente.Cognome, utente.Email,
            utente.Ruolo, utente.Attivo, utente.Matricola, utente.MagazzinoPersonaleId);

        return Ok(new TokenDto(tokenStr, "Bearer", expMinutes * 60, utenteDto));
    }
}

// ── ORDINI ────────────────────────────────────────────────────────────────────
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdiniController : ControllerBase
{
    private readonly IMediator _mediator;
    public OrdiniController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetOrdini(
        [FromQuery] StatoOrdine? stato,
        [FromQuery] int? tecnicoId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _mediator.Send(new GetOrdiniQuery(stato, tecnicoId, null, pageNumber, pageSize));
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetOrdine(int id)
    {
        var result = await _mediator.Send(new GetOrdineByIdQuery(id));
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("tecnico/{tecnicoId}")]
    public async Task<IActionResult> GetOrdiniTecnico(int tecnicoId)
    {
        var result = await _mediator.Send(new GetOrdiniByTecnicoQuery(tecnicoId));
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> CreaOrdine([FromBody] CreaOrdineDto dto)
    {
        var result = await _mediator.Send(new CreaOrdineCommand(dto));
        return CreatedAtAction(nameof(GetOrdine), new { id = result.Id }, result);
    }

    [HttpPut("{id}/fase")]
    [Authorize(Policy = "Tecnico")]
    public async Task<IActionResult> AvanzaFase(int id, [FromBody] AvanzaFaseDto dto)
    {
        if (id != dto.OrdineId) return BadRequest("Id non corrispondente");
        var result = await _mediator.Send(new AvanzaFaseCommand(dto));
        return Ok(result);
    }

    [HttpPut("{id}/tecnico")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> AssegnaTecnico(int id, [FromQuery] int tecnicoId)
    {
        var result = await _mediator.Send(new AssegnaTecnicoCommand(id, tecnicoId));
        return Ok(result);
    }

    [HttpPut("{id}/chiudi")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> ChiudiOrdine(int id, [FromQuery] string? note)
    {
        var result = await _mediator.Send(new ChiudiOrdineCommand(id, note));
        return Ok(result);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> AnnullaOrdine(int id, [FromQuery] string motivazione)
    {
        var result = await _mediator.Send(new AnnullaOrdineCommand(id, motivazione));
        return result ? NoContent() : NotFound();
    }
}

// ── IMPIANTI ─────────────────────────────────────────────────────────────────
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ImpiantiController : ControllerBase
{
    private readonly OfficinaBeverage.Infrastructure.Handlers.ImpiantiService _service;
    public ImpiantiController(OfficinaBeverage.Infrastructure.Handlers.ImpiantiService service)
        => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetImpianti(
        [FromQuery] TipologiaImpianto? tipologia,
        [FromQuery] StatoImpianto? stato,
        [FromQuery] string? cerca)
        => Ok(await _service.GetImpiantiAsync(tipologia, stato, cerca));

    [HttpGet("{id}")]
    public async Task<IActionResult> GetImpianto(int id)
    {
        var result = await _service.GetById(id);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("matricola/{matricola}")]
    public async Task<IActionResult> GetByMatricola(string matricola)
    {
        var result = await _service.GetByMatricola(matricola);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("verifica-matricola/{matricola}")]
    public async Task<IActionResult> VerificaMatricola(string matricola)
        => Ok(await _service.VerificaMatricolaAsync(matricola));

    [HttpGet("{id}/storico-lavorazioni")]
    public async Task<IActionResult> GetStoricoLavorazioni(int id)
        => Ok(await _service.GetStoricoLavorazioniAsync(id));

    [HttpGet("{id}/storico-modifiche")]
    public async Task<IActionResult> GetStoricoModifiche(int id)
        => Ok(await _service.GetStoricoModificheAsync(id));

    [HttpPost]
    [Authorize(Policy = "Magazziniere")]
    public async Task<IActionResult> CreaImpianto([FromBody] CreaImpiantoDto dto)
    {
        var utenteId = int.Parse(User.FindFirst("sub")?.Value ?? "0");
        var nomeUtente = User.FindFirst("email")?.Value ?? "sistema";
        var (result, errore) = await _service.CreaAsync(dto, utenteId, nomeUtente);
        if (errore != null) return Conflict(new { messaggio = errore });
        return CreatedAtAction(nameof(GetImpianto), new { id = result!.Id }, result);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "Tecnico")]
    public async Task<IActionResult> AggiornaImpianto(int id, [FromBody] AggiornaImpiantoDto dto)
    {
        if (id != dto.Id) return BadRequest();
        var utenteId = int.Parse(User.FindFirst("sub")?.Value ?? "0");
        var nomeUtente = User.FindFirst("email")?.Value ?? "sistema";
        var isSuperAdmin = User.IsInRole("Admin");
        var (result, errore) = await _service.AggiornaAsync(dto, utenteId, nomeUtente, isSuperAdmin);
        if (errore != null) return BadRequest(new { messaggio = errore });
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost("{id}/allegati")]
    [Authorize(Policy = "Tecnico")]
    public IActionResult CaricaAllegato(int id, IFormFile file)
    {
        if (file.Length == 0) return BadRequest("File vuoto");
        return Ok(new { NomeFile = file.FileName, Dimensione = file.Length });
    }
}


// ── MAGAZZINO ─────────────────────────────────────────────────────────────────
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MagazzinoController : ControllerBase
{
    private readonly IMediator _mediator;
    public MagazzinoController(IMediator mediator) => _mediator = mediator;

    [HttpGet("giacenze")]
    public async Task<IActionResult> GetGiacenze(
        [FromQuery] int? magazzinoId,
        [FromQuery] bool soloSottoSoglia = false)
    {
        var result = await _mediator.Send(new GetGiacenzeQuery(magazzinoId, null, soloSottoSoglia));
        return Ok(result);
    }

    [HttpGet("movimenti")]
    public async Task<IActionResult> GetMovimenti(
        [FromQuery] int? magazzinoId,
        [FromQuery] DateTime? dal,
        [FromQuery] DateTime? al,
        [FromQuery] int pageNumber = 1)
    {
        var result = await _mediator.Send(new GetMovimentiQuery(magazzinoId, null, dal, al, pageNumber));
        return Ok(result);
    }

    [HttpPost("movimenti")]
    [Authorize(Policy = "Tecnico")]
    public async Task<IActionResult> RegistraMovimento([FromBody] CreaMovimentoDto dto)
    {
        var utenteId = int.Parse(User.FindFirst("sub")?.Value ?? "0");
        var result = await _mediator.Send(new RegistraMovimentoCommand(dto, utenteId));
        return Ok(result);
    }

    [HttpGet("alert")]
    [Authorize(Policy = "Magazziniere")]
    public async Task<IActionResult> GetAlert()
    {
        var result = await _mediator.Send(new GetAlertScorteQuery());
        return Ok(result);
    }

    [HttpPost("sync-adhoc")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> SincronizzaAdHoc()
    {
        var result = await _mediator.Send(new SincronizzaArticoliAdHocCommand());
        return Ok(result);
    }
}


// ── SEED DEMO ─────────────────────────────────────────────────────────────────
[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
public class SeedController : ControllerBase
{
    private readonly AppDbContext _db;

    public SeedController(AppDbContext db) => _db = db;

    [HttpPost("demo")]
    public async Task<IActionResult> SeedDemo()
    {
        if (await _db.Clienti.AnyAsync())
            return Ok(new { messaggio = "Dati demo già presenti" });

        // ── CLIENTI ──────────────────────────────────────────────────────────
        var clienti = new[]
        {
            new Domain.Entities.Cliente { RagioneSociale = "Bar Centrale Srl", Citta = "Milano", Telefono = "02-1234567", Email = "ordini@barcentrale.it", CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Cliente { RagioneSociale = "Hotel Visconti SpA", Citta = "Roma", Telefono = "06-9876543", Email = "manutenzione@hotelvisconti.it", CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Cliente { RagioneSociale = "Mensa Industriale Fiat", Citta = "Torino", Telefono = "011-5554433", Email = "acquisti@mensafiat.it", CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Cliente { RagioneSociale = "Caffè Duomo", Citta = "Firenze", Telefono = "055-2223344", Email = "info@caffeduomo.it", CreatedAt = DateTime.UtcNow },
        };
        _db.Clienti.AddRange(clienti);

        // ── MAGAZZINI ─────────────────────────────────────────────────────────
        var magCentrale = await _db.Magazzini.FirstOrDefaultAsync(m => m.Tipo == TipoMagazzino.Centrale)
                          ?? new Domain.Entities.Magazzino { Nome = "Magazzino Centrale", Tipo = TipoMagazzino.Centrale, Ubicazione = "Officina principale", CreatedAt = DateTime.UtcNow };
        if (magCentrale.Id == 0) _db.Magazzini.Add(magCentrale);

        var magFerretti = new Domain.Entities.Magazzino { Nome = "Mag. Ferretti", Tipo = TipoMagazzino.PersonaleTecnico, Ubicazione = "Banco tecnico 1", CreatedAt = DateTime.UtcNow };
        var magBruno    = new Domain.Entities.Magazzino { Nome = "Mag. Bruno",    Tipo = TipoMagazzino.PersonaleTecnico, Ubicazione = "Banco tecnico 2", CreatedAt = DateTime.UtcNow };
        _db.Magazzini.AddRange(magFerretti, magBruno);

        // ── UTENTI TECNICI ────────────────────────────────────────────────────
        var tecnico1 = new Domain.Entities.Utente
        {
            Nome = "Luca", Cognome = "Ferretti", Email = "l.ferretti@officina.it",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Tecnico123!"),
            Ruolo = RuoloUtente.Tecnico, Attivo = true, Matricola = "TEC001",
            MagazzinoPersonale = magFerretti, CreatedAt = DateTime.UtcNow
        };
        var tecnico2 = new Domain.Entities.Utente
        {
            Nome = "Giuseppe", Cognome = "Bruno", Email = "g.bruno@officina.it",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Tecnico123!"),
            Ruolo = RuoloUtente.Tecnico, Attivo = true, Matricola = "TEC002",
            MagazzinoPersonale = magBruno, CreatedAt = DateTime.UtcNow
        };
        var magazziniere = new Domain.Entities.Utente
        {
            Nome = "Sara", Cognome = "Ricci", Email = "s.ricci@officina.it",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Mag123!"),
            Ruolo = RuoloUtente.Magazziniere, Attivo = true, Matricola = "MAG001",
            CreatedAt = DateTime.UtcNow
        };
        _db.Utenti.AddRange(tecnico1, tecnico2, magazziniere);
        await _db.SaveChangesAsync();

        // ── ARTICOLI ──────────────────────────────────────────────────────────
        var articoli = new[]
        {
            new Domain.Entities.Articolo { Codice = "ART-0412", Descrizione = "Filtro carbone attivo 10\"", Categoria = "Filtri", UnitaMisura = "pz", SogliaMinima = 10, CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Articolo { Codice = "ART-0118", Descrizione = "O-ring 22mm EPDM",          Categoria = "Guarnizioni", UnitaMisura = "pz", SogliaMinima = 20, CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Articolo { Codice = "ART-0229", Descrizione = "Valvola riduttrice 3/8\"",  Categoria = "Valvole",     UnitaMisura = "pz", SogliaMinima = 5,  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Articolo { Codice = "ART-0331", Descrizione = "Guarnizione piana 1/2\"",   Categoria = "Guarnizioni", UnitaMisura = "pz", SogliaMinima = 10, CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Articolo { Codice = "ART-0455", Descrizione = "Scheda PCB v3 controllo",   Categoria = "Elettronica", UnitaMisura = "pz", SogliaMinima = 5,  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Articolo { Codice = "ART-0512", Descrizione = "Tubo PVC Ø8mm",             Categoria = "Tubi",        UnitaMisura = "m",  SogliaMinima = 5,  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Articolo { Codice = "ART-0601", Descrizione = "Detergente lavaggio kg",    Categoria = "Consumabili", UnitaMisura = "kg", SogliaMinima = 3,  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Articolo { Codice = "ART-0702", Descrizione = "Nastro imballo 50mm",       Categoria = "Imballaggio", UnitaMisura = "rt", SogliaMinima = 5,  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Articolo { Codice = "ART-0803", Descrizione = "Gas refrigerante R134a",    Categoria = "Refrigerazione", UnitaMisura = "kg", SogliaMinima = 2, CreatedAt = DateTime.UtcNow },
        };
        _db.Articoli.AddRange(articoli);
        await _db.SaveChangesAsync();

        // ── GIACENZE ──────────────────────────────────────────────────────────
        var giacenze = new[]
        {
            new Domain.Entities.Giacenza { MagazzinoId = magCentrale.Id, ArticoloId = articoli[0].Id, Quantita = 2,  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Giacenza { MagazzinoId = magCentrale.Id, ArticoloId = articoli[1].Id, Quantita = 0,  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Giacenza { MagazzinoId = magCentrale.Id, ArticoloId = articoli[2].Id, Quantita = 1,  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Giacenza { MagazzinoId = magCentrale.Id, ArticoloId = articoli[3].Id, Quantita = 48, CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Giacenza { MagazzinoId = magCentrale.Id, ArticoloId = articoli[4].Id, Quantita = 3,  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Giacenza { MagazzinoId = magCentrale.Id, ArticoloId = articoli[5].Id, Quantita = 34, CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Giacenza { MagazzinoId = magCentrale.Id, ArticoloId = articoli[6].Id, Quantita = 8,  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Giacenza { MagazzinoId = magCentrale.Id, ArticoloId = articoli[7].Id, Quantita = 12, CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Giacenza { MagazzinoId = magCentrale.Id, ArticoloId = articoli[8].Id, Quantita = 1,  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Giacenza { MagazzinoId = magFerretti.Id, ArticoloId = articoli[1].Id, Quantita = 5,  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Giacenza { MagazzinoId = magFerretti.Id, ArticoloId = articoli[3].Id, Quantita = 10, CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Giacenza { MagazzinoId = magBruno.Id,    ArticoloId = articoli[2].Id, Quantita = 2,  CreatedAt = DateTime.UtcNow },
        };
        _db.Giacenze.AddRange(giacenze);

        // ── IMPIANTI ──────────────────────────────────────────────────────────
        var impianti = new[]
        {
            new Domain.Entities.Impianto { Seriale = "SN-2401", Tipo = "Macchina caffè",  Marca = "Dalla Corte",      Modello = "DC Pro",     Stato = StatoImpianto.InLavorazione, Destinazione = DestinazionImpianto.Cliente, ClienteId = clienti[0].Id, DataIngresso = DateTime.UtcNow.AddDays(-11), CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Impianto { Seriale = "SN-1988", Tipo = "Fontanella",       Marca = "Celli",            Modello = "AQua",        Stato = StatoImpianto.InAttesa,      Destinazione = DestinazionImpianto.Cliente, ClienteId = clienti[2].Id, DataIngresso = DateTime.UtcNow.AddDays(-13), CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Impianto { Seriale = "SN-2399", Tipo = "Macchina caffè",  Marca = "La Marzocco",      Modello = "FB80",        Stato = StatoImpianto.InCollaudo,    Destinazione = DestinazionImpianto.Cliente, ClienteId = clienti[1].Id, DataIngresso = DateTime.UtcNow.AddDays(-16), CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Impianto { Seriale = "SN-2210", Tipo = "Dispenser birra", Marca = "Lindr",            Modello = "Pygmy 25",    Stato = StatoImpianto.InAttesa,      Destinazione = DestinazionImpianto.Cliente, ClienteId = clienti[3].Id, DataIngresso = DateTime.UtcNow.AddDays(-20), CreatedAt = DateTime.UtcNow },
            new Domain.Entities.Impianto { Seriale = "SN-0991", Tipo = "Macchina caffè",  Marca = "Nuova Simonelli", Modello = "Aurelia II",  Stato = StatoImpianto.Completato,    Destinazione = DestinazionImpianto.Cliente, ClienteId = clienti[0].Id, DataIngresso = DateTime.UtcNow.AddDays(-30), DataUscita = DateTime.UtcNow.AddDays(-2), CreatedAt = DateTime.UtcNow },
        };
        _db.Impianti.AddRange(impianti);
        await _db.SaveChangesAsync();

        // ── ORDINI DI LAVORO ──────────────────────────────────────────────────
        var adminId = await _db.Utenti.Where(u => u.Ruolo == RuoloUtente.Admin).Select(u => u.Id).FirstAsync();

        var ordini = new[]
        {
            new Domain.Entities.OrdinelavOro
            {
                Numero = "OL-2026-0047", TipoLavoro = TipoLavoro.Assemblaggio,
                Stato = StatoOrdine.InCorso, Priorita = 1,
                Descrizione = "Revisione completa gruppo termico e sostituzione guarnizioni",
                ImpiantoId = impianti[0].Id, TecnicoId = tecnico1.Id, ResponsabileId = adminId,
                DataApertura = DateTime.UtcNow.AddDays(-11),
                DataChiusuraPrevista = DateTime.UtcNow.AddDays(4),
                CreatedAt = DateTime.UtcNow
            },
            new Domain.Entities.OrdinelavOro
            {
                Numero = "OL-2026-0046", TipoLavoro = TipoLavoro.Refitting,
                Stato = StatoOrdine.InAttesaRicambi, Priorita = 0,
                Descrizione = "Refitting completo impianto fontanella — sostituzione valvole",
                ImpiantoId = impianti[1].Id, TecnicoId = tecnico2.Id, ResponsabileId = adminId,
                DataApertura = DateTime.UtcNow.AddDays(-13),
                DataChiusuraPrevista = DateTime.UtcNow.AddDays(2),
                CreatedAt = DateTime.UtcNow
            },
            new Domain.Entities.OrdinelavOro
            {
                Numero = "OL-2026-0045", TipoLavoro = TipoLavoro.Collaudo,
                Stato = StatoOrdine.InCollaudo, Priorita = 2,
                Descrizione = "Collaudo finale post assemblaggio",
                ImpiantoId = impianti[2].Id, TecnicoId = tecnico1.Id, ResponsabileId = adminId,
                DataApertura = DateTime.UtcNow.AddDays(-16),
                DataChiusuraPrevista = DateTime.UtcNow.AddDays(-1),
                CreatedAt = DateTime.UtcNow
            },
        };
        _db.OrdiniLavoro.AddRange(ordini);
        await _db.SaveChangesAsync();

        // ── FASI LAVORAZIONE ──────────────────────────────────────────────────
        var fasi = new[]
        {
            // OL-0047 Assemblaggio
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[0].Id, Ordine = 1, Titolo = "Lavaggio impianto",          Stato = StatoFase.Completata, TecnicoId = tecnico1.Id, DataInizio = DateTime.UtcNow.AddDays(-10), DataFine = DateTime.UtcNow.AddDays(-9),  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[0].Id, Ordine = 2, Titolo = "Smontaggio e ispezione",     Stato = StatoFase.Completata, TecnicoId = tecnico1.Id, DataInizio = DateTime.UtcNow.AddDays(-9),  DataFine = DateTime.UtcNow.AddDays(-7),  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[0].Id, Ordine = 3, Titolo = "Sostituzione guarnizioni",   Stato = StatoFase.InCorso,    TecnicoId = tecnico1.Id, DataInizio = DateTime.UtcNow.AddDays(-7),  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[0].Id, Ordine = 4, Titolo = "Rimontaggio gruppo",         Stato = StatoFase.DaFare,     CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[0].Id, Ordine = 5, Titolo = "Imballaggio e spedizione",   Stato = StatoFase.DaFare,     CreatedAt = DateTime.UtcNow },

            // OL-0046 Refitting
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[1].Id, Ordine = 1, Titolo = "Lavaggio impianto",          Stato = StatoFase.Completata, TecnicoId = tecnico2.Id, DataInizio = DateTime.UtcNow.AddDays(-12), DataFine = DateTime.UtcNow.AddDays(-11), CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[1].Id, Ordine = 2, Titolo = "Analisi e diagnosi",         Stato = StatoFase.Completata, TecnicoId = tecnico2.Id, DataInizio = DateTime.UtcNow.AddDays(-11), DataFine = DateTime.UtcNow.AddDays(-10), CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[1].Id, Ordine = 3, Titolo = "Attesa ricambi valvole",     Stato = StatoFase.Bloccata,   CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[1].Id, Ordine = 4, Titolo = "Sostituzione valvole",       Stato = StatoFase.DaFare,     CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[1].Id, Ordine = 5, Titolo = "Imballaggio e spedizione",   Stato = StatoFase.DaFare,     CreatedAt = DateTime.UtcNow },

            // OL-0045 Collaudo
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[2].Id, Ordine = 1, Titolo = "Lavaggio impianto",          Stato = StatoFase.Completata, TecnicoId = tecnico1.Id, DataInizio = DateTime.UtcNow.AddDays(-15), DataFine = DateTime.UtcNow.AddDays(-14), CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[2].Id, Ordine = 2, Titolo = "Assemblaggio completo",      Stato = StatoFase.Completata, TecnicoId = tecnico1.Id, DataInizio = DateTime.UtcNow.AddDays(-14), DataFine = DateTime.UtcNow.AddDays(-10), CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[2].Id, Ordine = 3, Titolo = "Riparazione frigo",          Stato = StatoFase.Completata, TecnicoId = tecnico1.Id, DataInizio = DateTime.UtcNow.AddDays(-10), DataFine = DateTime.UtcNow.AddDays(-8),  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[2].Id, Ordine = 4, Titolo = "Test gruppo termico",        Stato = StatoFase.InCorso,    TecnicoId = tecnico1.Id, DataInizio = DateTime.UtcNow.AddDays(-2),  CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { OrdineId = ordini[2].Id, Ordine = 5, Titolo = "Collaudo finale",            Stato = StatoFase.DaFare,     CreatedAt = DateTime.UtcNow },
        };
        _db.FasiLavorazione.AddRange(fasi);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            messaggio = "Dati demo inseriti con successo!",
            clienti = clienti.Length,
            impianti = impianti.Length,
            ordini = ordini.Length,
            articoli = articoli.Length,
            utenti_creati = new[]
            {
                new { email = "l.ferretti@officina.it", password = "Tecnico123!", ruolo = "Tecnico" },
                new { email = "g.bruno@officina.it",    password = "Tecnico123!", ruolo = "Tecnico" },
                new { email = "s.ricci@officina.it",    password = "Mag123!",     ruolo = "Magazziniere" }
            }
        });
    }
}


// ── PROCEDURA CARICO MAGAZZINO ────────────────────────────────────────────────
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProceduraCaricoController : ControllerBase
{
    private readonly AppDbContext _db;
    public ProceduraCaricoController(AppDbContext db) => _db = db;

    /// <summary>Step 1 — Verifica se il seriale esiste già</summary>
    [HttpGet("verifica/{matricola}")]
    public async Task<IActionResult> VerificaSeriale(string matricola)
    {
        var imp = await _db.Impianti
            .Include(i => i.Cliente)
            .FirstOrDefaultAsync(i => i.Matricola == matricola);

        if (imp == null)
            return Ok(new { esiste = false, messaggio = "Nuovo impianto — procedi con la registrazione" });

        return Ok(new
        {
            esiste = true,
            impiantoId = imp.Id,
            matricola = imp.Matricola,
            tipologia = imp.Tipologia.ToString(),
            marca = imp.Marca,
            modello = imp.Modello,
            stato = imp.Stato.ToString(),
            cliente = imp.Cliente?.RagioneSociale,
            messaggio = $"Impianto già censito — tipologia: {imp.Tipologia}, stato: {imp.Stato}"
        });
    }

    /// <summary>Step 2 — Completa il carico: registra ingresso e imposta Disponibile</summary>
    [HttpPost("carica")]
    public async Task<IActionResult> CaricaImpianto([FromBody] CaricoImpiantoDto dto)
    {
        if (dto.ImpiantoId.HasValue)
        {
            var esistente = await _db.Impianti.FindAsync(dto.ImpiantoId.Value);
            if (esistente == null) return NotFound("Impianto non trovato");
            esistente.Stato = StatoImpianto.Disponibile;
            esistente.DataIngresso = DateTime.UtcNow;
            esistente.DataUscita = null;
            esistente.Note = dto.Note;
            await _db.SaveChangesAsync();
            return Ok(new
            {
                impiantoId = esistente.Id,
                seriale = esistente.Seriale,
                stato = esistente.Stato.ToString(),
                messaggio = $"Impianto {esistente.Seriale} caricato in magazzino — ora disponibile per l'officina"
            });
        }
        else
        {
            var nuovo = new Domain.Entities.Impianto
            {
                Seriale = dto.Seriale,
                Tipo = dto.Tipo ?? "Non specificato",
                Marca = dto.Marca,
                Modello = dto.Modello,
                ClienteId = dto.ClienteId,
                Stato = StatoImpianto.Disponibile,
                Destinazione = DestinazionImpianto.Cliente,
                Note = dto.Note,
                DataIngresso = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow
            };
            _db.Impianti.Add(nuovo);
            await _db.SaveChangesAsync();
            return Ok(new
            {
                impiantoId = nuovo.Id,
                seriale = nuovo.Seriale,
                stato = nuovo.Stato.ToString(),
                messaggio = $"Impianto {nuovo.Seriale} caricato in magazzino — ora disponibile per l'officina"
            });
        }
    }

    /// <summary>Verifica seriale accessorio (banco/testa filtro)</summary>
    [HttpGet("verifica-accessorio/{matricola}")]
    public async Task<IActionResult> VerificaAccessorio(string matricola)
    {
        var acc = await _db.Set<Domain.Entities.Accessorio>()
            .FirstOrDefaultAsync(a => a.Matricola == matricola);

        if (acc == null)
            return Ok(new { esiste = false, messaggio = "Nuovo accessorio — procedi con la registrazione" });

        return Ok(new
        {
            esiste = true,
            accessorioId = acc.Id,
            matricola = acc.Matricola,
            tipo = acc.Tipo.ToString(),
            modello = acc.Modello,
            stato = acc.Stato.ToString(),
            messaggio = $"Accessorio già censito — tipo: {acc.Tipo}, stato: {acc.Stato}"
        });
    }

    /// <summary>Lista impianti disponibili per il responsabile</summary>
    [HttpGet("disponibili")]
    public async Task<IActionResult> GetDisponibili()
    {
        var list = await _db.Impianti
            .Include(i => i.Cliente)
            .Where(i => i.Stato == StatoImpianto.Disponibile)
            .OrderBy(i => i.DataIngresso)
            .ToListAsync();

        return Ok(list.Select(i => new
        {
            id = i.Id,
            seriale = i.Seriale,
            matricola = i.Matricola,
            categoria = i.Categoria.HasValue ? i.Categoria.ToString() : "—",
            valutazioneStato = i.ValutazioneStato.HasValue ? i.ValutazioneStato.ToString() : "—",
            tipo = i.Tipo,
            marca = i.Marca,
            modello = i.Modello,
            cliente = i.Cliente?.RagioneSociale,
            dataIngresso = i.DataIngresso
        }));
    }

    /// <summary>Responsabile prende in carico e apre ordine con fasi predefinite</summary>
    [HttpPost("prendi-in-carico")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> PrendiInCarico([FromBody] PrendiInCaricoDto dto)
    {
        var impianto = await _db.Impianti.FindAsync(dto.ImpiantoId);
        if (impianto == null) return NotFound("Impianto non trovato");
        if (impianto.Stato == StatoImpianto.InLavorazione)
            return BadRequest($"Impianto non disponibile — stato attuale: {impianto.Stato}");

        var count = await _db.OrdiniLavoro.CountAsync();
        var numero = $"OL-{DateTime.UtcNow.Year}-{(count + 1):D4}";

        var ordine = new Domain.Entities.OrdinelavOro
        {
            Numero = numero,
            TipoLavoro = dto.TipoLavoro,
            ImpiantoId = dto.ImpiantoId,
            TecnicoId = dto.TecnicoId,
            ResponsabileId = dto.ResponsabileId,
            Descrizione = dto.Descrizione,
            Priorita = dto.Priorita,
            Stato = StatoOrdine.InCorso,
            DataApertura = DateTime.UtcNow,
            DataChiusuraPrevista = dto.DataChiusuraPrevista,
            CreatedAt = DateTime.UtcNow
        };
        _db.OrdiniLavoro.Add(ordine);

        // Fasi predefinite automatiche
        var fasi = new[]
        {
            new Domain.Entities.FaseLavorazione { Ordine = 1, Titolo = "Lavaggio", Stato = StatoFase.DaFare, TecnicoId = dto.TecnicoId, CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { Ordine = 2, Titolo = "Lavorazione tecnico", Stato = StatoFase.DaFare, TecnicoId = dto.TecnicoId, CreatedAt = DateTime.UtcNow },
            new Domain.Entities.FaseLavorazione { Ordine = 3, Titolo = "Imballaggio", Stato = StatoFase.DaFare, TecnicoId = dto.TecnicoId, CreatedAt = DateTime.UtcNow },
        };
        foreach (var f in fasi) { f.OrdineLavoro = ordine; }
        _db.FasiLavorazione.AddRange(fasi);

        // Aggiorna stato impianto
        impianto.Stato = StatoImpianto.InLavorazione;

        await _db.SaveChangesAsync();

        return Ok(new
        {
            ordineId = ordine.Id,
            numero = ordine.Numero,
            fasi = fasi.Select(f => new { f.Ordine, f.Titolo, stato = f.Stato.ToString() }),
            messaggio = $"Ordine {numero} aperto — impianto in lavorazione"
        });
    }

    /// <summary>Aggiunge fase Riparazione Frigo dopo il Lavaggio (decisione durante lavaggio)</summary>
    [HttpPost("aggiungi-frigo/{ordineId}")]
    [Authorize(Policy = "Tecnico")]
    public async Task<IActionResult> AggiungiFaseFreigo(int ordineId)
    {
        var ordine = await _db.OrdiniLavoro
            .Include(o => o.Fasi)
            .FirstOrDefaultAsync(o => o.Id == ordineId);

        if (ordine == null) return NotFound("Ordine non trovato");

        // Verifica che non esista già
        if (ordine.Fasi.Any(f => f.Titolo == "Riparazione frigo"))
            return BadRequest("Fase riparazione frigo già presente");

        // Sposta le fasi successive in avanti
        var fasiDaSpostare = ordine.Fasi
            .Where(f => f.Ordine >= 2 && f.Stato == StatoFase.DaFare)
            .ToList();

        foreach (var f in fasiDaSpostare)
            f.Ordine += 1;

        // Inserisce la nuova fase in posizione 2
        var nuovaFase = new Domain.Entities.FaseLavorazione
        {
            OrdineId = ordineId,
            Ordine = 2,
            Titolo = "Riparazione frigo",
            Descrizione = "Intervento reparto frigoristi",
            Stato = StatoFase.DaFare,
            CreatedAt = DateTime.UtcNow
        };
        _db.FasiLavorazione.Add(nuovaFase);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            messaggio = "Fase 'Riparazione frigo' aggiunta dopo il lavaggio",
            fasi = ordine.Fasi
                .Append(nuovaFase)
                .OrderBy(f => f.Ordine)
                .Select(f => new { f.Ordine, f.Titolo, stato = f.Stato.ToString() })
        });
    }
}

public record CaricoImpiantoDto(
    string Seriale,
    int? ImpiantoId,
    string? Tipo,
    string? Marca,
    string? Modello,
    int? ClienteId,
    string? Note
);

public record PrendiInCaricoDto(
    int ImpiantoId,
    int TecnicoId,
    int ResponsabileId,
    TipoLavoro TipoLavoro,
    int Priorita,
    string? Descrizione,
    DateTime? DataChiusuraPrevista
);

