using Microsoft.EntityFrameworkCore;
using Serilog;
using CatWatcher.Server.Data;
using CatWatcher.Server.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration));

// Add services to the container
builder.Services.AddDbContext<CatWatcherDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<TelegramService>();
builder.Services.AddScoped<StorageService>();

builder.Services.AddControllers();

// Configure Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "CatWatcher API",
        Version = "v1",
        Description = "API for the CatWatcher distributed cat detection system"
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseStaticFiles();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "CatWatcher API v1");
    c.RoutePrefix = string.Empty; // Serve Swagger UI at root
});

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

app.Run();
