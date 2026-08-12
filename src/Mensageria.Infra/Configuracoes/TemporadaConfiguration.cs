using Mensageria.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mensageria.Infra.Configuracoes;

public class TemporadaConfiguration : IEntityTypeConfiguration<Temporada>
{
    public void Configure(EntityTypeBuilder<Temporada> builder)
    {
        builder.ToTable("Temporadas");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Numero)
            .IsRequired();

        builder.Property(t => t.NotaMedia)
            .HasColumnType("decimal(4,2)");

        builder.HasIndex(t => new { t.SerieId, t.Numero })
            .IsUnique();

        builder.HasMany(t => t.Episodios)
            .WithOne(e => e.Temporada)
            .HasForeignKey(e => e.TemporadaId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
