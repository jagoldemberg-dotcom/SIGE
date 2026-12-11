using Sige.EspaciosComunes.Repositories;
using Sige.EspaciosComunes.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Singleton para mantener los datos en memoria entre peticiones
builder.Services.AddScoped<IEspacioComunRepository, OracleEspacioComunRepository>();
builder.Services.AddScoped<IEspacioComunService, EspacioComunService>();

builder.Services.AddHttpClient();
var app = builder.Build();
app.Use(async (context,next) => {
 try { await next(); }
 catch (Oracle.ManagedDataAccess.Client.OracleException ex) when (ex.Number is 1 or 2291 or 2292 or 2290) { if(!context.Response.HasStarted){context.Response.StatusCode=409; await context.Response.WriteAsJsonAsync(new {error="Conflicto de datos o referencia inválida"});} }
 catch (InvalidOperationException ex) { if(!context.Response.HasStarted){context.Response.StatusCode=409; await context.Response.WriteAsJsonAsync(new {error=ex.Message});} }
});
app.MapGet("/health",async()=>{await using var db=await Db.Open();return Results.Ok(new {status="UP"});});

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.Run();