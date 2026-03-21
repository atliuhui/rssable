namespace Rssable.Extensions
{
    public static class JsonpExtension
    {
        public static string Extract(string data, string callback)
        {
            var text = data.Substring(callback.Length)
                .TrimStart(' ', '(')
                .TrimEnd(' ', ')', ';');

            return text;
        }
    }
}
