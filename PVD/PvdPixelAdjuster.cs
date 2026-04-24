internal static class PvdPixelAdjuster
{
    public static (int P1New, int P2New, int M, int Delta1, int Delta2, int P1Raw, int P2Raw, int Shift)
        Adjust(int p1, int p2, int dNew, int dOld)
    {
        int m = dNew - dOld;
        if (m == 0) return (p1, p2, 0, 0, 0, p1, p2, 0);

        int absM = Math.Abs(m);
        int delta1 = absM / 2;
        int delta2 = (absM + 1) / 2;

        int dirSign = Math.Sign(m);
        int p2Dir = p2 >= p1 ? +1 : -1;

        int p1Raw = p1 - dirSign * p2Dir * delta1;
        int p2Raw = p2 + dirSign * p2Dir * delta2;

        (int p1New, int p2New, int shift) = ShiftToRange(p1Raw, p2Raw);

        return (p1New, p2New, m, delta1, delta2, p1Raw, p2Raw, shift);
    }

    private static (int P1, int P2, int Shift) ShiftToRange(int p1, int p2)
    {
        int low = Math.Min(p1, p2);
        int high = Math.Max(p1, p2);

        int shift = 0;
        if (low < 0) shift = -low;
        if (high > 255) shift = 255 - high;

        return (p1 + shift, p2 + shift, shift);
    }
}