using TerraNova.Api.Models;
using TerraNova.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Configuracion propia de cada PC (cadena de conexion, correo). Este archivo NO se sube a GitHub:
// cada compañero crea el suyo copiando appsettings.Local.example.json
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
// Las variables de entorno (las del hosting) mandan sobre appsettings.Local.json
builder.Configuration.AddEnvironmentVariables();

// Add services to the container.

builder.Services.AddControllers(options =>
    {
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
        // Cuentas suspendidas: se corta el acceso aunque el token siga vigente
        options.Filters.Add<UsuarioActivoFiltro>();
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.SuppressModelStateInvalidFilter = true;
    });
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(opciones =>
{
    // Boton "Authorize" en Swagger para probar la API con el token del Login
    opciones.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.OpenApiSecurityScheme
    {
        Type = Microsoft.OpenApi.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Pegue el token que devuelve POST /api/Usuario/Login"
    });
    opciones.AddSecurityRequirement(documento => new Microsoft.OpenApi.OpenApiSecurityRequirement
    {
        [new Microsoft.OpenApi.OpenApiSecuritySchemeReference("Bearer", documento)] = new List<string>()
    });
});

builder.Services.AddDbContext<TerraNovaDbContext>(opciones =>
    opciones.UseSqlServer(builder.Configuration.GetConnectionString("CadenaSql")));

builder.Services.AddTransient<ServicioEmail>();
builder.Services.AddSingleton<ServicioImagenes>();
builder.Services.AddScoped<ServicioPlanes>();
builder.Services.AddSingleton<ServicioDocumentos>();
builder.Services.AddScoped<ServicioVerificacion>();

// ===== Seguridad: autenticacion con token JWT =====
builder.Services.AddSingleton<ServicioToken>();
builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();
// La validacion usa la misma clave con la que ServicioToken firma los tokens
builder.Services.AddOptions<Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerOptions>(
        Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerDefaults.AuthenticationScheme)
    .Configure<ServicioToken>((opciones, tokens) =>
    {
        opciones.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = ServicioToken.Emisor,
            ValidateAudience = true,
            ValidAudience = ServicioToken.Emisor,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = tokens.Clave,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();

// CORS solo para el frontend propio + limite anti-spam del formulario publico (Services/Seguridad.cs)
builder.Services.AgregarSeguridadPublica(builder.Configuration);

var app = builder.Build();

// Primera ejecucion en una PC nueva: crea la base de datos con BaseDatos/ScriptCompleto.sql
try
{
    // Con la demo publica tambien se completa en cada inicio (es idempotente): si un inicio anterior
    // creo las tablas pero fallo antes de cargar los datos, este lo termina.
    if (InicializadorBaseDatos.Ejecutar(builder.Configuration.GetConnectionString("CadenaSql"), app.Logger)
        || Demo.Habilitada(app.Configuration))
    {
        // Base recien creada: se llena con datos de demostracion (agentes, propiedades con foto, ventas, visitas)
        using var Alcance = app.Services.CreateScope();
        var Resumen = GeneradorDemo.Generar(Alcance.ServiceProvider.GetRequiredService<TerraNovaDbContext>(), CompletarFotos: true);
        app.Logger.LogWarning("Datos de demostración: {Resumen}", Resumen);
    }
    if (Demo.Habilitada(app.Configuration))
    {
        // Demo publica: anunciantes, planes, documentos y consultas del marketplace (idempotente)
        using var Alcance = app.Services.CreateScope();
        var Servicios = Alcance.ServiceProvider;
        if (await Demo.GenerarMarketplace(Servicios.GetRequiredService<TerraNovaDbContext>(), Servicios.GetRequiredService<ServicioDocumentos>()))
            app.Logger.LogWarning("Datos del marketplace para la demo pública generados.");
        if (await Demo.GenerarMasAnunciantes(Servicios.GetRequiredService<TerraNovaDbContext>(), Servicios.GetRequiredService<ServicioDocumentos>()))
            app.Logger.LogWarning("Segunda tanda de anunciantes de la demo generada.");
    }
}
catch (Exception ex)
{
    app.Logger.LogError("No se pudo conectar/crear la base de datos: {Error}. " +
        "Revise la cadena 'CadenaSql' en appsettings.Local.json (ver README.md).", ex.Message);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(Seguridad.PoliticaCors);

// Sirve las imagenes subidas: http://<api>/imagenes/trabajadores/xxx.jpg
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UsarGuardiaDemo();
app.UseRateLimiter();

app.MapControllers();

app.Run();
