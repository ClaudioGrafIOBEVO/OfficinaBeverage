using Microsoft.EntityFrameworkCore;
using OfficinaBeverage.Domain.Entities;
using OfficinaBeverage.Domain.Enums;

namespace OfficinaBeverage.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // ── DbSets ───────────────────────────────────────────────────────────────
    public DbSet<Cliente> Clienti => Set<Cliente>();
    public DbSet<Utente> Utenti => Set<Utente>();
    public DbSet<Impianto> Impianti => Set<Impianto>();
    public DbSet<OrdinelavOro> OrdiniLavoro => Set<OrdinelavOro>();
    public DbSet<FaseLavorazione> FasiLavorazione => Set<FaseLavorazione>();
    public DbSet<Collaudo> Collaudi => Set<Collaudo>();
    public DbSet<Magazzino> Magazzini => Set<Magazzino>();
    public DbSet<Articolo> Articoli => Set<Articolo>();
    public DbSet<Giacenza> Giacenze => Set<Giacenza>();
    public DbSet<MovimentoMagazzino> MovimentiMagazzino => Set<MovimentoMagazzino>();
    public DbSet<Allegato> Allegati => Set<Allegato>();
    public DbSet<AlertScorte> AlertScorte => Set<AlertScorte>();
    public DbSet<ModificaImpianto> ModificheImpianto => Set<ModificaImpianto>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        // ── Cliente ──────────────────────────────────────────────────────────
        mb.Entity<Cliente>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.RagioneSociale).IsRequired().HasMaxLength(200);
            e.Property(x => x.CodiceAdHoc).HasMaxLength(50);
            e.HasIndex(x => x.CodiceAdHoc);
        });

        // ── Utente ───────────────────────────────────────────────────────────
        mb.Entity<Utente>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Email).IsRequired().HasMaxLength(200);
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Ruolo).HasConversion<string>();
            e.HasOne(x => x.MagazzinoPersonale)
             .WithMany()
             .HasForeignKey(x => x.MagazzinoPersonaleId)
             .OnDelete(DeleteBehavior.NoAction);
        });

        // ── Impianto ─────────────────────────────────────────────────────────
        mb.Entity<Impianto>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Seriale).IsRequired().HasMaxLength(100);
            e.HasIndex(x => x.Seriale).IsUnique();
            e.Property(x => x.Stato).HasConversion<string>();
            e.Property(x => x.Destinazione).HasConversion<string>();
            e.HasOne(x => x.Cliente)
             .WithMany(c => c.Impianti)
             .HasForeignKey(x => x.ClienteId)
             .OnDelete(DeleteBehavior.NoAction);
        });

        // ── Ordine Lavoro ────────────────────────────────────────────────────
        mb.Entity<OrdinelavOro>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Numero).IsRequired().HasMaxLength(30);
            e.HasIndex(x => x.Numero).IsUnique();
            e.Property(x => x.TipoLavoro).HasConversion<string>();
            e.Property(x => x.Stato).HasConversion<string>();
            e.HasOne(x => x.Impianto)
             .WithMany(i => i.OrdiniLavoro)
             .HasForeignKey(x => x.ImpiantoId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Tecnico)
             .WithMany(u => u.OrdiniAssegnati)
             .HasForeignKey(x => x.TecnicoId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Responsabile)
             .WithMany()
             .HasForeignKey(x => x.ResponsabileId)
             .OnDelete(DeleteBehavior.NoAction);
        });

        // ── Fase Lavorazione ─────────────────────────────────────────────────
        mb.Entity<FaseLavorazione>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Stato).HasConversion<string>();
            e.HasOne(x => x.OrdineLavoro)
             .WithMany(o => o.Fasi)
             .HasForeignKey(x => x.OrdineId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Tecnico)
             .WithMany(u => u.FasiEseguite)
             .HasForeignKey(x => x.TecnicoId)
             .OnDelete(DeleteBehavior.NoAction);
        });

        // ── Collaudo ─────────────────────────────────────────────────────────
        mb.Entity<Collaudo>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Esito).HasConversion<string>();
            e.HasOne(x => x.OrdineLavoro)
             .WithMany(o => o.Collaudi)
             .HasForeignKey(x => x.OrdineId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Tecnico)
             .WithMany()
             .HasForeignKey(x => x.TecnicoId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Magazzino ────────────────────────────────────────────────────────
        mb.Entity<Magazzino>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Tipo).HasConversion<string>();
            e.Property(x => x.Nome).IsRequired().HasMaxLength(100);
        });

        // ── Articolo ─────────────────────────────────────────────────────────
        mb.Entity<Articolo>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Codice).IsRequired().HasMaxLength(50);
            e.HasIndex(x => x.Codice).IsUnique();
            e.Property(x => x.CodiceAdHoc).HasMaxLength(50);
            e.HasIndex(x => x.CodiceAdHoc);
        });

        // ── Giacenza ─────────────────────────────────────────────────────────
        mb.Entity<Giacenza>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.MagazzinoId, x.ArticoloId }).IsUnique();
            e.HasOne(x => x.Magazzino)
             .WithMany(m => m.Giacenze)
             .HasForeignKey(x => x.MagazzinoId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Articolo)
             .WithMany(a => a.Giacenze)
             .HasForeignKey(x => x.ArticoloId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Movimento Magazzino ───────────────────────────────────────────────
        mb.Entity<MovimentoMagazzino>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Tipo).HasConversion<string>();
            e.HasOne(x => x.Articolo)
             .WithMany(a => a.Movimenti)
             .HasForeignKey(x => x.ArticoloId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.MagazzinoDa)
             .WithMany()
             .HasForeignKey(x => x.MagazzinoDaId)
             .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.MagazzinoA)
             .WithMany()
             .HasForeignKey(x => x.MagazzinoAId)
             .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.OrdineLavoro)
             .WithMany(o => o.Movimenti)
             .HasForeignKey(x => x.OrdineId)
             .OnDelete(DeleteBehavior.NoAction);
        });

        // ── Allegato ─────────────────────────────────────────────────────────
        mb.Entity<Allegato>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Tipo).HasConversion<string>();
            e.Property(x => x.Percorso).IsRequired().HasMaxLength(500);
        });


        // ── Alert Scorte ─────────────────────────────────────────────────────
        mb.Entity<AlertScorte>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasOne(x => x.Articolo).WithMany().HasForeignKey(x => x.ArticoloId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Magazzino).WithMany().HasForeignKey(x => x.MagazzinoId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }

    // ── Soft audit automatico ─────────────────────────────────────────────────
    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var entry in ChangeTracker.Entries<Domain.Common.BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTime.UtcNow;
        }
        return base.SaveChangesAsync(ct);
    }
}
