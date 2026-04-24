using System;

namespace SteganographyPVD
{
    internal static class PvdPairProcessor
    {
        public static PvdEmbedResult Embed(int p1, int p2, string secretBits)
        {
            int d = Math.Abs(p2 - p1);
            var (lower, upper, n) = PvdIntervalTable.Lookup(d);

            string bitsToEmbed = PvdBitHelper.TakeOrPad(secretBits, n);
            int b = Convert.ToInt32(bitsToEmbed, 2);
            int dNew = lower + b;

            var (p1New, p2New, m, delta1, delta2, p1Raw, p2Raw, shift) =
                PvdPixelAdjuster.Adjust(p1, p2, dNew, dOld: d);

            return new PvdEmbedResult
            {
                P1 = p1,
                P2 = p2,
                D = d,
                Lower = lower,
                Upper = upper,
                N = n,
                BitsEmbedded = bitsToEmbed,
                B = b,
                DNew = dNew,
                M = m,
                DeltaP1 = delta1,
                DeltaP2 = delta2,
                P1Raw = p1Raw,
                P2Raw = p2Raw,
                Shift = shift,
                P1New = p1New,
                P2New = p2New,
                VerifyD = Math.Abs(p2New - p1New),
            };
        }

        public static PvdExtractResult Extract(int p1, int p2)
        {
            int d = Math.Abs(p2 - p1);
            var (lower, upper, n) = PvdIntervalTable.Lookup(d);
            int b = d - lower;

            return new PvdExtractResult
            {
                P1 = p1,
                P2 = p2,
                D = d,
                Lower = lower,
                Upper = upper,
                N = n,
                B = b,
                Bits = Convert.ToString(b, 2).PadLeft(n, '0'),
            };
        }
    }
}