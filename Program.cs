using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CoachTrack.Api.Data;
using CoachTrack.Api.Dtos;
using CoachTrack.Api.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// 1. Base de datos PostgreSQL (connection string viene de User Secrets o variables de entorno en Render)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Falta ConnectionStrings:DefaultConnection.");

builder.Services.AddDbContext<CoachTrackContext>(opt =>
    opt.UseNpgsql(connectionString)); // CONFIGURA EL CONTEXT PARA USAR POSTGRESQL (NPGSQL)

// 2. Autenticación JWT
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Falta Jwt:Key.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    }); // CONFIGURA EL JWT CON LA CLAVE SECRETA (EN User Secrets O VARIABLES DE ENTORNO)

// 3. Autorización por roles
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("SoloCoach", p => p.RequireRole("Coach"));

var app = builder.Build();

// Aplicar migraciones y sembrar datos iniciales automáticamente al arrancar
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CoachTrackContext>();
    db.Database.Migrate();
    DbInitializer.Sembrar(db);
}

app.UseAuthentication();
app.UseAuthorization(); // HACE QUE LOS ENDPOINTS RESPETEN LA AUTORIZACIÓN (ROLES Y CLAIMS)

// ================= HELPERS =================

int ObtenerUsuarioId(ClaimsPrincipal user)
{
    var valor = user.FindFirstValue(ClaimTypes.NameIdentifier);
    return int.TryParse(valor, out var id) ? id : 0;
} // OBTIENE EL ID DEL USUARIO DESDE EL CLAIM DEL TOKEN

string GenerarToken(Usuario usuario)
{
    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
        new Claim(ClaimTypes.Name, usuario.Nombre),
        new Claim(ClaimTypes.Email, usuario.Email),
        new Claim(ClaimTypes.Role, usuario.Rol)
    };

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        claims: claims,
        expires: DateTime.UtcNow.AddDays(7),
        signingCredentials: creds);

    return new JwtSecurityTokenHandler().WriteToken(token);
} // GENERA UN TOKEN JWT PARA EL USUARIO (VÁLIDO 7 DÍAS)

static EjercicioDto MapearEjercicio(Ejercicio e) => new(
    e.Id, e.RutinaId, e.Nombre, e.Series, e.Repeticiones,
    e.PesoKg, e.Estado, e.ModificadoEnUtc); // MAPEA UN EJERCICIO A SU DTO (PARA RESPUESTA JSON)

static RutinaDto MapearRutina(Rutina r) => new(
    r.Id, r.CoachId, r.ClienteId, r.Cliente?.Nombre ?? string.Empty,
    r.Titulo, r.Objetivo, r.Estado, r.ModificadoEnUtc,
    r.Ejercicios.OrderBy(e => e.Id).Select(MapearEjercicio).ToList()); // MAPEA UNA RUTINA A SU DTO (PARA RESPUESTA JSON)

// ================= ENDPOINTS =================

// Health check rápido (útil para despertar Render)
app.MapGet("/", () => Results.Ok(new { api = "CoachTrack.Api", estado = "OK", utc = DateTime.UtcNow })); // ENDPOINT PÚBLICO PARA CHEQUEO DE SALUD (NO REQUIERE AUTENTICACIÓN)

// AUTH: Login (único endpoint público junto con "/")
app.MapPost("/api/auth/login", async (LoginRequest req, CoachTrackContext db) =>
{
    var emailNormalizado = req.Email.Trim().ToLowerInvariant();
    var usuario = await db.Usuarios.FirstOrDefaultAsync(u =>
        u.Activo && u.Email.ToLower() == emailNormalizado);

    if (usuario is null || !BCrypt.Net.BCrypt.Verify(req.Password, usuario.PasswordHash))
        return Results.Unauthorized();

    var token = GenerarToken(usuario);
    return Results.Ok(new LoginResponse(token, usuario.Id, usuario.Nombre, usuario.Email, usuario.Rol));
}); // ENDPOINT PÚBLICO PARA LOGIN (DEVUELVE TOKEN JWT SI EL EMAIL Y PASSWORD SON CORRECTOS)

// CLIENTES: Solo Coach (403 si lo llama un Cliente)
app.MapGet("/api/clientes", async (CoachTrackContext db) =>
{
    var clientes = await db.Usuarios
        .Where(u => u.Activo && u.Rol == "Cliente")
        .OrderBy(u => u.Nombre)
        .Select(u => new ClienteDto(u.Id, u.Nombre, u.Email))
        .ToListAsync();

    return Results.Ok(clientes);
}).RequireAuthorization("SoloCoach"); // ENDPOINT PARA OBTENER LA LISTA DE CLIENTES (SOLO PARA COACH, NO PARA CLIENTES)

