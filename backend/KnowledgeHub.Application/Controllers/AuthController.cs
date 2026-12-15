using KnowledgeHub.Application.Models.RequestModels;
using KnowledgeHub.Application.Models.ResponseModels;
using KnowledgeHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KnowledgeHub.Application.Controllers;

/// <summary>Log in and "who am I". Used by the Login page.</summary>
[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    private readonly IAuthService authService;

    public AuthController(IAuthService authService)
    {
        this.authService = authService;
    }

    // POST api/auth/login   { "email": "sara@northstar.local", "password": "Password123!" }
    [HttpPost("login")]
    [AllowAnonymous] // the only way in, so it must work without a token
    public Task<LoginResultVM> Login(LoginVM model, CancellationToken cancellationToken)
        => authService.LoginAsync(model, cancellationToken);

    // GET api/auth/me
    [HttpGet("me")]
    public Task<UserVM> Me(CancellationToken cancellationToken)
        => authService.GetCurrentUserAsync(cancellationToken);
}
