using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Newtonsoft.Json.Linq;
using Rssable.Extensions;
using System.Text;
using IOFile = System.IO.File;

namespace Rssable.Controllers
{
    // https://www.intertwingly.net/wiki/pie/Rss20AndAtom10Compared
    // https://validator.w3.org/feed/docs/atom.html

    [ApiController]
    [Route("api")]
    public class DefaultController : ControllerBase
    {
        readonly HttpClient client;
        readonly ILogger logger;

        public DefaultController(
            IHttpClientFactory factory,
            ILogger<DefaultController> logger)
        {
            this.client = factory.CreateClient();
            this.logger = logger;
        }

        [HttpGet("templates/{name}")]
        [OutputCache(Duration = 600)]
        public async Task<IActionResult> FromTemplate([FromRoute] string name)
        {
            var option = new
            {
                template = @$"asset\templates\{name}.xml.liquid",
            };
            var temp = IOFile.ReadAllText(option.template);

            var atom = temp.RenderOrDefault(JObject.FromObject(option));

            return this.Content(atom, "application/atom+xml", Encoding.UTF8);
        }

        [HttpGet("ifeng/news3hourslist/$json")]
        public async Task<JObject> news3hourslist_Json()
        {
            var option = new
            {
                url = "https://nine.ifeng.com/News3HoursList?callback={{callback}}",
                callback = "f_196131eac450",
                template = @"asset\templates\3hourbrief.xml.liquid",
            };
            var text = await this.client.GetStringAsync(option.url.Render(JObject.FromObject(option)));
            var data = JsonpExtension.Extract(text, option.callback);
            var json = JObject.Parse(data);

            return json;
        }
        [HttpGet("ifeng/news3hourslist")]
        [OutputCache(Duration = 600)]
        public async Task<IActionResult> news3hourslist()
        {
            var option = new
            {
                url = "https://nine.ifeng.com/News3HoursList?callback={{callback}}",
                callback = "f_196131eac450",
                template = @"asset\templates\3hourbrief.xml.liquid",
            };
            var temp = IOFile.ReadAllText(option.template);
            var json = await this.news3hourslist_Json();

            var atom = temp.RenderOrDefault(json);

            return this.Content(atom, "application/atom+xml", Encoding.UTF8);
        }

        [HttpGet("steam/featuredcategories/$json")]
        public async Task<JObject> featuredcategories_Json()
        {
            var option = new
            {
                url = "https://store.steampowered.com/api/featuredcategories?cc=zh",
                template = @"asset\templates\featuredcategories.xml.liquid",
            };
            var text = await this.client.GetStringAsync(option.url);
            var json = JObject.Parse(text);

            Remap(json, "cat_spotlight", "Spotlights", "spotlight");
            Remap(json, "cat_dailydeal", "Daily Deal", "daily_deal");

            return json;
        }
        [HttpGet("steam/featuredcategories")]
        [OutputCache(Duration = 600)]
        public async Task<IActionResult> featuredcategories()
        {
            var option = new
            {
                url = "https://store.steampowered.com/api/featuredcategories?cc=zh",
                template = @"asset\templates\featuredcategories.xml.liquid",
            };
            var temp = IOFile.ReadAllText(option.template);
            var json = await this.featuredcategories_Json();

            var atom = temp.RenderOrDefault(json);

            return this.Content(atom, "application/atom+xml", Encoding.UTF8);
        }
        static void Remap(JObject data, string id, string name, string path)
        {
            var nodes = data.AsJEnumerable().SelectMany(item =>
            {
                var node = item as JProperty;
                var token = node?.Value?.SelectToken("$.id")?.Value<string>();
                if (id.Equals(token))
                {
                    return node?.Value?.Value<JArray>("items")?.Children().ToArray() ?? Enumerable.Empty<JToken>();
                }
                else
                {
                    return Enumerable.Empty<JToken>();
                }
            }).ToArray();
            data.Add(path, JObject.FromObject(new
            {
                id = id,
                name = name,
                items = nodes,
            }));
        }
    }
}
