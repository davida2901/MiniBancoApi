using Microsoft.EntityFrameworkCore;
using MiniBancoApi.Data;
using MiniBancoApi.Middlewares;
using MiniBancoApi.Models;
using MiniBancoApi.Models.DTOs;
using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<BancoDbContext>(opt => opt.UseSqlite("data source=banco.db"));

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "MiniBanco API",
        Version = "v1"
    });

    // API Key header
    c.AddSecurityDefinition("ApiKey", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "Introduce la clave de API en el formato: X-Api-Key: {tu_api_key}",
        Name = "X-Api-Key",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "ApiKeyScheme"
    });

    // Idempotency-Key header
    c.AddSecurityDefinition("IdempotencyKey", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "Header para idempotencia",
        Name = "Idempotency-Key",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "IdempotencyKeyScheme"
    });

    // Requisitos de seguridad (ambos headers)
    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "ApiKey"
                }
            },
            new string[] { }
        },
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "IdempotencyKey"
                }
            },
            new string[] { }
        }
    });
});


builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();



// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseMiddleware<ApiKeyMiddleware>();
app.UseMiddleware<IdempotenciaMiddleware>();
app.UseHttpsRedirection();


//COMIENZO DE LOS MINIMAL API

//Solo la puse para ayudarme y poder obtener las cuentas mas rapido para hacer las pruebas.
app.MapGet("/cuentas", async (BancoDbContext db) =>
{
    var cuentas = await db.Cuentas.ToListAsync();
    return Results.Ok(cuentas);
});

var monedasValidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    "USD", "EUR", "DOP", "COP", "MXN", "GBP", "JPY" // etc
};

app.MapPost("/cuentas", async (BancoDbContext db, CuentaCreateDTO cuentaCreate) =>
{
    if (string.IsNullOrWhiteSpace(cuentaCreate.Titular) || string.IsNullOrWhiteSpace(cuentaCreate.Moneda))
    {
        return Results.BadRequest(new { codigo = "CUENTA_INVALIDA", mensaje = "La cuenta debe tener titular y moneda" });
    }

    if (!monedasValidas.Contains(cuentaCreate.Moneda))
    {
        return Results.BadRequest(new { codigo = "MONEDA_INVALIDA", mensaje = "Moneda no válida, debe ser código ISO 4217" });
    }

    var cuenta = new Cuenta
    {
        Id = Guid.NewGuid(),
        Titular = cuentaCreate.Titular,
        Moneda = cuentaCreate.Moneda.ToUpperInvariant(),
        Saldo = cuentaCreate.Saldo,
        FechaCreacion = DateTime.UtcNow
    };

    db.Cuentas.Add(cuenta);
    await db.SaveChangesAsync();

    return Results.Created($"/cuentas/{cuenta.Id}", cuenta);
});

app.MapGet("/cuentas/{id}", async (BancoDbContext db, Guid id) =>
{
    var cuenta = await db.Cuentas
        .Include(c => c.Transacciones.OrderByDescending(m => m.Fecha))
        .FirstOrDefaultAsync(c => c.Id == id);

    if (cuenta is null)
        return Results.NotFound(new { codigo = "NO_ENCONTRADA", mensaje = "Cuenta no existe" });

    return Results.Ok(cuenta);
});



var idempotencyStore = new ConcurrentDictionary<string, object>();

app.MapPost("/cuentas/{id}/depositos", async (BancoDbContext db, HttpRequest req, Guid id, Transaccion transaccion) =>
{
    if (!req.Headers.TryGetValue("Idempotency-Key", out var key))
        key = "";

    if (!string.IsNullOrEmpty(key) && idempotencyStore.TryGetValue(key, out var cachedResult))
    {
        return Results.Ok(cachedResult);
    }

    var cuenta = await db.Cuentas.FindAsync(id);
    if (cuenta == null) return Results.NotFound(new { codigo = "NO_ENCONTRADA", mensaje = "Cuenta no existe" });

    if (transaccion.Monto <= 0) return Results.BadRequest(new { codigo = "MONTO_INVALIDO", mensaje = "Monto debe ser > 0" });

    cuenta.Saldo += transaccion.Monto;
    var movimiento = new Transaccion
    {
        CuentaId = id,
        Tipo = "DEPOSITO",
        Monto = transaccion.Monto,
        Descripcion = transaccion.Descripcion,
        Fecha = DateTime.UtcNow
    };
    db.Transacciones.Add(movimiento);

    await db.SaveChangesAsync();

    var result = new { cuenta, movimiento };

    if (!string.IsNullOrEmpty(key))
        idempotencyStore[key] = result;

    return Results.Ok(result);
});

