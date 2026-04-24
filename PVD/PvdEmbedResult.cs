namespace SteganographyPVD
{
    public sealed class PvdEmbedResult
    {
        public int P1, P2, D, Lower, Upper, N, B, DNew, M, DeltaP1, DeltaP2;
        public int P1Raw, P2Raw;   
        public int Shift;          
        public int P1New, P2New, VerifyD;
        public string BitsEmbedded = "";
    }
}