using System.Reflection;
using Acme.Products.Data;
using Acme.Products.Features.Products;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ----- Configuration -----
builder.Configuration.AddEnvironmentVariables();

// Serilog
Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .Enrich.WithProcessId()
    .Enrich.WithThreadId()
    .Enrich.WithEnvironmentName()
    .MinimumLevel.Information()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// Kestrel port default (overridable by ASPNETCORE_URLS)
builder.WebHost.UseUrls(builder.Configuration["ASPNETCORE_URLS"] ?? "http://+:8080");

// DbContext
var conn = builder.Configuration.GetConnectionString("Default") ??
           "Host=localhost;Port=5432;Database=products;Username=postgres;Password=postgres";

builder.Services.AddDbContext<AppDbContext>(opt =>
{
    opt.UseNpgsql(conn, npg => npg.EnableRetryOnFailure());
});

// Messaging (MassTransit + RabbitMQ) - optional
var messagingEnabled = builder.Configuration.GetValue("Messaging:Enabled", false);
if (messagingEnabled)
{
    builder.Services.AddMassTransit(x =>
    {
        x.SetKebabCaseEndpointNameFormatter();
        x.AddConsumers(Assembly.GetExecutingAssembly());

        string rabbitMqHost = builder.Configuration.GetValue<string>("RabbitMq:Host") ?? "localhost";
        // write log to console for RabbitMQ host
        Log.Information("Using RabbitMQ host: {RabbitMqHost}", rabbitMqHost);

        x.UsingRabbitMq((ctx, cfg) =>
        {
            cfg.Host(builder.Configuration.GetValue<string>("RabbitMq:Host") ?? "localhost",
                h =>
                {
                    h.Username(builder.Configuration.GetValue<string>("RabbitMq:Username") ?? "guest");
                    h.Password(builder.Configuration.GetValue<string>("RabbitMq:Password") ?? "guest");
                });
            cfg.ConfigureEndpoints(ctx);
        });
    });
}

// OpenTelemetry
var serviceName = "Acme.Products";
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService(serviceName))
    .WithTracing(tracer => tracer
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddEntityFrameworkCoreInstrumentation()
        .AddOtlpExporter())
    .WithMetrics(meter => meter
        .AddAspNetCoreInstrumentation()
        .AddRuntimeInstrumentation()
        .AddHttpClientInstrumentation()
        .AddOtlpExporter());

// Health checks
builder.Services.AddHealthChecks()
    .AddNpgSql(conn, name: "postgres");

// Swagger (dev convenience)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register feature services (Handlers, Validators, etc.)
builder.Services.AddScoped<CreateProduct.Handler>();
builder.Services.AddScoped<UpdateProduct.Handler>();
builder.Services.AddScoped<DeleteProduct.Handler>();
builder.Services.AddScoped<GetProductById.Handler>();
builder.Services.AddScoped<ListProducts.Handler>();

var app = builder.Build();

// Auto-migrate on startup (optional, can be gated/removed for prod control)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    Log.Information("Applying migrations to database...");
    db.Database.Migrate();
}

// Swagger in Dev
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Routing
app.MapGet("/", () => Results.Redirect("/swagger"));

// Health endpoints
app.MapHealthChecks("/health");
app.MapHealthChecks("/ready");

// Products endpoints (vertical slices)
CreateProduct.Map(app);
UpdateProduct.Map(app);
DeleteProduct.Map(app);
GetProductById.Map(app);
ListProducts.Map(app);

app.Run();