// RUTINAS: Coach ve todas; Cliente ve solo las suyas (identidad del token)
app.MapGet("/api/rutinas", async (ClaimsPrincipal user, CoachTrackContext db) =>
{
    var usuarioId = ObtenerUsuarioId(user);
    var esCoach = user.IsInRole("Coach");

    IQueryable<Rutina> query = db.Rutinas
        .Include(r => r.Cliente)
        .Include(r => r.Ejercicios);

    if (!esCoach)
        query = query.Where(r => r.ClienteId == usuarioId);

    var rutinas = await query
        .OrderByDescending(r => r.ModificadoEnUtc)
        .ToListAsync();

    return Results.Ok(rutinas.Select(MapearRutina));
}).RequireAuthorization(); // ENDPOINT PARA OBTENER LA LISTA DE RUTINAS (COACH VE TODAS, CLIENTE SOLO LAS SUYAS)

// RUTINA DETALLE: 404 si un Cliente pide la rutina de otro
app.MapGet("/api/rutinas/{id:int}", async (int id, ClaimsPrincipal user, CoachTrackContext db) =>
{
    var usuarioId = ObtenerUsuarioId(user);
    var esCoach = user.IsInRole("Coach");

    var rutina = await db.Rutinas
        .Include(r => r.Cliente)
        .Include(r => r.Ejercicios)
        .FirstOrDefaultAsync(r => r.Id == id);

    if (rutina is null)
        return Results.NotFound();

    if (!esCoach && rutina.ClienteId != usuarioId)
        return Results.NotFound();

    return Results.Ok(MapearRutina(rutina));
}).RequireAuthorization(); // ENDPOINT PARA OBTENER EL DETALLE DE UNA RUTINA (COACH VE TODAS, CLIENTE SOLO LA SUYA)

// CREAR RUTINA: Solo Coach
app.MapPost("/api/rutinas", async (RutinaCrearDto dto, ClaimsPrincipal user, CoachTrackContext db) =>
{
    var cliente = await db.Usuarios.FirstOrDefaultAsync(u =>
        u.Id == dto.ClienteId && u.Rol == "Cliente" && u.Activo);

    if (cliente is null)
        return Results.BadRequest(new { mensaje = "El cliente indicado no existe." });

    var rutina = new Rutina
    {
        CoachId = ObtenerUsuarioId(user),
        ClienteId = dto.ClienteId,
        Titulo = dto.Titulo.Trim(),
        Objetivo = dto.Objetivo.Trim(),
        Estado = EstadoRutina.Activa,
        ModificadoEnUtc = DateTime.UtcNow,
        Cliente = cliente
    };

    db.Rutinas.Add(rutina);
    await db.SaveChangesAsync();

    return Results.Created($"/api/rutinas/{rutina.Id}", MapearRutina(rutina));
}).RequireAuthorization("SoloCoach"); // ENDPOINT PARA CREAR UNA NUEVA RUTINA (SOLO PARA COACH, NO PARA CLIENTES)

// EDITAR RUTINA: Solo Coach (bloqueada si la rutina ya fue completada o cancelada)
app.MapPut("/api/rutinas/{id:int}", async (int id, RutinaEditarDto dto, CoachTrackContext db) =>
{
    var rutina = await db.Rutinas
        .Include(r => r.Cliente)
        .Include(r => r.Ejercicios)
        .FirstOrDefaultAsync(r => r.Id == id);

    if (rutina is null)
        return Results.NotFound();

    if (!ReglasDominio.RutinaEstaAbierta(rutina.Estado))
        return Results.Conflict(new { mensaje = "No se puede modificar una rutina que ya fue completada o cancelada." });

    rutina.Titulo = dto.Titulo.Trim();
    rutina.Objetivo = dto.Objetivo.Trim();
    rutina.Estado = dto.Estado;
    rutina.ModificadoEnUtc = DateTime.UtcNow;

    await db.SaveChangesAsync();
    return Results.Ok(MapearRutina(rutina));
}).RequireAuthorization("SoloCoach"); // ENDPOINT PARA EDITAR UNA RUTINA EXISTENTE (SOLO PARA COACH, NO PARA CLIENTES)

