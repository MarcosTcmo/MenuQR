using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/productos")]
public sealed class ProductosController(IProductoRepositorio repo) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Producto>>> Listar(CancellationToken ct)
        => Ok(await repo.ListarAsync(soloActivos: true, ct));

    [HttpGet("{id:long}")]
    public async Task<ActionResult<Producto>> Obtener(long id, CancellationToken ct)
    {
        var p = await repo.ObtenerAsync(id, ct);
        return p is null ? NotFound() : Ok(p);
    }

    [HttpPost]
    public async Task<ActionResult<Producto>> Crear(ProductoRequest req, CancellationToken ct)
    {
        var nuevo = Convertir(0, req, activo: true);
        var id = await repo.CrearAsync(nuevo, ct);
        return CreatedAtAction(nameof(Obtener), new { id }, nuevo with { Id = id });
    }

    [HttpPut("{id:long}")]
    public async Task<IActionResult> Actualizar(long id, ProductoRequest req, CancellationToken ct)
        => await repo.ActualizarAsync(Convertir(id, req, activo: true), ct) ? NoContent() : NotFound();

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Desactivar(long id, CancellationToken ct)
        => await repo.DesactivarAsync(id, ct) ? NoContent() : NotFound();

    private static Producto Convertir(long id, ProductoRequest r, bool activo) => new(
        id, r.CategoriaId, r.Nombre, r.Descripcion, r.PrecioCentavos, r.ImagenUrl, r.Stock, activo);
}
