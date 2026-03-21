using System.IO.Compression;
using System.Text;

namespace Rssable.Extensions
{
    public static class Base62Url
    {
        // GMP-style alphabet: 0-9A-Za-z
        const string DefaultAlphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
        public static string ToBase62(string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            return EncodeToString(bytes);
        }
        public static string FromBase62(string pack)
        {
            var bytes = DecodeFromString(pack);
            return Encoding.UTF8.GetString(bytes);
        }
        public static string EncodeToString(byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (data.Length == 0) return string.Empty;

            var alphabet = DefaultAlphabet;

            // base256 digits (0..255)
            var source = Array.ConvertAll(data, b => (int)b);

            // convert base256 -> base62
            var digits = BaseConvert(source, 256, 62);

            var sb = new StringBuilder(digits.Length);
            foreach (var d in digits)
                sb.Append(alphabet[d]);

            return sb.ToString();
        }
        public static byte[] DecodeFromString(string pack)
        {
            if (pack == null) throw new ArgumentNullException(nameof(pack));
            if (pack.Length == 0) return Array.Empty<byte>();

            var alphabet = DefaultAlphabet;

            // map chars to base62 digits
            var source = Array.ConvertAll(pack.ToCharArray(), c =>
            {
                int idx = alphabet.IndexOf(c);
                if (idx < 0) throw new FormatException($"Invalid Base62 char: '{c}'.");
                return idx;
            });

            // convert base62 -> base256
            var digits = BaseConvert(source, 62, 256);

            return Array.ConvertAll(digits, Convert.ToByte);
        }
        /// <summary>
        /// Convert a number represented by 'source' digits in base 'sourceBase'
        /// into digits in base 'targetBase'. Preserves leading zeros.
        /// </summary>
        static int[] BaseConvert(int[] source, int sourceBase, int targetBase)
        {
            if (source.Length == 0) return Array.Empty<int>();

            // count leading zeros (preserve them)
            int leadingZeroCount = Math.Min(source.TakeWhile(x => x == 0).Count(), Math.Max(0, source.Length - 1));

            var result = new List<int>();
            var digits = source;

            while (digits.Length > 0)
            {
                var quotient = new List<int>(digits.Length);
                int remainder = 0;

                for (int i = 0; i < digits.Length; i++)
                {
                    int accumulator = digits[i] + remainder * sourceBase;
                    int digit = accumulator / targetBase;
                    remainder = accumulator % targetBase;

                    if (quotient.Count > 0 || digit > 0)
                        quotient.Add(digit);
                }

                // prepend remainder (we are producing most-significant first)
                result.Insert(0, remainder);
                digits = quotient.ToArray();
            }

            // restore leading zeros
            if (leadingZeroCount > 0)
                result.InsertRange(0, Enumerable.Repeat(0, leadingZeroCount));

            return result.ToArray();
        }
    }
}
