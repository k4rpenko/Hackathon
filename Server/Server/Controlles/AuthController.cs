using System.Security.Claims;
using Core.Hash;
using Core.interfaces.Services;
using Core.Modules.Requests.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Server.Controlles;


[ApiController]
[Route("api/auth")]
public class AuthController : Controller
{
    private readonly IAuthService _authService;
    private readonly ILogger<AuthController> _logger;
    
    public AuthController(IAuthService authService, ILogger<AuthController> logger)
    {
        _authService = authService;
        _logger = logger;
    }
    
    [HttpPost("register")]
    public async Task<IActionResult> registration(UserAuthRequest req)
    {
        try
        {

            if(req.FullName == null)
            {
                _logger.LogWarning("Registration rejected because the full name is missing");
                return BadRequest(new { error = "Registration failed" });
            }
            
            var ip = HttpContext.Connection.RemoteIpAddress;

            var ipAddress = ip?.IsIPv4MappedToIPv6 == true
                ? ip.MapToIPv4().ToString()
                : ip?.ToString();

            var locale = Request.Headers.AcceptLanguage.ToString();
            var userAgent = Request.Headers.UserAgent.ToString();
            
            var user = await _authService.AddUserToDB(
                new RegisterDataModule()
                {
                    Email = req.Email,
                    Password = req.Password,
                    FullName = req.FullName,
                    Locale = locale,
                    IpAddress = ipAddress,
                    UserAgent = userAgent
                });

            if(user == null)
            {
                _logger.LogWarning("Registration rejected by the authentication service");
                return BadRequest(new { error = "Registration failed" });
            }

            Response.Cookies.Append(
                "_ASA",
                user.SessionToken,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Lax,
                    Path = "/",
                    Expires = DateTime.UtcNow.AddDays(7),
                }
            );
            
            _logger.LogInformation("Registration succeeded");
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Registration failed");
            throw;
        }
    }
    
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> login(UserAuthRequest req)
    {
        try
        {

            var ip = HttpContext.Connection.RemoteIpAddress;

            var ipAddress = ip?.IsIPv4MappedToIPv6 == true
                ? ip.MapToIPv4().ToString()
                : ip?.ToString();
            var locale = Request.Headers.AcceptLanguage.ToString();
            var userAgent = Request.Headers.UserAgent.ToString();
            
            var res = await _authService.LoginAsync(new RegisterDataModule()
            {
                Email = req.Email,
                Password = req.Password,
                Locale = locale,
                IpAddress = ipAddress,
                UserAgent = userAgent
            });
            
            if(res == null)
            {
                _logger.LogWarning("Password login rejected by the authentication service");
                return BadRequest(new { error = "Registration failed" });
            }
 
            Response.Cookies.Append(
                "_ASA",
                res,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Lax,
                    Path = "/",
                    Expires = DateTime.UtcNow.AddDays(7),
                }
            );

            _logger.LogInformation("Password login succeeded");
            return Ok();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Password login failed");
            throw;
        }
    }
    

    [HttpGet("google")]
    public async Task<IActionResult> GoogleLogin([FromServices] IAuthenticationSchemeProvider schemes)
    {
        if (await schemes.GetSchemeAsync(GoogleDefaults.AuthenticationScheme) is null)
        {
            _logger.LogWarning("Google login is unavailable because the provider is not configured");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "Google login is unavailable" });
        }

        _logger.LogInformation("Starting Google login");

        var properties = new AuthenticationProperties
        {
            RedirectUri = "/api/auth/google/callback"
        };

        return Challenge(
            properties,
            GoogleDefaults.AuthenticationScheme
        );
    }
    
    [HttpGet("google/callback")]
    public async Task<IActionResult> GoogleCallback()
    {
        var ip = HttpContext.Connection.RemoteIpAddress;

        var ipAddress = ip?.IsIPv4MappedToIPv6 == true
            ? ip.MapToIPv4().ToString()
            : ip?.ToString();
        var userAgent = Request.Headers.UserAgent.ToString();
        var locale = Request.Headers.AcceptLanguage.ToString();
 
        var result = await HttpContext.AuthenticateAsync("GoogleExternal");

        if (!result.Succeeded || result.Principal == null)
        {
            _logger.LogWarning("Google callback could not authenticate the external session");
            return Unauthorized("Google authentication failed.");
        }

        var user = result.Principal;

        var googleSub =
            user.FindFirst("google_sub")?.Value
            ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        var email =
            user.FindFirst(ClaimTypes.Email)?.Value;

        var fullName =
            user.FindFirst(ClaimTypes.Name)?.Value;

        var avatar =
            user.FindFirst("google_picture")?.Value;

        if (string.IsNullOrWhiteSpace(googleSub) || string.IsNullOrWhiteSpace(email))
        {
            _logger.LogWarning("Google callback returned incomplete user data");
            return BadRequest("Google user data is incomplete.");
        }

        var authResult = await _authService.LoginWithGoogleAsync(
            new GoogleModule()
            {
                GoogleSub = googleSub,
                Email = email,
                Ip =  ipAddress,
                FullName = fullName,
                Agent =  userAgent,
                Avatar = avatar,
                Locale = locale
            }
        );

        if (authResult == null)
        {
            _logger.LogWarning("Google login rejected by the authentication service");
            return BadRequest(new { error = "Registration failed" });
        }
        
        Response.Cookies.Append(
            "_ASA",
            authResult,
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = "/",
                Expires = DateTime.UtcNow.AddDays(7),
            }
        );
        
        await HttpContext.SignOutAsync("GoogleExternal");

        _logger.LogInformation("Google login succeeded");
        return Redirect("/");
    }

    
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        if (!Request.Cookies.TryGetValue("_ASA", out var sessionId)) return NoContent();

        if (string.IsNullOrWhiteSpace(sessionId)) return BadRequest();
        
        var res = await _authService.LogoutAsync(sessionId);

        if (!res)
        {
            _logger.LogWarning("Logout rejected by the authentication service");
            return BadRequest();
        }
        
        Response.Cookies.Delete("_ASA");

        _logger.LogInformation("Logout succeeded");
        return Ok();
    }
}
