using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Roadmap.Application;
using Roadmap.Domain;
using Roadmap.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default") ?? "Data Source=roadmap.db";

// Persistence: EF Core for writes, Dapper for hand-tuned reads (parts 2 & 3).
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(connectionString));
builder.Services.AddScoped<IProductRepository, EfProductRepository>();
builder.Services.AddSingleton<IProductReadQueries>(new DapperProductReadQueries(connectionString));
builder.Services.AddScoped<ProductService>();

builder.Services.AddMemoryCache();

// JWT authentication (part 4).
var jwtKey = builder.Configuration["Jwt:Key"] ?? "dev-only-key-change-me-32-characters!";
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = "roadmap-api",
        ValidAudience = "roadmap-clients",
        IssuerSigningKey = signingKey,
        ClockSkew = TimeSpan.FromSeconds(30),
    });
builder.Services.AddAuthorization();

// Observability (part 10): traces + metrics, console exporter for the demo.
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("roadmap-api"))
    .WithTracing(t => t.AddAspNetCoreInstrumentation().AddConsoleExporter())
    .WithMetrics(m => m.AddAspNetCoreInstrumentation());

builder.Services.AddControllers();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    if (!db.Products.Any())
    {
        db.Products.AddRange(
            new Product { Name = "Mechanical keyboard", Price = 89m, Stock = 14 },
            new Product { Name = "4K monitor", Price = 329.99m, Stock = 2 },
            new Product { Name = "USB-C dock", Price = 149.5m, Stock = 0 });
        db.SaveChanges();
    }
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Token endpoint (demo credential check — replace with your user store).
app.MapPost("/auth/token", ([FromBody] TokenRequest request) =>
{
    if (request is not { Username: "demo", Password: "demo123!" })
        return Results.Unauthorized();

    var token = new JwtSecurityToken(
        issuer: "roadmap-api",
        audience: "roadmap-clients",
        claims: [new Claim(ClaimTypes.Name, request.Username), new Claim(ClaimTypes.Role, "manager")],
        expires: DateTime.UtcNow.AddMinutes(30),
        signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

    return Results.Ok(new { access_token = new JwtSecurityTokenHandler().WriteToken(token), expires_in = 1800 });
});

app.Run();

public record TokenRequest(string Username, string Password);
