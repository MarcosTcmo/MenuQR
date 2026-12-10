public sealed record Producto(
    long Id,
    long? CategoriaId,
    string Nombre,
    string? Descripcion,
    int PrecioCentavos,
    string? ImagenUrl,
    int? Stock,
    bool Activo);
