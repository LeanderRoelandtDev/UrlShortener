using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using UrlShortener.Core.Interfaces.Services;
using UrlShortener.Dtos.Auth.Request;
using UrlShortener.Dtos.Auth.Response;

namespace UrlShortener.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController(IAuthService authService) : ControllerBase
    {
        [EnableRateLimiting("authRateLimit")]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            await authService.Register(request);

            return Ok();
        }


        [EnableRateLimiting("authRateLimit")]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            LoginResponse result = await authService.Login(request);

            CreateCookie(result.JwtToken);

            return Ok();
        }


        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetUserClaims()
        {
            var claims = User.Claims.Select(c => new UserClaimsResponse { Type = c.Type, Value = c.Value });

            return Ok(claims);
        }


        [Authorize]
        [HttpPost("logout")]
        public IActionResult Logout()
        {
            DeleteCookie();
            return Ok();
        }


        private const string CookieName = "jwt";


        private void CreateCookie(string jwt)
        {
            Response.Cookies.Append(CookieName, jwt, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddMinutes(30),
                Path = "/"
            });
        }

        private void DeleteCookie()
        {
            Response.Cookies.Delete(CookieName, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Lax,
                Path = "/"
            });
        }
    }
}