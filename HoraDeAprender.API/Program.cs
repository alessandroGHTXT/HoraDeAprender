using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using HoraDeAprender.API.Data;

var builder = WebApplication.CreateBuilder(args);

// Configurar PostgreSQL (Npgsql)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? builder.Configuration["DATABASE_URL"]
    ?? throw new InvalidOperationException("Connection string do PostgreSQL não configurada.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

// 1. REGISTAR SERVIÇO DE CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Configurar Swagger com Suporte a JWT Bearer
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "HoraDeAprender.API", Version = "v1" });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            new string[] {}
        }
    });
});

// Configurar Autenticação JWT
var jwtKey = builder.Configuration["Jwt:Key"] ?? "SuperSecretKeyForHoraDeAprenderJwtAuthentication2026!";
var key = Encoding.ASCII.GetBytes(jwtKey);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ValidateIssuer = false,
        ValidateAudience = false
    };
});

var app = builder.Build();

// Criar tabelas no PostgreSQL automaticamente no arranque caso ainda não existam
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

// Servir index.html e arquivos estáticos da pasta wwwroot na raiz (/)
app.UseDefaultFiles();
app.UseStaticFiles();

// PROTEÇÃO DO SWAGGER POR CHAVE SECRETA
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/swagger"))
    {
        var chaveEsperada = builder.Configuration["SwaggerSettings:ChaveAcesso"];

        if (string.IsNullOrWhiteSpace(chaveEsperada))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var chaveNaUrl = context.Request.Query["chave"].FirstOrDefault();
        var chaveNoCookie = context.Request.Cookies["SwaggerAuthKey"];

        if (chaveNaUrl == chaveEsperada)
        {
            context.Response.Cookies.Append("SwaggerAuthKey", chaveEsperada, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.UtcNow.AddHours(8)
            });
        }
        else if (chaveNoCookie != chaveEsperada)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
    }

    await next();
});

// ATIVAR SEMPRE O SWAGGER (agora acessível em /swagger com chave)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "HoraDeAprender.API v1");
    c.RoutePrefix = "swagger";
});

// 2. ATIVAR MIDDLEWARE DE CORS (Deve vir ANTES de Authentication e Authorization)
app.UseCors("AllowAll");

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();