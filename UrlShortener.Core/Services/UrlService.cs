
using System.CodeDom.Compiler;
using System.Reflection;
using System.Xml;
using UrlShortener.Core.Exceptions;
using UrlShortener.Core.Interfaces.Repositories;
using UrlShortener.Core.Interfaces.Services;
using UrlShortener.Dtos.Url.Request;
using UrlShortener.Dtos.Url.Response;
using UrlShortener.Models;

namespace UrlShortener.Core.Services
{
    internal class UrlService(IUrlRepository urlRepository, ICacheService cache) : IUrlService
    {
        public async Task<string> GetOriginalUrl(string shortUrl)
        {
            string key = $"url:{shortUrl}";

            string? originalUrl = await cache.GetAsync<string>(key);

            if (originalUrl is null)
            {
                originalUrl = await urlRepository.GetOriginalUrl(shortUrl);

                if (originalUrl is null)
                {
                    throw ErrorException.NotFound("Couldnt not find any url with the provided code");
                }

                await cache.SetAsync(key, originalUrl, TimeSpan.FromHours(6));
            }

            await urlRepository.IncrementClicks(shortUrl);

            return originalUrl;
        }

        public async Task<List<UrlResponse>> GetAll(Guid userId)
        {
            string key = $"urls:user:{userId}";

            List<UrlResponse>? cached = await cache.GetAsync<List<UrlResponse>>(key);

            if (cached is not null)
            {
                return cached;
            }

            List<UrlEntity> urlEntities = await urlRepository.GetAll(userId);

            if (urlEntities == null)
            {
                throw ErrorException.NotFound("Something went wrong trying to get the short url.");
            }

            List<UrlResponse> response = urlEntities.Select(m => new UrlResponse
            {
                Id = m.Id,
                ShortUrl = m.ShortUrl,
                OriginalUrl = m.OriginalUrl,
                CreatedAt = m.CreatedAt,
                UpdatedAt = m.UpdatedAt,
                ClickCount = m.ClickCount
            }).ToList();

            await cache.SetAsync(key, response, TimeSpan.FromSeconds(30));

            return response;
        }


        public async Task<UrlResponse> Create(CreateShortUrlRequest request, Guid userId)
        {
            string generatedShortUrl = GenerateRandomCode();

            if (await urlRepository.IsDuplicate(generatedShortUrl))
            {
                generatedShortUrl = GenerateRandomCode();

                if (await urlRepository.IsDuplicate(generatedShortUrl))
                {
                    throw ErrorException.AlreadyExists("Unable to create an unique short url");
                }
            }

            UrlEntity created = await urlRepository.Create(request.Url, generatedShortUrl, userId);

            await cache.RemoveAsync($"urls:user:{userId}");

            return new UrlResponse
            {
                Id = created.Id,
                ShortUrl = created.ShortUrl,
                OriginalUrl = created.OriginalUrl,
                CreatedAt = created.CreatedAt,
                UpdatedAt = created.UpdatedAt,
                ClickCount = created.ClickCount
            };
        }


        public async Task<UrlResponse> Edit(EditUrlEntityRequest request, Guid userId)
        {
            UrlEntity? existingUrlEntity = await urlRepository.GetByShortUrl(request.ShortUrl, userId);

            if (existingUrlEntity is null)
            {
                throw ErrorException.NotFound("Short URL not found");
            }

            existingUrlEntity.OriginalUrl = request.NewUrl;

            UrlEntity updated = await urlRepository.Update(existingUrlEntity);

            await cache.RemoveAsync($"url:{request.ShortUrl}");
            await cache.RemoveAsync($"urls:user:{userId}");

            return new UrlResponse
            {
                Id = updated.Id,
                ShortUrl = updated.ShortUrl,
                OriginalUrl = updated.OriginalUrl,
                CreatedAt = updated.CreatedAt,
                UpdatedAt = updated.UpdatedAt,
                ClickCount = updated.ClickCount
            };
        }


        public async Task Delete(string shortUrl, Guid userId)
        {
            UrlEntity? existingUrl = await urlRepository.GetByShortUrl(shortUrl, userId);

            if (existingUrl is null)
            {
                throw ErrorException.NotFound("Short URL not found");
            }

            await urlRepository.Delete(existingUrl);

            await cache.RemoveAsync($"url:{shortUrl}");
            await cache.RemoveAsync($"urls:user:{userId}");
        }


        private string GenerateRandomCode()
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

            return new string(Enumerable.Range(0, 8)
                        .Select(_ => chars[Random.Shared.Next(chars.Length)])
                        .ToArray());
        }
    }
}