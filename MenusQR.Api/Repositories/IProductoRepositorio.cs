public interface IProductoRepositorio
{
    Task<IReadOnlyList<Producto>> ListarAsync(bool soloActivos, CancellationToken ct);
    Task<Producto?> ObtenerAsync(long id, CancellationToken ct);
    Task<long> CrearAsync(Producto p, CancellationToken ct);
    Task<bool> ActualizarAsync(Producto p, CancellationToken ct);
    Task<bool> DesactivarAsync(long id, CancellationToken ct);
    Task<ResultadoEliminar> EliminarAsync(long id, CancellationToken ct);
}
