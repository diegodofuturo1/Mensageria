using Mensageria.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Mensageria.Infra;

public class MensageriaDbContext(DbContextOptions<MensageriaDbContext> options) : DbContext(options)
{
    public DbSet<Serie> Series => Set<Serie>();
    public DbSet<Temporada> Temporadas => Set<Temporada>();
    public DbSet<Episodio> Episodios => Set<Episodio>();
    public DbSet<Avaliacao> Avaliacoes => Set<Avaliacao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MensageriaDbContext).Assembly);
        SeedData.Aplicar(modelBuilder);
    }
}
