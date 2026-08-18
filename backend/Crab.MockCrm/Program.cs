using Crab.MockCrm.Data;
using Crab.MockCrm.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var configuredConnectionString = builder.Configuration.GetConnectionString("MockCrm")
    ?? "Data Source=Data/crab-mock-crm.db";
var dataDirectory = Path.Combine(builder.Environment.ContentRootPath, "Data");
Directory.CreateDirectory(dataDirectory);

var sqliteConnection = new SqliteConnectionStringBuilder(configuredConnectionString)
{
    DataSource = Path.Combine(dataDirectory, "crab-mock-crm.db")
}.ToString();

builder.Services.AddDbContext<MockCrmDbContext>(options => options.UseSqlite(sqliteConnection));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<MockCrmSeeder>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IMockCrmHealthService, MockCrmHealthService>();
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<MockCrmDbContext>();
    await dbContext.Database.MigrateAsync();

    var seeder = scope.ServiceProvider.GetRequiredService<MockCrmSeeder>();
    var timeProvider = scope.ServiceProvider.GetRequiredService<TimeProvider>();
    await seeder.SeedAsync(dbContext, timeProvider);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();

public partial class Program;
