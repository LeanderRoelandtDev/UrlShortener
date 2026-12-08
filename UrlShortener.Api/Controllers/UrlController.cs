using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using UrlShortener.Core.Exceptions;
using UrlShortener.Core.Interfaces.Services;
using UrlShortener.Dtos.Url.Request;
using UrlShortener.Dtos.Url.Response;

namespace UrlShortener.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UrlController(IUrlService urlService) : ControllerBase
    {
        [AllowAnonymous]
        [HttpGet("GetOriginalUrl/{ShortUrl}")]
        public async Task<IActionResult> GetOriginalUrl([FromRoute] GetOriginalUrlRequest request)
        {
            string originalUrl = await urlService.GetOriginalUrl(request.ShortUrl);

            return Ok(new { OriginalUrl = originalUrl });
        }

        [Authorize]
        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll()
        {
            List<UrlResponse> urlEntities = await urlService.GetAll(GetUserId());

            return Ok(urlEntities);
        }


        [EnableRateLimiting("createUrl")]
        [Authorize]
        [HttpPost("CreateShortUrl")]
        public async Task<IActionResult> Create([FromBody] CreateShortUrlRequest request)
        {
            UrlResponse newUrlEntity = await urlService.Create(request, GetUserId());
            
            return Ok(newUrlEntity);
        }


        [Authorize]
        [HttpPut("EditShortUrl")]
        public async Task<IActionResult> Edit([FromBody] EditUrlEntityRequest request)
        {
            UrlResponse newUrlEntity = await urlService.Edit(request, GetUserId());

            return Ok(newUrlEntity);
        }

        [Authorize]
        [HttpDelete("{shortUrl}")]
        public async Task<IActionResult> Delete([RegularExpression("^[A-Za-z0-9]{8}$")] string shortUrl)
        {
            await urlService.Delete(shortUrl, GetUserId());

            return NoContent();
        }


        private Guid GetUserId()
        {
            string userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                                    ?? User.FindFirstValue("sub")
                                    ?? throw ErrorException.BadRequest("User ID claim is missing.");

            if (!Guid.TryParse(userIdClaim, out Guid userId))
                throw ErrorException.BadRequest("User ID claim is not a valid GUID.");

            return userId;
        }
    }
}