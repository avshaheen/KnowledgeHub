using System.Text.Json.Serialization;
using KnowledgeHub.Application.Extensions;
using KnowledgeHub.Application.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ---- Register services (see Extensions/IServiceCollectionExtensions.cs) ----
builder.Services.AddConfigs(builder.Configuration);
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddAuth(builder.Configuration);
builder.Services.AddAppServices();

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var app = builder.Build();

// ---- HTTP pipeline (order matters) ----
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseAuthentication(); // 1. who are you? (reads and checks the JWT)
app.UseAuthorization();  // 2. are you allowed? ([Authorize] attributes)

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous(); // http://localhost:5120/openapi/v1.json
}

app.MapControllers();

// ---- Create/update the database, add demo users, then start ----
await app.ApplyMigrationsAsync();
if (app.Environment.IsDevelopment())
{
    await app.SeedDemoUsersAsync();
}

await app.RunAsync();
