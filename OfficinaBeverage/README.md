# Officina Beverage — Gestionale Officina

Sistema per la gestione di un'officina per la riparazione e preparazione di impianti beverage.

---

## Architettura

```
OfficinaBeverage.sln
├── OfficinaBeverage.Domain          # Entità, enum, interfacce (nessuna dipendenza)
├── OfficinaBeverage.Application     # Logica business, MediatR commands/queries, DTOs
├── OfficinaBeverage.Infrastructure  # EF Core, SQL Server, repository, servizi esterni
├── OfficinaBeverage.API             # ASP.NET Core 8 Web API (JWT, Swagger)
└── OfficinaBeverage.WPF             # Client Windows (WPF .NET 8, MVVM, MaterialDesign)
```

## Prerequisiti

- .NET 8 SDK
- SQL Server (aziendale o locale per sviluppo)
- Visual Studio 2022 (v17.8+) oppure Rider

## Configurazione rapida

### 1. Database

Modifica la connection string in `src/OfficinaBeverage.API/appsettings.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=SERVER_AZIENDALE;Database=OfficinaBeverage;Trusted_Connection=True;TrustServerCertificate=True"
}
```

Applica le migrazioni:

```bash
cd src/OfficinaBeverage.API
dotnet ef database update
```

### 2. JWT

Cambia la chiave JWT in `appsettings.json` (minimo 32 caratteri):

```json
"Jwt": {
  "Key": "CHIAVE_SEGRETA_MINIMO_32_CARATTERI_CAMBIALA!!"
}
```

### 3. Avvio API

```bash
cd src/OfficinaBeverage.API
dotnet run
```

Swagger disponibile su: `https://localhost:7001/swagger`

### 4. Configurazione WPF

In `src/OfficinaBeverage.WPF/App.config` (da creare):

```xml
<configuration>
  <appSettings>
    <add key="ApiBaseUrl" value="https://SERVER_AZIENDALE:7001/" />
  </appSettings>
</configuration>
```

### 5. Avvio client WPF

Aprire la soluzione in Visual Studio, impostare `OfficinaBeverage.WPF` come progetto di avvio e premere F5.

---

## Struttura del database

| Tabella             | Descrizione                                      |
|---------------------|--------------------------------------------------|
| Clienti             | Anagrafica clienti proprietari degli impianti    |
| Utenti              | Utenti del sistema con ruolo                     |
| Impianti            | Impianti beverage in ingresso/uscita officina    |
| OrdiniLavoro        | Ordini di riparazione, assemblaggio, refitting   |
| FasiLavorazione     | Fasi sequenziali di ogni ordine                  |
| Collaudi            | Esiti test e collaudo impianti                   |
| Magazzini           | Magazzino centrale + magazzini personali tecnici |
| Articoli            | Ricambi e componenti (sincronizzati con AdHoc)   |
| Giacenze            | Quantità per articolo per magazzino              |
| MovimentiMagazzino  | Log completo entrate/uscite/trasferimenti        |
| Allegati            | Foto e documenti tecnici                         |
| AlertScorte         | Notifiche scorte sotto soglia                    |

## Ruoli utente

| Ruolo                    | Accessi                                                         |
|--------------------------|-----------------------------------------------------------------|
| Admin                    | Tutto                                                           |
| ResponsabileOfficina     | Come Admin                                                      |
| Tecnico                  | Propri ordini, magazzino personale, avanzamento fasi            |
| Magazziniere             | Magazzino centrale, movimenti, alert, sync Ad Hoc Zucchetti     |
| OperatoreCentroAssistenza| Registrazione impianti in ingresso, visualizzazione stato       |

## Stack tecnologico

- **Backend**: ASP.NET Core 8 Web API + Entity Framework Core + MediatR + FluentValidation
- **Database**: SQL Server (server aziendale)
- **Cache**: Redis (opzionale) o in-memory
- **Frontend**: WPF .NET 8 + CommunityToolkit.Mvvm + MaterialDesignThemes
- **Pattern**: Clean Architecture, CQRS, Repository, MVVM
- **Integrazione**: Ad Hoc Zucchetti via REST API / database condiviso
- **Mobile futuro**: Stessa API REST, app Android/iOS (MAUI o React Native)

## Roadmap futura

- [ ] App mobile (MAUI) che consuma le stesse API
- [ ] Integrazione completa Ad Hoc Zucchetti (ordini fornitore automatici)
- [ ] Dashboard real-time con SignalR
- [ ] Scansione QR/barcode impianti da webcam
- [ ] Report e statistiche (PDF export)
- [ ] Backup automatico allegati su share aziendale
