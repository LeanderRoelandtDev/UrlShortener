using System;
using System.Collections.Generic;
using System.Text;
using System.Xml.Linq;
using UrlShortener.Models;

namespace UrlShortener.Core.Interfaces.Repositories
{
    public interface IUrlRepository
    {
        Task<string> GetOriginalUrl(string shortUrl);
        Task IncrementClicks(string shortUrl);
        Task<List<UrlEntity>> GetAll(Guid userId);
        Task<bool> IsDuplicate(string shortUrl);
        Task<UrlEntity> Create(string url, string shortUrl, Guid userId);
        Task<UrlEntity?> GetByShortUrl(string shortUrl, Guid userId);
        Task<UrlEntity> Update(UrlEntity urlEntity);
        Task Delete(UrlEntity urlEntity);
    }
}