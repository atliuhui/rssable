using Microsoft.AspNetCore.StaticFiles;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Rssable.Services
{
    public class LocalObjectService
    {
        static readonly Lazy<LocalObjectService> instance = new Lazy<LocalObjectService>(() => new LocalObjectService(@"caching\objects"), LazyThreadSafetyMode.ExecutionAndPublication);
        public static LocalObjectService Instance => instance.Value;

        public readonly DirectoryInfo Root;
        readonly ConcurrentDictionary<string, FileInfo> objects = new();
        readonly FileExtensionContentTypeProvider provider = new();
        readonly Dictionary<string, string> extensions;
        readonly HashAlgorithm algorithm;

        public LocalObjectService(string root)
        {
            this.Root = new DirectoryInfo(root);
            if (this.Root.Exists == false)
            {
                this.Root.Create();
            }

            this.extensions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var mapping in this.provider.Mappings)
            {
                this.extensions[mapping.Value] = mapping.Key;
            }

            this.algorithm = MD5.Create();
            this.Rebuild();
        }

        public void Rebuild()
        {
            this.objects.Clear();
            foreach (var file in this.Root.GetFiles())
            {
                this.objects.TryAdd(Path.GetFileNameWithoutExtension(file.Name), file);
            }
        }
        public FileInfo? Get(string name)
        {
            this.objects.TryGetValue(name, out var file);
            return file;
        }
        public FileInfo Set(string name, Func<FileInfo> action)
        {
            return this.objects.GetOrAdd(name, _ => action());
        }
        public string GetContentType(string fileName)
        {
            if (this.provider.TryGetContentType(fileName, out var contentType))
            {
                return contentType;
            }
            return "application/octet-stream";
        }
        public string? GetFileExtension(string? contentType)
        {
            if (contentType == null)
            {
                return default;
            }
            if (this.extensions.TryGetValue(contentType, out var extension))
            {
                return extension;
            }
            return default;
        }
        public string ComputeHash(string text)
        {
            var bytes = this.algorithm.ComputeHash(Encoding.UTF8.GetBytes(text));
            var builder = new StringBuilder();
            foreach (var @byte in bytes) builder.Append(@byte.ToString("x2"));
            return builder.ToString();
        }
    }
}
