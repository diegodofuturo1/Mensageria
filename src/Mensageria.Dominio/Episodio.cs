namespace Mensageria.Dominio;

public class Episodio
{
    public Guid Id { get; private set; }
    public Guid TemporadaId { get; private set; }
    public Temporada Temporada { get; private set; } = null!;
    public int Numero { get; private set; }
    public string Titulo { get; private set; } = string.Empty;

    public Avaliacao? Avaliacao { get; private set; }

    private Episodio() { }

    public Episodio(Guid temporadaId, int numero, string titulo)
    {
        Id = Guid.NewGuid();
        TemporadaId = temporadaId;
        Numero = numero;
        Titulo = titulo;
    }
}
