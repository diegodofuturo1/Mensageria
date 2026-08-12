namespace Mensageria.Dominio;

public class Temporada
{
    public Guid Id { get; private set; }
    public Guid SerieId { get; private set; }
    public Serie Serie { get; private set; } = null!;
    public int Numero { get; private set; }
    public decimal? NotaMedia { get; private set; }

    public List<Episodio> Episodios { get; private set; } = [];

    private Temporada() { }

    public Temporada(Guid serieId, int numero)
    {
        Id = Guid.NewGuid();
        SerieId = serieId;
        Numero = numero;
    }

    public void AtualizarNotaMedia(decimal? notaMedia)
    {
        NotaMedia = notaMedia;
    }
}
