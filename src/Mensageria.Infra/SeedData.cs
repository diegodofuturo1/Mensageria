using Mensageria.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Mensageria.Infra;

public static class SeedData
{
    private static readonly Guid SerieId = new("10000000-0000-0000-0000-000000000001");
    private static readonly Guid Temporada1Id = new("20000000-0000-0000-0000-000000000001");
    private static readonly Guid Temporada2Id = new("20000000-0000-0000-0000-000000000002");
    private static readonly Guid Episodio1x1Id = new("30000000-0000-0000-0000-000000000001");
    private static readonly Guid Episodio1x2Id = new("30000000-0000-0000-0000-000000000002");
    private static readonly Guid Episodio1x3Id = new("30000000-0000-0000-0000-000000000003");
    private static readonly Guid Episodio2x1Id = new("30000000-0000-0000-0000-000000000004");
    private static readonly Guid Episodio2x2Id = new("30000000-0000-0000-0000-000000000005");
    private static readonly Guid Avaliacao1x1Id = new("40000000-0000-0000-0000-000000000001");
    private static readonly Guid Avaliacao1x2Id = new("40000000-0000-0000-0000-000000000002");
    private static readonly Guid Avaliacao1x3Id = new("40000000-0000-0000-0000-000000000003");
    private static readonly Guid Avaliacao2x1Id = new("40000000-0000-0000-0000-000000000004");
    private static readonly Guid Avaliacao2x2Id = new("40000000-0000-0000-0000-000000000005");
    private static readonly DateTime CriadoEm = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static void Aplicar(ModelBuilder builder)
    {
        builder.Entity<Serie>().HasData(new
        {
            Id = SerieId,
            Titulo = "Serie Piloto",
            NotaMedia = 8.00m,
        });

        builder.Entity<Temporada>().HasData(
            new { Id = Temporada1Id, SerieId, Numero = 1, NotaMedia = 8.00m },
            new { Id = Temporada2Id, SerieId, Numero = 2, NotaMedia = 8.00m });

        builder.Entity<Episodio>().HasData(
            new { Id = Episodio1x1Id, TemporadaId = Temporada1Id, Numero = 1, Titulo = "O Comeco" },
            new { Id = Episodio1x2Id, TemporadaId = Temporada1Id, Numero = 2, Titulo = "A Virada" },
            new { Id = Episodio1x3Id, TemporadaId = Temporada1Id, Numero = 3, Titulo = "O Fecho da Temporada" },
            new { Id = Episodio2x1Id, TemporadaId = Temporada2Id, Numero = 1, Titulo = "Novos Rumos" },
            new { Id = Episodio2x2Id, TemporadaId = Temporada2Id, Numero = 2, Titulo = "O Final" });

        builder.Entity<Avaliacao>().HasData(
            new { Id = Avaliacao1x1Id, EpisodioId = Episodio1x1Id, Nota = 8, CriadoEm },
            new { Id = Avaliacao1x2Id, EpisodioId = Episodio1x2Id, Nota = 9, CriadoEm },
            new { Id = Avaliacao1x3Id, EpisodioId = Episodio1x3Id, Nota = 7, CriadoEm },
            new { Id = Avaliacao2x1Id, EpisodioId = Episodio2x1Id, Nota = 10, CriadoEm },
            new { Id = Avaliacao2x2Id, EpisodioId = Episodio2x2Id, Nota = 6, CriadoEm });
    }
}
