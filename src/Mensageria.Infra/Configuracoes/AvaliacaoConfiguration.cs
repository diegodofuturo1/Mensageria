using Mensageria.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mensageria.Infra.Configuracoes;

public class AvaliacaoConfiguration : IEntityTypeConfiguration<Avaliacao>
{
    public void Configure(EntityTypeBuilder<Avaliacao> builder)
    {
        builder.ToTable("Avaliacoes", t => t.HasCheckConstraint(
            "CK_Avaliacoes_Nota",
            $"[Nota] BETWEEN {Avaliacao.NotaMinima} AND {Avaliacao.NotaMaxima}"));

        builder.HasKey(a => a.Id);

        builder.Property(a => a.Nota)
            .IsRequired();

        builder.Property(a => a.CriadoEm)
            .IsRequired();

        builder.HasIndex(a => a.EpisodioId)
            .IsUnique();
    }
}
