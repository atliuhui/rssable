using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Rssable.Extensions;
using Rssable.Services;

namespace Rssable.Controllers
{
    [ApiController]
    [Route("proxy")]
    public class ProxyController : ControllerBase
    {
        readonly HttpClient client;
        readonly IMemoryCache caching;
        readonly ILogger logger;

        public ProxyController(
            IHttpClientFactory factory,
            IMemoryCache caching,
            ILogger<ProxyController> logger)
        {
            this.client = factory.CreateClient();
            this.client.DefaultRequestHeaders.Accept.ParseAdd("*/*");
            this.client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
            this.caching = caching;
            this.logger = logger;
        }

        [HttpGet("")]
        public async Task<IActionResult> Proxy(
            [FromQuery(Name = "address")] string base62Address,
            [FromQuery(Name = "referrer")] string? base62Referrer)
        {
            var address = Base62Url.FromBase62(base62Address);
            var hash = LocalObjectService.Instance.ComputeHash(address);
            var file = LocalObjectService.Instance.Set(hash, () =>
            {
                if (base62Referrer == null)
                {
                    this.client.DefaultRequestHeaders.Referrer = null;
                }
                else
                {
                    var referrer = Base62Url.FromBase62(base62Referrer);
                    this.client.DefaultRequestHeaders.Referrer = new Uri(referrer);
                }

                var response = this.client.GetAsync(address).Result;
                if (response.IsSuccessStatusCode == false)
                {
                    throw new Exception("Failed to download image.");
                }

                var contentType = LocalObjectService.Instance.GetFileExtension(response.Content.Headers.ContentType?.MediaType);
                var filePath = Path.Combine(LocalObjectService.Instance.Root.FullName, $"{hash}{contentType}");
                using var stream = response.Content.ReadAsStream();
                using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
                stream.CopyTo(fileStream);

                return new FileInfo(filePath);
            });

            return this.PhysicalFile(file.FullName, LocalObjectService.Instance.GetContentType(file.Name));
        }
    }
}