app.MapPost("/cuentas/{id}/retiros", async (BancoDbContext db, HttpRequest req, Guid id, Transaccion transaccion) =>
{
    if (!req.Headers.TryGetValue("Idempotency-Key", out var key))
        key = "";

    if (!string.IsNullOrEmpty(key) && idempotencyStore.TryGetValue(key, out var cachedResult))
    {
        return Results.Ok(cachedResult);
    }

    var cuenta = await db.Cuentas.FindAsync(id);
    if (cuenta == null) return Results.NotFound(new { codigo = "NO_ENCONTRADA", mensaje = "Cuenta no existe" });

    if (transaccion.Monto <= 0) return Results.BadRequest(new { codigo = "MONTO_INVALIDO", mensaje = "Monto debe ser > 0" });
    if (cuenta.Saldo < transaccion.Monto) return Results.Conflict(new { codigo = "SALDO_INSUFICIENTE", mensaje = "Saldo insuficiente" });

    cuenta.Saldo -= transaccion.Monto;
    var movimiento = new Transaccion
    {
        CuentaId = id,
        Tipo = "RETIRO",
        Monto = transaccion.Monto,
        Descripcion = transaccion.Descripcion,
        Fecha = DateTime.UtcNow
    };
    db.Transacciones.Add(movimiento);

    await db.SaveChangesAsync();

    var result = new { cuenta, movimiento };

    if (!string.IsNullOrEmpty(key))
        idempotencyStore[key] = result;

    return Results.Ok(result);
});

app.MapPost("/transferencias", async (BancoDbContext db, HttpRequest req, TransferenciaDTO dto) =>
{
    if (!req.Headers.TryGetValue("Idempotency-Key", out var key))
        key = "";

    if (!string.IsNullOrEmpty(key) && idempotencyStore.TryGetValue(key, out var cachedResult))
    {
        return Results.Ok(cachedResult);
    }

    var origen = await db.Cuentas.FindAsync(dto.OrigenId);
    var destino = await db.Cuentas.FindAsync(dto.DestinoId);

    if (origen == null || destino == null)
        return Results.NotFound(new { codigo = "NO_ENCONTRADA", mensaje = "Cuenta origen o destino no existe" });

    if (dto.OrigenId == dto.DestinoId)
        return Results.UnprocessableEntity(new { codigo = "CUENTAS_IGUALES", mensaje = "La cuenta origen y destino deben ser distintas" });

    if (origen.Moneda != destino.Moneda)
        return Results.UnprocessableEntity(new { codigo = "MONEDA_DISTINTA", mensaje = "Las monedas deben coincidir" });

    if (dto.Monto <= 0)
        return Results.BadRequest(new { codigo = "MONTO_INVALIDO", mensaje = "Monto debe ser > 0" });

    if (origen.Saldo < dto.Monto)
        return Results.Conflict(new { codigo = "SALDO_INSUFICIENTE", mensaje = "Saldo insuficiente" });

    using var tx = await db.Database.BeginTransactionAsync();

    try
    {
        origen.Saldo -= dto.Monto;
        destino.Saldo += dto.Monto;

        var movSalida = new Transaccion
        {
            CuentaId = dto.OrigenId,
            Tipo = "TRANSFERENCIA_SALIENTE",
            Monto = dto.Monto,
            Descripcion = dto.Descripcion,
            Fecha = DateTime.UtcNow
        };
        var movEntrada = new Transaccion
        {
            CuentaId = dto.DestinoId,
            Tipo = "TRANSFERENCIA_ENTRANTE",
            Monto = dto.Monto,
            Descripcion = dto.Descripcion,
            Fecha = DateTime.UtcNow
        };

        db.Transacciones.Add(movSalida);
        db.Transacciones.Add(movEntrada);

        await db.SaveChangesAsync();
        await tx.CommitAsync();

        var result = new { origen, destino };

        if (!string.IsNullOrEmpty(key))
            idempotencyStore[key] = result;

        return Results.Ok(result);
    }
    catch
    {
        await tx.RollbackAsync();
        throw;
    }
});



app.MapGet("/cuentas/{id}/movimientos", async (BancoDbContext db, Guid id, int pagina = 1, int tamanio = 10) =>
{
    var query = db.Transacciones.Where(m => m.CuentaId == id)
        .OrderByDescending(m => m.Fecha)
        .Skip((pagina - 1) * tamanio)
        .Take(tamanio);
    return Results.Ok(await query.ToListAsync());
});


app.Run();
