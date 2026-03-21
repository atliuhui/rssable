using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Rssable.Services;
using System.Text;
using IOFile = System.IO.File;

namespace Rssable.Controllers
{
    [ApiController]
    [Route("caching")]
    public class CachingController : ControllerBase
    {
        readonly ILogger logger;
        readonly FileExtensionContentTypeProvider provider;

        public CachingController(
            ILogger<CachingController> logger)
        {
            this.logger = logger;
            this.provider = new FileExtensionContentTypeProvider();
        }

        [HttpGet("feeds/{name}")]
        public async Task<IActionResult> Feed([FromRoute] string name)
        {
            var option = new
            {
                root = @"caching\feeds",
            };
            var feed = IOFile.ReadAllText(Path.Combine(option.root, name));

            return this.Content(feed, "application/atom+xml", Encoding.UTF8);
        }
        [HttpGet("objects/{name}")]
        public async Task<IActionResult> Object([FromRoute] string name)
        {
            if (LocalObjectService.Instance.Get(name) is FileInfo file)
            {
                return this.PhysicalFile(file.FullName, LocalObjectService.Instance.GetContentType(file.Name));
            }
            else
            {
                return this.NotFound();
            }
        }
        [HttpGet("rebuild")]
        public async Task<IActionResult> Rebuild()
        {
            LocalObjectService.Instance.Rebuild();

            return this.Ok();
        }
    }
}
