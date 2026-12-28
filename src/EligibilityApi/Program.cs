using EligibilityApi.Data;
using EligibilityApi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// EF Core with the InMemory provider so the sample runs anywhere.
// In production this would be UseSqlServer(connectionString) — see db/ for
// the matching SQL Server schema and stored procedures.
builder.Services.AddDbContext<EligibilityDbContext>(options =>
    options.UseInMemoryDatabase("EligibilityDb"));

builder.Services.AddScoped<EligibilityRulesService>();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();

// Seed fictional sample cases on startup.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EligibilityDbContext>();
    SeedData.Initialize(db);
}

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Exposed so integration tests could use WebApplicationFactory<Program>.
public partial class Program { }
