using System.ComponentModel.DataAnnotations;

public sealed record ProductoRequest
{
    [Required, StringLength(100)] public string Nombre { get; init; } = "";
    [StringLength(500)] public string? Descripcion { get; init; }
    [Range(0, int.MaxValue)] public int PrecioCentavos { get; init; }
    public long? CategoriaId { get; init; }
    [Url] public string? ImagenUrl { get; init; }
    [Range(0, int.MaxValue)] public int? Stock { get; init; }
}
