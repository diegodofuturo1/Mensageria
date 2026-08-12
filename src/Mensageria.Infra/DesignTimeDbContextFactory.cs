using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Mensageria.Infra;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MensageriaDbContext>
{
    public MensageriaDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("MENSAGERIA_DB_CONNECTION")
            ?? throw new InvalidOperationException(
                "Defina a variavel de ambiente MENSAGERIA_DB_CONNECTION antes de rodar comandos do dotnet-ef " +
                "(ex.: Server=localhost,1433;Database=Mensageria;User Id=sa;Password=...;TrustServerCertificate=True;).");

        var optionsBuilder = new DbContextOptionsBuilder<MensageriaDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new MensageriaDbContext(optionsBuilder.Options);
    }
}
