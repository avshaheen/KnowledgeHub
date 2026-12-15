using KnowledgeHub.Application.Services;
using KnowledgeHub.DataAccess;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnowledgeHub.Application.Controllers;

/// <summary>Quick check that the database and Ollama can be reached. Open /api/health in the browser.</summary>
[Route("api/[controller]")]
[ApiController]
[AllowAnonymous] // works before login, so you can check the setup
public class HealthController : ControllerBase
{
    private readonly AppDbContext dbContext;
    private readonly IAiService aiService;

    public HealthController(AppDbContext dbContext, IAiService aiService)
    {
        this.dbContext = dbContext;
        this.aiService = aiService;
    }

    // GET api/health
    [HttpGet]
    public async Task<object> Get(CancellationToken cancellationToken)
    {
        var databaseOk = await dbContext.Database.CanConnectAsync(cancellationToken);
        var ollamaOk = await aiService.IsAvailableAsync(cancellationToken);

        return new
        {
            database = databaseOk ? "OK" : "NOT REACHABLE - is PostgreSQL running?",
            ollama = ollamaOk ? "OK" : "NOT REACHABLE - is the Ollama app running?",
        };
    }
}
