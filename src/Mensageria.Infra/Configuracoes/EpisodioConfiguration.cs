using Mensageria.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mensageria.Infra.Configuracoes;

public class EpisodioConfiguration : IEntityTypeConfiguration<Episodio>
{
    public void Configure(EntityTypeBuilder<Episodio> builder)
    {
        builder.ToTable("Episodios");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Titulo)
            .IsRequired()
            .HasMaxLength(200);

        builder.HasIndex(e => new { e.TemporadaId, e.Numero })
            .IsUnique();

        builder.HasOne(e => e.Avaliacao)
            .WithOne(a => a.Episodio)
            .HasForeignKey<Avaliacao>(a => a.EpisodioId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