// ELIMINAR RUTINA: Solo Coach
app.MapDelete("/api/rutinas/{id:int}", async (int id, CoachTrackContext db) =>
{
    var rutina = await db.Rutinas.FindAsync(id);
    if (rutina is null)
        return Results.NotFound();

    db.Rutinas.Remove(rutina);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization("SoloCoach"); // ENDPOINT PARA ELIMINAR UNA RUTINA EXISTENTE (SOLO PARA COACH, NO PARA CLIENTES)

// AGREGAR EJERCICIO A RUTINA: Solo Coach (bloqueado en rutinas cerradas y valida peso/series/reps)
app.MapPost("/api/rutinas/{rutinaId:int}/ejercicios", async (int rutinaId, EjercicioCrearDto dto, CoachTrackContext db) =>
{
    var rutina = await db.Rutinas.FindAsync(rutinaId);
    if (rutina is null)
        return Results.NotFound();

    if (!ReglasDominio.RutinaEstaAbierta(rutina.Estado))
        return Results.Conflict(new { mensaje = "No se pueden agregar ejercicios a una rutina que ya fue completada o cancelada." });

    if (!ReglasDominio.EsPesoValido(dto.PesoKg))
        return Results.BadRequest(new { mensaje = $"El peso debe estar entre {ReglasDominio.PesoMinimoKg} y {ReglasDominio.PesoMaximoKg} kg." });

    if (!ReglasDominio.EsCantidadPositiva(dto.Series) || !ReglasDominio.EsCantidadPositiva(dto.Repeticiones))
        return Results.BadRequest(new { mensaje = "Las series y repeticiones deben ser mayores a 0." });

    var ejercicio = new Ejercicio
    {
        RutinaId = rutinaId,
        Nombre = dto.Nombre.Trim(),
        Series = dto.Series,
        Repeticiones = dto.Repeticiones,
        PesoKg = dto.PesoKg,
        Estado = EstadoEjercicio.Pendiente,
        ModificadoEnUtc = DateTime.UtcNow
    };

    rutina.ModificadoEnUtc = DateTime.UtcNow;
    db.Ejercicios.Add(ejercicio);
    await db.SaveChangesAsync();

    return Results.Created($"/api/ejercicios/{ejercicio.Id}", MapearEjercicio(ejercicio));
}).RequireAuthorization("SoloCoach");

// EDITAR EJERCICIO: Coach edita todo; Cliente solo estado y pesoKg (solo si la rutina está abierta y es suya)
app.MapPut("/api/ejercicios/{id:int}", async (int id, EjercicioEditarDto dto, ClaimsPrincipal user, CoachTrackContext db) =>
{
    var ejercicio = await db.Ejercicios.FindAsync(id);
    if (ejercicio is null)
        return Results.NotFound();

    var rutina = await db.Rutinas.FindAsync(ejercicio.RutinaId);
    if (rutina is null)
        return Results.NotFound();

    var esCoach = user.IsInRole("Coach");
    var usuarioId = ObtenerUsuarioId(user);

    if (!esCoach && rutina.ClienteId != usuarioId)
        return Results.NotFound();

    // Bloquea interacción si la rutina ya fue completada o cancelada
    if (!ReglasDominio.RutinaEstaAbierta(rutina.Estado))
        return Results.Conflict(new { mensaje = "No se puede interactuar con una rutina que ya fue completada o cancelada." });

    if (dto.PesoKg.HasValue && !ReglasDominio.EsPesoValido(dto.PesoKg.Value))
        return Results.BadRequest(new { mensaje = $"El peso debe estar entre {ReglasDominio.PesoMinimoKg} y {ReglasDominio.PesoMaximoKg} kg." });

    if (!ReglasDominio.PuedeCambiarEstado(ejercicio.Estado, dto.Estado))
    {
        return Results.Conflict(new
        {
            mensaje = $"Transición inválida: no se puede pasar de {ejercicio.Estado} a {dto.Estado}."
        });
    }

    if (esCoach)
    {
        if (dto.Series.HasValue && !ReglasDominio.EsCantidadPositiva(dto.Series.Value))
            return Results.BadRequest(new { mensaje = "Las series deben ser mayores a 0." });

        if (dto.Repeticiones.HasValue && !ReglasDominio.EsCantidadPositiva(dto.Repeticiones.Value))
            return Results.BadRequest(new { mensaje = "Las repeticiones deben ser mayores a 0." });

        if (!string.IsNullOrWhiteSpace(dto.Nombre)) ejercicio.Nombre = dto.Nombre.Trim();
        if (dto.Series.HasValue) ejercicio.Series = dto.Series.Value;
        if (dto.Repeticiones.HasValue) ejercicio.Repeticiones = dto.Repeticiones.Value;
    }

    if (dto.PesoKg.HasValue) ejercicio.PesoKg = dto.PesoKg.Value;
    ejercicio.Estado = dto.Estado;
    ejercicio.ModificadoEnUtc = DateTime.UtcNow;
    rutina.ModificadoEnUtc = DateTime.UtcNow;

    await db.SaveChangesAsync();
    return Results.Ok(MapearEjercicio(ejercicio));
}).RequireAuthorization(); // ENDPOINT PARA EDITAR UN EJERCICIO EXISTENTE (COACH PUEDE EDITAR TODO, CLIENTE SOLO ESTADO Y PESO, Y SOLO DE SUS RUTINAS)

// ELIMINAR EJERCICIO: Solo Coach (bloqueado si la rutina ya está cerrada)
app.MapDelete("/api/ejercicios/{id:int}", async (int id, CoachTrackContext db) =>
{
    var ejercicio = await db.Ejercicios.FindAsync(id);
    if (ejercicio is null)
        return Results.NotFound();

    var rutina = await db.Rutinas.FindAsync(ejercicio.RutinaId);
    if (rutina is not null && !ReglasDominio.RutinaEstaAbierta(rutina.Estado))
        return Results.Conflict(new { mensaje = "No se pueden eliminar ejercicios de una rutina que ya fue completada o cancelada." });

    db.Ejercicios.Remove(ejercicio);
    await db.SaveChangesAsync();
    return Results.NoContent();
}).RequireAuthorization("SoloCoach"); // ENDPOINT PARA ELIMINAR UN EJERCICIO EXISTENTE (SOLO PARA COACH, NO PARA CLIENTES)

app.Run(); // INICIA EL SERVIDOR WEB (Kestrel) Y ESCUCHA PETICIONES HTTP