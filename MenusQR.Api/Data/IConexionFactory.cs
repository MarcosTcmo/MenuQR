using Npgsql;

public interface IConexionFactory
{
    NpgsqlConnection Crear();
}
