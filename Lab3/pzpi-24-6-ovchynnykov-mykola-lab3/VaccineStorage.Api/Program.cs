using System.Text;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using VaccineStorage.Api.Data;
using VaccineStorage.Api.Models;
using VaccineStorage.Api.Services;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

builder.Services.AddDbContext<VaccineDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("VaccineDb")));

builder.Services.AddScoped<TemperatureAnalysisService>();
builder.Services.AddHttpClient<GeminiService>();

builder.Services.AddScoped<IPasswordHasher<User>,
    PasswordHasher<User>>();

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException(
        "JWT-ключ не налаштовано.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "VaccineStorage",

            ValidateAudience = true,
            ValidAudience = "VaccineStorageClient",

            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),

            ClockSkew = TimeSpan.Zero
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var id = context.Principal?
                    .FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!int.TryParse(id, out var userId))
                {
                    context.Fail("Некоректний користувач.");
                    return;
                }

                var db = context.HttpContext.RequestServices
                    .GetRequiredService<VaccineDbContext>();

                var user = await db.Users.FindAsync(userId);

                if (user == null || user.IsBlocked ||
                    user.Role != context.Principal?
                        .FindFirst(ClaimTypes.Role)?.Value)
                {
                    context.Fail("Доступ заборонено.");
                }
            }
        };
    });


builder.Services.AddAuthorization();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();

        document.Components.SecuritySchemes ??=
            new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] =
            new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Введіть JWT-токен"
            };

        foreach (var path in document.Paths)
        {
            if (path.Key == "/api/auth/login" ||
                path.Value.Operations is null)
                continue;

            foreach (var operation in path.Value.Operations)
            {
                operation.Value.Security ??= [];

                operation.Value.Security.Add(
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(
                            "Bearer", document)] = []
                    });
            }
        }

        return Task.CompletedTask;
    });
});


var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(o => o.SwaggerEndpoint(
        "/openapi/v1.json", "VaccineStorage API v1"));
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<VaccineDbContext>();

    var hasher = scope.ServiceProvider
        .GetRequiredService<IPasswordHasher<User>>();

    if (!await db.Users.AnyAsync())
    {
        var email = builder.Configuration["Admin:Email"];
        var password = builder.Configuration["Admin:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            password.Length < 12)
        {
            throw new InvalidOperationException(
                "Не налаштовано облікові дані адміністратора.");
        }

        var admin = new User
        {
            Email = email.Trim().ToLowerInvariant(),
            FullName = "Administrator",
            Role = "Admin",
            Locale = "uk-UA",
            TimeZone = "Europe/Kyiv",
            TemperatureUnit = 'C',
            IsBlocked = false,
            CreatedAt = DateTime.UtcNow
        };

        admin.PasswordHash =
            hasher.HashPassword(admin, password);

        db.Users.Add(admin);
        await db.SaveChangesAsync();
    }
}

app.Run();