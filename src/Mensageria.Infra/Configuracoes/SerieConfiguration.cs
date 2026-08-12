using Mensageria.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mensageria.Infra.Configuracoes;

public class SerieConfiguration : IEntityTypeConfiguration<Serie>
{
    public void Configure(EntityTypeBuilder<Serie> builder)
    {
        builder.ToTable("Series");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Titulo)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(s => s.NotaMedia)
            .HasColumnType("decimal(4,2)");

        builder.HasMany(s => s.Temporadas)
            .WithOne(t => t.Serie)
            .HasForeignKey(t => t.SerieId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
