using System.Security.Claims;
using System.Text;
using GameServerApi.Middlewares;
using GameServerApi.Models;
using GameServerApi.services;
using GameServerApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// CORS configuration

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigin", builder => builder.WithOrigins("https://csharp.nouvet.fr").AllowAnyHeader().AllowAnyMethod());
});

// Add services to the container.
builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<BDDContext>();
builder.Services.AddScoped<PasswordHasher<User>>();
builder.Services.AddScoped<GameService>();
builder.Services.AddHttpClient();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ClockSkew = TimeSpan.FromMinutes(10), // Temps de tolérance pour la date d'expiration
            ValidateLifetime = true, // Vérifie la date d'expiration
            ValidateIssuerSigningKey = true, // Vérifie la signature
            ValidAudience = "localhost:5000", // Qui peut utiliser le token ici c'est notre API
            ValidIssuer = "localhost:5000", // Qui émet le token ici c'est notre API
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["JWTKey"]
                                       ?? throw new InvalidOperationException("JWTKey is not configured"))
            ),
            RoleClaimType = ClaimTypes.Role // Dans quel claim est stocké le role
        };
    });

builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<InventoryService>();

var app = builder.Build();

app.Logger.LogInformation("Application is starting up...");

app.UseMiddleware<RequestLoggingMiddleware>();

app.UseCors("AllowSpecificOrigin");

app.UseMiddleware<ErrorHandlingMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Logger.LogInformation("Initialization complete");

app.Run();
