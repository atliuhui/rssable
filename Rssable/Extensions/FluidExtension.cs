using AngleSharp;
using AngleSharp.Dom;
using Fluid;
using Fluid.Values;
using Newtonsoft.Json.Linq;
using Rssable.Services;
using System.Buffers.Text;
using System.Globalization;
using System.Text;

namespace Rssable.Extensions
{
    public static class FluidExtension
    {
        public static TemplateOptions DefaultTemplateOptions()
        {
            TemplateOptions options = new TemplateOptions();
            options.MemberAccessStrategy.Register<JObject, object>((source, name) => source[name]);
            options.ValueConverters.Add(x => x is JObject o ? new ObjectValue(o) : null);
            options.ValueConverters.Add(x => x is JValue v ? v.Value : null);
            //FilterDelegate
            options.Filters.AddFilter("sub", SubFilter);
            options.Filters.AddFilter("parse_date", ParseDateFilter);
            options.Filters.AddFilter("load_html", LoadHtmlFilter);
            options.Filters.AddFilter("html_index_el", HtmlIndexElementFilter);
            options.Filters.AddFilter("html_select_el", HtmlSelectElementFilter);
            options.Filters.AddFilter("html_select_el_text", HtmlSelectElementTextFilter);
            options.Filters.AddFilter("html_select_el_attr", HtmlSelectElementAttrFilter);
            options.Filters.AddFilter("load_json", LoadJsonFilter);
            options.Filters.AddFilter("image_base64", ImageBase64Filter);
            options.Filters.AddFilter("image_caching", ImageCachingFilter);
            options.Filters.AddFilter("to_base64", ToBase64Filter);
            options.Filters.AddFilter("to_base62", ToBase62Filter);

            return options;
        }

        public static string RenderOrDefault(this string template, JObject content)
        {
            if (TryRender(template, content, out var text, out var message))
            {
                if (!string.IsNullOrEmpty(text))
                {
                    return text;
                }
                else
                {
                    return string.Empty;
                }
            }
            else
            {
                return string.Empty;
            }
        }
        public static string Render(this string template, JObject content)
        {
            if (TryRender(template, content, out var text, out var message))
            {
                ArgumentNullException.ThrowIfNull(text);

                return text;
            }
            else
            {
                throw new Exception(message);
            }
        }
        public static bool TryRender(this string template, JObject content, out string? text, out string? message)
        {
            return TryRender(template, new JObject(), content, out text, out message);
        }
        public static bool TryRender(this string template, JObject context, JObject content, out string? text, out string? message)
        {
            var parser = new FluidParser();
            if (parser.TryParse(template, out var renderer, out var error))
            {
                var variables = new TemplateContext(content, DefaultTemplateOptions());
                variables.SetValue("context", context);

                try
                {
                    text = renderer.Render(variables);
                    message = null;
                    return true;
                }
                catch (Exception ex)
                {
                    text = null;
                    message = ex.GetBaseException().Message;
                    return false;
                }
            }
            else
            {
                text = null;
                message = error;
                return false;
            }
        }

