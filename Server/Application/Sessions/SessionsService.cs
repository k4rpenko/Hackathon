using System.Security.Claims;
using System.Text.Encodings.Web;
using Core.Hash;
using DALPostgresSQL;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.Sessions;

public class SessionsService : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly AppDbContext _context;
    private readonly ISessionToken _sessionToken;

    public SessionsService(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory loggerFactory,
        UrlEncoder encoder,
        AppDbContext context,
        ISessionToken sessionToken)
        : base(options, loggerFactory, encoder)
    {
        _context = context;
        _sessionToken = sessionToken;
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        var result = await HandleAuthenticateOnceAsync();

        Response.StatusCode = StatusCodes.Status401Unauthorized;

        await Response.WriteAsJsonAsync(new
        {
            code = "INVALID_SESSION",
            message = result.Failure?.Message ?? "Authentication required"
        });
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Cookies.TryGetValue("_ASA", out var cookieValue))
        {
            return AuthenticateResult.NoResult();
        }
        
        string hashToken = _sessionToken.Hash(cookieValue);
            
        var session = await _context.Session.FirstOrDefaultAsync(u => u.TokenHash == hashToken, Context.RequestAborted);

        if (session == null)
        {
            return AuthenticateResult.Fail("Invalid session");
        }
        
        if (session.IsRevoked)
        {
            return AuthenticateResult.Fail("Session revoked");
        }

        if (session.ExpiresAt <= DateTime.UtcNow)
        {
            return AuthenticateResult.Fail("Session expired");
        }
        
        var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == session.UserId, Context.RequestAborted);
        
        if (user == null)
        {
            return AuthenticateResult.Fail("User not found");
        }
        
        
        var claims = new List<Claim>
        {
            new Claim(
                ClaimTypes.NameIdentifier,
                user.Id.ToString()
            ),

            new Claim(
                ClaimTypes.Role,
                user.Role.ToString()
            ),
        };

        var identity = new ClaimsIdentity(
            claims,
            Scheme.Name
        );

        var principal = new ClaimsPrincipal(identity);

        var ticket = new AuthenticationTicket(
            principal,
            Scheme.Name
        );

        return AuthenticateResult.Success(ticket);
    }
}
