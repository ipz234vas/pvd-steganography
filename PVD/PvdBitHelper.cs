using System.Text;

namespace SteganographyPVD
{
    internal static class PvdBitHelper
    {
        public static string TakeOrPad(string bits, int n)
            => bits.Length >= n ? bits[..n] : bits.PadRight(n, '0');

        public static string BytesToBitString(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 8);
            foreach (byte b in bytes)
                sb.Append(Convert.ToString(b, 2).PadLeft(8, '0'));
            return sb.ToString();
        }

        public static string LengthHeader(int byteCount)
            => Convert.ToString(byteCount, 2).PadLeft(32, '0');
    }
}