        static ValueTask<FluidValue> SubFilter(FluidValue input, FilterArguments arguments, TemplateContext context)
        {
            var value = input.ToStringValue();
            var startIndex = arguments.Values.ElementAtOrDefault(0)?.ToNumberValue();
            var length = arguments.Values.ElementAtOrDefault(1)?.ToNumberValue();
            if (startIndex != null)
            {
                if (length != null)
                {
                    return new StringValue(value.Substring((int)startIndex, (int)length), false);
                }
                else
                {
                    return new StringValue(value.Substring((int)startIndex), false);
                }
            }
            else
            {
                return new StringValue(string.Empty, false);
            }
        }
        static ValueTask<FluidValue> ParseDateFilter(FluidValue input, FilterArguments arguments, TemplateContext context)
        {
            var value = input.ToStringValue();
            var format = arguments.Values.ElementAtOrDefault(0)?.ToStringValue();
            if (format != null)
            {
                return new DateTimeValue(DateTime.ParseExact(value, format, CultureInfo.CurrentCulture));
            }
            else
            {
                return new DateTimeValue(DateTime.MinValue);
            }
        }
        static ValueTask<FluidValue> LoadHtmlFilter(FluidValue input, FilterArguments arguments, TemplateContext context)
        {
            var address = input.ToStringValue();
            ArgumentNullException.ThrowIfNullOrEmpty(address);

            var config = Configuration.Default.WithDefaultLoader();
            var browsing = BrowsingContext.New(config);
            var document = browsing.OpenAsync(address).Result;
            SetHtmlDocument(context, document);

            return new StringValue(string.Empty, false);
        }
        static ValueTask<FluidValue> HtmlIndexElementFilter(FluidValue input, FilterArguments arguments, TemplateContext context)
        {
            var selectors = input.ToStringValue();
            ArgumentNullException.ThrowIfNullOrEmpty(selectors);

            var document = GetHtmlDocument(context);
            ArgumentNullException.ThrowIfNull(document);

            var index = 1;
            var elements = document.QuerySelectorAll(selectors).Select(item =>
            {
                return new StringValue($"{index++}", false);
            }).ToArray();

            return new ArrayValue(elements);
        }
        static ValueTask<FluidValue> HtmlSelectElementFilter(FluidValue input, FilterArguments arguments, TemplateContext context)
        {
            var selectors = input.ToStringValue();
            ArgumentNullException.ThrowIfNullOrEmpty(selectors);

            var document = GetHtmlDocument(context);
            ArgumentNullException.ThrowIfNull(document);
            var element = document.QuerySelector(selectors);
            ArgumentNullException.ThrowIfNull(element);

            SetHtmlElement(context, element);

            return new StringValue(string.Empty, false);
        }
        static ValueTask<FluidValue> HtmlSelectElementTextFilter(FluidValue input, FilterArguments arguments, TemplateContext context)
        {
            var selectors = input.ToStringValue();
            ArgumentNullException.ThrowIfNullOrEmpty(selectors);

            var element = GetHtmlElement(context);
            ArgumentNullException.ThrowIfNull(element);

            var text = element.QuerySelector(selectors)?.TextContent;
            if (text != null)
            {
                return new StringValue(text, false);
            }
            else
            {
                return new StringValue(string.Empty, false);
            }
        }
        static ValueTask<FluidValue> HtmlSelectElementAttrFilter(FluidValue input, FilterArguments arguments, TemplateContext context)
        {
            var name = arguments.Values.ElementAtOrDefault(0)?.ToStringValue();
            ArgumentNullException.ThrowIfNullOrEmpty(name);
            var selectors = input.ToStringValue();
            ArgumentNullException.ThrowIfNullOrEmpty(selectors);

            var element = GetHtmlElement(context);
            ArgumentNullException.ThrowIfNull(element);

            var text = element.QuerySelector(selectors)?.Attributes[name.Trim()]?.Value.Trim();
            if (text != null)
            {
                return new StringValue(text, false);
            }
            else
            {
                return new StringValue(string.Empty, false);
            }
        }
        static ValueTask<FluidValue> LoadJsonFilter(FluidValue input, FilterArguments arguments, TemplateContext context)
        {
            var address = input.ToStringValue();
            ArgumentNullException.ThrowIfNullOrEmpty(address);

            var text = FluidSessionService.Instance.Client.GetStringAsync(address).Result;
            var json = JToken.Parse(text);
            ArgumentNullException.ThrowIfNull(json);

            return FluidValue.Create(json, context.Options);
        }
        static ValueTask<FluidValue> ImageBase64Filter(FluidValue input, FilterArguments arguments, TemplateContext context)
        {
            var url = input.ToStringValue();
            ArgumentNullException.ThrowIfNullOrEmpty(url);

            var response = FluidSessionService.Instance.Client.GetAsync(url).Result;
            if (response.IsSuccessStatusCode == false)
            {
                return new StringValue(string.Empty, false);
            }

            var data = response.Content.ReadAsByteArrayAsync().Result;
            var src = $"data:{response.Content.Headers.ContentType?.MediaType};base64,{Convert.ToBase64String(data)}";
            if (src != null)
            {
                return new StringValue(src, false);
            }
            else
            {
                return new StringValue(string.Empty, false);
            }
        }
        static ValueTask<FluidValue> ImageCachingFilter(FluidValue input, FilterArguments arguments, TemplateContext context)
        {
            var url = input.ToStringValue();
            ArgumentNullException.ThrowIfNullOrEmpty(url);

            var hash = LocalObjectService.Instance.ComputeHash(url);
            try
            {
                LocalObjectService.Instance.Set(hash, () =>
                {
                    var response = FluidSessionService.Instance.Client.GetAsync(url).Result;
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
            }
            catch
            {
                // ignore
            }

            return new StringValue(hash, false);
        }
        static ValueTask<FluidValue> ToBase64Filter(FluidValue input, FilterArguments arguments, TemplateContext context)
        {
            var text = input.ToStringValue();
            ArgumentNullException.ThrowIfNullOrEmpty(text);

            var bytes = Encoding.UTF8.GetBytes(text);
            var pack = Base64Url.EncodeToString(bytes);

            return new StringValue(pack, false);
        }
        static ValueTask<FluidValue> ToBase62Filter(FluidValue input, FilterArguments arguments, TemplateContext context)
        {
            var text = input.ToStringValue();
            ArgumentNullException.ThrowIfNullOrEmpty(text);

            var bytes = Encoding.UTF8.GetBytes(text);
            var pack = Base62Url.EncodeToString(bytes);

            return new StringValue(pack, false);
        }

        static IDocument SetHtmlDocument(TemplateContext context, IDocument document)
        {
            context.AmbientValues["html_document"] = document;
            return document;
        }
        static IDocument? GetHtmlDocument(TemplateContext context)
        {
            if (context.AmbientValues.TryGetValue("html_document", out var document))
            {
                return document as IDocument;
            }
            return default;
        }
        static IElement SetHtmlElement(TemplateContext context, IElement element)
        {
            context.AmbientValues["html_element"] = element;
            return element;
        }
        static IElement? GetHtmlElement(TemplateContext context)
        {
            if (context.AmbientValues.TryGetValue("html_element", out var element))
            {
                return element as IElement;
            }
            return default;
        }
    }
}
