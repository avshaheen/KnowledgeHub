using System.Text;
using KnowledgeHub.Application.Configurations;
using KnowledgeHub.Application.HostedServices;
using KnowledgeHub.Application.Services;
using KnowledgeHub.Application.TextExtractors;
using KnowledgeHub.DataAccess;
using KnowledgeHub.Domain.Enums;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Pgvector.EntityFrameworkCore;

namespace KnowledgeHub.Application.Extensions;

/// <summary>All dependency-injection registrations, grouped so Program.cs stays short.</summary>
public static class IServiceCollectionExtensions
{
    /// <summary>Reads the sections of appsettings.json (and checks them at startup).</summary>
    public static IServiceCollection AddConfigs(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OllamaConfigs>()
            .Bind(configuration.GetSection(OllamaConfigs.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<DocumentsConfigs>()
            .Bind(configuration.GetSection(DocumentsConfigs.SectionName))
            .ValidateDataAnnotations()
            .Validate(c => c.ChunkOverlapWords < c.ChunkSizeWords, "Documents:ChunkOverlapWords must be smaller than ChunkSizeWords.")
            .ValidateOnStart();

        services.AddOptions<ChatConfigs>()
            .Bind(configuration.GetSection(ChatConfigs.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOptions<JwtConfigs>()
            .Bind(configuration.GetSection(JwtConfigs.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }

    /// <summary>PostgreSQL + pgvector through EF Core.</summary>
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is missing in appsettings.Development.json.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql => npgsql.UseVector()));

        return services;
    }

    /// <summary>
    /// Login with JWT: every request must carry "Authorization: Bearer &lt;token&gt;".
    /// ASP.NET Core checks the signature, issuer, audience and expiry before any controller runs.
    /// </summary>
    public static IServiceCollection AddAuth(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtConfigs.SectionName).Get<JwtConfigs>()
            ?? throw new InvalidOperationException("The Jwt section is missing in appsettings.json.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false; // keep the short claim names ("sub", "role") as they are in the token
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = JwtRegisteredClaimNames.Name,
                    RoleClaimType = "role", // makes [Authorize(Roles = "Admin")] read our "role" claim
                };
            });

        services.AddAuthorizationBuilder()
            // Secure by default: EVERY endpoint needs a logged-in user, unless it says [AllowAnonymous].
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Policies.Admin, policy => policy.RequireRole(nameof(UserRole.Admin)));

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddScoped<IAuthService, AuthService>();

        return services;
    }

    /// <summary>Our own services. Each interface is mapped to the class that implements it.</summary>
    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        // HttpClient used to talk to Ollama
        services.AddHttpClient(OllamaConfigs.HttpClientName, (serviceProvider, client) =>
        {
            var configs = serviceProvider.GetRequiredService<IOptions<OllamaConfigs>>().Value;
            client.BaseAddress = new Uri(configs.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(configs.TimeoutSeconds);
        });

        // Readers, one per file type (add a class here to support a new type)
        services.AddSingleton<ITextExtractor, PdfTextExtractor>();
        services.AddSingleton<ITextExtractor, DocxTextExtractor>();
        services.AddSingleton<ITextExtractor, PlainTextExtractor>();

        // Helpers
        services.AddScoped<IAiService, OllamaAiService>();
        services.AddScoped<ITextChunkerService, TextChunkerService>();
        services.AddScoped<IFileStorageService, FileStorageService>();

        // Features
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IIngestionService, IngestionService>();
        services.AddScoped<IConversationService, ConversationService>();
        services.AddScoped<IChatService, ChatService>();

        // Background processing
        services.AddSingleton<IngestionQueue>();
        services.AddHostedService<IngestionWorker>();

        return services;
    }
}
