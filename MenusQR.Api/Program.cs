var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton<IConexionFactory, ConexionFactory>();
builder.Services.AddScoped<IProductoRepositorio, ProductoRepositorio>();

var app = builder.Build();

app.MapControllers();
app.Run();
