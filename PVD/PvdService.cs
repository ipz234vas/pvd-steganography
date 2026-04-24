using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace SteganographyPVD
{
    public static class PvdService
    {

        public static PvdEmbedResult EmbedInPair(int p1, int p2, string secretBits)
            => PvdPairProcessor.Embed(p1, p2, secretBits);

        public static PvdExtractResult ExtractFromPair(int p1, int p2)
            => PvdPairProcessor.Extract(p1, p2);

        public static Bitmap EmbedInImage(Bitmap original, string message)
        {
            Bitmap gray = PvdImageProcessor.ToGrayscale(original);
            string bitStream = BuildBitStream(message);
            int capacity = PvdImageProcessor.ComputeCapacityBits(gray);

            if (bitStream.Length > capacity)
                ThrowCapacityExceeded(bitStream.Length, capacity);

            return PvdImageProcessor.EmbedBitStream(gray, bitStream);
        }

        public static string ExtractFromImage(Bitmap stego)
        {
            string header = PvdImageProcessor.ExtractBitStream(stego, bitsNeeded: 32);
            int byteCount = Convert.ToInt32(header, 2);

            if (byteCount is <= 0 or > 10_000_000)
                throw new InvalidOperationException(
                    "Зображення не містить прихованих даних або дані пошкоджено.");

            string payload = PvdImageProcessor.ExtractBitStream(stego, bitsNeeded: 32 + byteCount * 8)[32..];
            return DecodeUtf8(payload, byteCount);
        }

        public static int ComputeCapacityBits(Bitmap gray)
            => PvdImageProcessor.ComputeCapacityBits(gray);

        public static Bitmap ToGrayscale(Bitmap src)
            => PvdImageProcessor.ToGrayscale(src);

        private static string BuildBitStream(string message)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(message);
            return PvdBitHelper.LengthHeader(bytes.Length)
                 + PvdBitHelper.BytesToBitString(bytes);
        }

        private static string DecodeUtf8(string bits, int byteCount)
        {
            byte[] bytes = new byte[byteCount];
            for (int i = 0; i < byteCount; i++)
                bytes[i] = Convert.ToByte(bits.Substring(i * 8, 8), 2);
            return Encoding.UTF8.GetString(bytes);
        }

        private static void ThrowCapacityExceeded(int required, int capacity) =>
            throw new InvalidOperationException(
                $"Повідомлення занадто велике для цього зображення.\n" +
                $"Потрібно: {required} біт\n" +
                $"Ємність зображення: {capacity} біт\n" +
                $"Максимальна довжина повідомлення: ~{(capacity - 32) / 8} байт");
    }
}