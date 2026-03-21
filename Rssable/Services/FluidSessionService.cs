using Microsoft.Extensions.Caching.Memory;

namespace Rssable.Services
{
    public class FluidSessionService
    {
        static readonly Lazy<FluidSessionService> instance = new Lazy<FluidSessionService>(() => new FluidSessionService(), LazyThreadSafetyMode.ExecutionAndPublication);
        public static FluidSessionService Instance => instance.Value;

        public HttpClient Client { get; set; }
        public IMemoryCache Caching { get; set; }

        public FluidSessionService()
        {
            this.Client = new HttpClient();
            this.Caching = new MemoryCache(new MemoryCacheOptions
            {
                //SizeLimit = 1024 * 1024 * 100,
            });
        }
    }
}
