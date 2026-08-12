namespace Mensageria.Dominio;

public class Avaliacao
{
    public const int NotaMinima = 1;
    public const int NotaMaxima = 10;

    public Guid Id { get; private set; }
    public Guid EpisodioId { get; private set; }
    public Episodio Episodio { get; private set; } = null!;
    public int Nota { get; private set; }
    public DateTime CriadoEm { get; private set; }

    private Avaliacao() { }

    public Avaliacao(Guid episodioId, int nota)
    {
        if (nota is < NotaMinima or > NotaMaxima)
        {
            throw new ArgumentOutOfRangeException(nameof(nota), nota, $"Nota deve estar entre {NotaMinima} e {NotaMaxima}.");
        }

        Id = Guid.NewGuid();
        EpisodioId = episodioId;
        Nota = nota;
        CriadoEm = DateTime.UtcNow;
    }
}
