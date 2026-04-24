using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;

namespace SteganographyPVD
{
    internal static class PvdImageProcessor
    {
        public static int ComputeCapacityBits(Bitmap gray)
        {
            int total = 0;
            for (int y = 0; y < gray.Height; y++)
                for (int x = 0; x + 1 < gray.Width; x += 2)
                {
                    int d = Math.Abs(gray.GetPixel(x, y).R - gray.GetPixel(x + 1, y).R);
                    total += PvdIntervalTable.Lookup(d).Bits;
                }
            return total;
        }
        public static Bitmap EmbedBitStream(Bitmap gray, string bitStream)
        {
            var result = new Bitmap(gray);
            int bitIndex = 0;

            for (int y = 0; y < result.Height && bitIndex < bitStream.Length; y++)
                for (int x = 0; x + 1 < result.Width && bitIndex < bitStream.Length; x += 2)
                {
                    int p1 = result.GetPixel(x, y).R;
                    int p2 = result.GetPixel(x + 1, y).R;
                    int n = PvdIntervalTable.Lookup(Math.Abs(p2 - p1)).Bits;

                    string chunk = bitStream
                        .Substring(bitIndex, Math.Min(n, bitStream.Length - bitIndex))
                        .PadRight(n, '0');

                    bitIndex += n;

                    var r = PvdPairProcessor.Embed(p1, p2, chunk);
                    result.SetPixel(x, y, Color.FromArgb(r.P1New, r.P1New, r.P1New));
                    result.SetPixel(x + 1, y, Color.FromArgb(r.P2New, r.P2New, r.P2New));
                }

            return result;
        }

        public static string ExtractBitStream(Bitmap stego, int bitsNeeded)
        {
            var sb = new StringBuilder(bitsNeeded);

            for (int y = 0; y < stego.Height && sb.Length < bitsNeeded; y++)
                for (int x = 0; x + 1 < stego.Width && sb.Length < bitsNeeded; x += 2)
                    sb.Append(PvdPairProcessor.Extract(
                        stego.GetPixel(x, y).R,
                        stego.GetPixel(x + 1, y).R).Bits);

            return sb.Length >= bitsNeeded
                ? sb.ToString()[..bitsNeeded]
                : sb.ToString();
        }

        public static Bitmap ToGrayscale(Bitmap src)
        {
            var result = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb);
            using var g = Graphics.FromImage(result);

            var colorMatrix = new ColorMatrix(new[]
            {
                new[] { 0.299f, 0.299f, 0.299f, 0f, 0f },
                new[] { 0.587f, 0.587f, 0.587f, 0f, 0f },
                new[] { 0.114f, 0.114f, 0.114f, 0f, 0f },
                new[] { 0f,     0f,     0f,     1f, 0f },
                new[] { 0f,     0f,     0f,     0f, 1f },
            });

            using var attributes = new ImageAttributes();
            attributes.SetColorMatrix(colorMatrix);
            g.DrawImage(src,
                new Rectangle(0, 0, src.Width, src.Height),
                0, 0, src.Width, src.Height,
                GraphicsUnit.Pixel, attributes);

            return result;
        }
    }
}