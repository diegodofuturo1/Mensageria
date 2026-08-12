namespace Mensageria.Dominio;

public class Serie
{
    public Guid Id { get; private set; }
    public string Titulo { get; private set; } = string.Empty;
    public decimal? NotaMedia { get; private set; }

    public List<Temporada> Temporadas { get; private set; } = [];

    private Serie() { }

    public Serie(string titulo)
    {
        Id = Guid.NewGuid();
        Titulo = titulo;
    }

    public void AtualizarNotaMedia(decimal? notaMedia)
    {
        NotaMedia = notaMedia;
    }
}
