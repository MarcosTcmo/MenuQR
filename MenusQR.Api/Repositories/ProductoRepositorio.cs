using Npgsql;

public sealed class ProductoRepositorio(IConexionFactory fabrica) : IProductoRepositorio
{
    private const string Columnas =
        "id, categoria_id, nombre, descripcion, precio_centavos, imagen_url, stock, activo";

    public async Task<IReadOnlyList<Producto>> ListarAsync(bool soloActivos, CancellationToken ct)
    {
        await using var con = fabrica.Crear();
        await con.OpenAsync(ct);
        var sql = $"select {Columnas} from producto" + (soloActivos ? " where activo" : "") + " order by nombre";
        await using var cmd = new NpgsqlCommand(sql, con);

        await using var rd = await cmd.ExecuteReaderAsync(ct);
        var lista = new List<Producto>();
        while (await rd.ReadAsync(ct)) lista.Add(Mapear(rd));
        return lista;
    }

    public async Task<Producto?> ObtenerAsync(long id, CancellationToken ct)
    {
        await using var con = fabrica.Crear();
        await con.OpenAsync(ct);
        await using var cmd = new NpgsqlCommand($"select {Columnas} from producto where id = @id", con);
        cmd.Parameters.AddWithValue("id", id);

        await using var rd = await cmd.ExecuteReaderAsync(ct);
        return await rd.ReadAsync(ct) ? Mapear(rd) : null;
    }

    public async Task<long> CrearAsync(Producto p, CancellationToken ct)
    {
        await using var con = fabrica.Crear();
        await con.OpenAsync(ct);
        await using var cmd = new NpgsqlCommand(@"
            insert into producto (categoria_id, nombre, descripcion, precio_centavos, imagen_url, stock)
            values (@cat, @nom, @desc, @precio, @img, @stock)
            returning id", con);
        Cargar(cmd, p);
        return (long)(await cmd.ExecuteScalarAsync(ct))!;
    }

    public async Task<bool> ActualizarAsync(Producto p, CancellationToken ct)
    {
        await using var con = fabrica.Crear();
        await con.OpenAsync(ct);
        await using var cmd = new NpgsqlCommand(@"
            update producto set categoria_id = @cat, nombre = @nom, descripcion = @desc,
                precio_centavos = @precio, imagen_url = @img, stock = @stock
            where id = @id", con);
        Cargar(cmd, p);
        cmd.Parameters.AddWithValue("id", p.Id);
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }

    public async Task<bool> DesactivarAsync(long id, CancellationToken ct)
    {
        await using var con = fabrica.Crear();
        await con.OpenAsync(ct);
        await using var cmd = new NpgsqlCommand("update producto set activo = false where id = @id", con);
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteNonQueryAsync(ct) == 1;
    }

    private static void Cargar(NpgsqlCommand cmd, Producto p)
    {
        cmd.Parameters.AddWithValue("cat", Db(p.CategoriaId));
        cmd.Parameters.AddWithValue("nom", p.Nombre);
        cmd.Parameters.AddWithValue("desc", Db(p.Descripcion));
        cmd.Parameters.AddWithValue("precio", p.PrecioCentavos);
        cmd.Parameters.AddWithValue("img", Db(p.ImagenUrl));
        cmd.Parameters.AddWithValue("stock", Db(p.Stock));
    }
    public async Task<ResultadoEliminar> EliminarAsync(long id, CancellationToken ct)
{
    await using var con = fabrica.Crear();
    await con.OpenAsync(ct);
    await using var cmd = new NpgsqlCommand("delete from producto where id = @id", con);
    cmd.Parameters.AddWithValue("id", id);

    try
    {
        return await cmd.ExecuteNonQueryAsync(ct) == 1
            ? ResultadoEliminar.Eliminado
            : ResultadoEliminar.NoExiste;
    }
    catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
    {
        return ResultadoEliminar.EnUso;
    }
}

    // AddWithValue con null lanza excepción; en SQL el "nulo" se manda como DBNull.
    private static object Db(object? valor) => valor ?? DBNull.Value;

    private static Producto Mapear(NpgsqlDataReader rd) => new(
        rd.GetInt64(0),
        rd.IsDBNull(1) ? null : rd.GetInt64(1),
        rd.GetString(2),
        rd.IsDBNull(3) ? null : rd.GetString(3),
        rd.GetInt32(4),
        rd.IsDBNull(5) ? null : rd.GetString(5),
        rd.IsDBNull(6) ? null : rd.GetInt32(6),
        rd.GetBoolean(7));
}
