using Newtonsoft.Json.Linq;

namespace Rssable.Extensions
{
    public static class JsonExtension
    {
        public static JObject MergeObject(this JObject target, object data)
        {
            if (data == null)
            {
                return target;
            }

            foreach (var item in JObject.FromObject(data))
            {
                target[item.Key] = item.Value;
            }

            return target;
        }
        public static JObject UnionObject(this JObject target, object data)
        {
            if (data == null)
            {
                return target;
            }

            foreach (var item in JObject.FromObject(data))
            {
                if (!target.ContainsKey(item.Key))
                {
                    target[item.Key] = item.Value;
                }
            }

            return target;
        }
    }
}
