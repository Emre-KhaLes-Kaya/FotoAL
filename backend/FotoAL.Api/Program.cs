using System.Text;
using FotoAL.Api.Data;
using FotoAL.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var useInMemory = builder.Configuration.GetValue<bool>("UseInMemoryDatabase");
if (useInMemory)
{
    builder.Services.AddDbContext<FotoALDbContext>(opt => opt.UseInMemoryDatabase("FotoALDevDb"));
}
else
{
    var connStr = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? "Server=localhost,1433;Database=FotoALDb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True;";
    builder.Services.AddDbContext<FotoALDbContext>(opt => opt.UseSqlServer(connStr));
}

var jwtKey = builder.Configuration["Jwt:Key"] ?? "FotoAL_Dev_Fallback_Secret_Key_32_Chars_Minimum!";
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "FotoAL",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "FotoALUsers",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddSingleton<IStorageService, LocalPrivateStorageService>();
builder.Services.AddScoped<IMockNotificationService, MockNotificationService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FotoALDbContext>();
    if (db.Database.IsInMemory())
    {
        await db.Database.EnsureCreatedAsync();
        await DbSeeder.SeedAsync(db);
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestampUtc = DateTime.UtcNow }));
app.MapControllers();

app.Run();

public partial class Program { }
