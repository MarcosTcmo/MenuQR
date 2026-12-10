using Npgsql;

public sealed class ConexionFactory(IConfiguration config) : IConexionFactory
{
    private readonly string _cs = config.GetConnectionString("Postgres")
        ?? throw new InvalidOperationException("Falta ConnectionStrings:Postgres");

    public NpgsqlConnection Crear() => new(_cs);
}
