namespace SteganographyPVD
{
    internal static class PvdIntervalTable
    {
        public static readonly IReadOnlyList<(int Lower, int Upper)> Entries = new[]
        {
            (  0,   7),
            (  8,  15),
            ( 16,  31),
            ( 32,  63),
            ( 64, 127),
            (128, 255),
        };

        public static int ComputeBits(int lower, int upper)
            => (int)Math.Log2(upper - lower + 1);

        public static (int Lower, int Upper, int Bits) Lookup(int d)
        {
            foreach (var (l, u) in Entries)
                if (d >= l && d <= u)
                    return (l, u, ComputeBits(l, u));

            var (lastL, lastU) = Entries[^1];
            return (lastL, lastU, ComputeBits(lastL, lastU));
        }
    }
}