using Microsoft.EntityFrameworkCore;
using SevenMPay.Api.Dominio;

namespace SevenMPay.Api.Dados;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Cobranca> Cobrancas => Set<Cobranca>();
    public DbSet<Estorno> Estornos => Set<Estorno>();
    public DbSet<LinkPagamento> Links => Set<LinkPagamento>();
    public DbSet<ChaveApi> ChavesApi => Set<ChaveApi>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        // As tabelas com trigger precisam ser declaradas aqui (exigência do EF Core + SQL Server).
        m.Entity<Cobranca>(e =>
        {
            e.ToTable("Cobrancas", t =>
            {
                t.HasTrigger("trg_Cobrancas_Auditoria");
                t.HasTrigger("trg_Cobrancas_BloqueiaExclusao");
            });
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasMaxLength(20);
            e.Property(x => x.Valor).HasPrecision(18, 2);
            e.Property(x => x.Taxa).HasPrecision(18, 2);
            e.Property(x => x.Liquido).HasPrecision(18, 2);
            e.Property(x => x.Forma).HasMaxLength(20);
            e.Property(x => x.Status).HasMaxLength(20);
            e.Property(x => x.Ambiente).HasMaxLength(4);
            e.Property(x => x.Descricao).HasMaxLength(200);
            e.Property(x => x.ClienteId).HasMaxLength(60);
            e.Property(x => x.PixCopiaECola).HasMaxLength(200);
            e.HasIndex(x => new { x.Ambiente, x.Status, x.CriadoEm });   // acelera listagens e filtros
        });

        m.Entity<Estorno>(e =>
        {
            e.ToTable("Estornos");
            e.Property(x => x.CobrancaId).HasMaxLength(20);
            e.Property(x => x.Valor).HasPrecision(18, 2);
            e.Property(x => x.Motivo).HasMaxLength(200);
            e.HasOne<Cobranca>().WithMany().HasForeignKey(x => x.CobrancaId);
            e.HasIndex(x => x.CobrancaId);
        });

        m.Entity<LinkPagamento>(e =>
        {
            e.ToTable("LinksPagamento");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasMaxLength(20);
            e.Property(x => x.Valor).HasPrecision(18, 2);
            e.Property(x => x.Descricao).HasMaxLength(200);
            e.Property(x => x.Formas).HasMaxLength(100);
            e.Property(x => x.Url).HasMaxLength(200);
            e.Property(x => x.Ambiente).HasMaxLength(4);
        });

        m.Entity<ChaveApi>(e =>
        {
            e.ToTable("ChavesApi");
            e.Property(x => x.Ambiente).HasMaxLength(4);
            e.Property(x => x.Hash).HasMaxLength(64);
            e.HasIndex(x => x.Hash).IsUnique();
        });

        m.Entity<Usuario>(e =>
        {
            e.ToTable("Usuarios");
            e.Property(x => x.Nome).HasMaxLength(100);
            e.Property(x => x.Email).HasMaxLength(150);
            e.Property(x => x.SenhaHash).HasMaxLength(200);
            e.Property(x => x.Ambiente).HasMaxLength(4);
            e.HasIndex(x => x.Email).IsUnique();
        });
    }
}
