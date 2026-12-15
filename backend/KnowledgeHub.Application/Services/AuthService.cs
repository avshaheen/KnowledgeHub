using KnowledgeHub.Application.Exceptions;
using KnowledgeHub.Application.Models.RequestModels;
using KnowledgeHub.Application.Models.ResponseModels;
using KnowledgeHub.DataAccess;
using Microsoft.EntityFrameworkCore;

namespace KnowledgeHub.Application.Services;

/// <summary>Log in, and "who am I".</summary>
public interface IAuthService
{
    Task<LoginResultVM> LoginAsync(LoginVM model, CancellationToken cancellationToken);

    Task<UserVM> GetCurrentUserAsync(CancellationToken cancellationToken);
}

public class AuthService : IAuthService
{
    private readonly AppDbContext dbContext;
    private readonly IPasswordHasher passwordHasher;
    private readonly ITokenService tokenService;
    private readonly ICurrentUser currentUser;

    public AuthService(AppDbContext dbContext, IPasswordHasher passwordHasher, ITokenService tokenService, ICurrentUser currentUser)
    {
        this.dbContext = dbContext;
        this.passwordHasher = passwordHasher;
        this.tokenService = tokenService;
        this.currentUser = currentUser;
    }

    public async Task<LoginResultVM> LoginAsync(LoginVM model, CancellationToken cancellationToken)
    {
        var email = model.Email.Trim().ToLowerInvariant();
        var user = await dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, cancellationToken);

        // Same message for "no such email" and "wrong password", so nobody can find out which emails exist.
        if (user is null || !passwordHasher.Verify(model.Password, user.PasswordHash))
        {
            throw AppException.Unauthorized("Wrong email or password.");
        }

        var (token, expiresAt) = tokenService.CreateToken(user);
        return new LoginResultVM { Token = token, ExpiresAt = expiresAt, User = UserVM.FromEntity(user) };
    }

    public async Task<UserVM> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUser.Id, cancellationToken)
            ?? throw AppException.Unauthorized("Your account no longer exists.");

        return UserVM.FromEntity(user);
    }
}
