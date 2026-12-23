using System;
using System.Text;
using UnityEngine;

namespace FacilityEscape
{
    // The monitor's IPv4 URLs fit in a single version 3-M block (42 UTF-8 bytes).
    public static class MonitorQr
    {
        const int Size = 29, Margin = 4, Data = 44, Parity = 26;

        public static Texture2D Create(string url)
        {
            byte[] payload = Encoding.UTF8.GetBytes(url);
            if (payload.Length > Data - 2) throw new ArgumentException("Monitor URL exceeds QR capacity");
            var words = new byte[Data + Parity];
            int bit = 0;
            void Write(int value, int count)
            {
                for (int i = count - 1; i >= 0; i--, bit++)
                    words[bit / 8] |= (byte)(((value >> i) & 1) << (7 - bit % 8));
            }
            Write(4, 4);
            Write(payload.Length, 8);
            foreach (byte b in payload) Write(b, 8);
            Write(0, 4);
            for (int i = 0; bit < Data * 8; i++) Write(i % 2 == 0 ? 236 : 17, 8);
            AppendParity(words);

            var dark = new bool[Size, Size];
            var reserved = new bool[Size, Size];
            void Mark(int x, int y, bool fill)
            {
                if (x < 0 || x >= Size || y < 0 || y >= Size) return;
                reserved[x,y] = true;
                dark[x,y] = fill;
            }
            void Target(int x, int y, int radius)
            {
                for (int dx = -radius; dx <= radius; dx++)
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        int r = Math.Max(Math.Abs(dx), Math.Abs(dy));
                        Mark(x + dx, y + dy, radius == 4 ? r != 2 && r != 4 : r != 1);
                    }
            }
            for (int i = 0; i < Size; i++)
            {
                Mark(i, 6, i % 2 == 0);
                Mark(6, i, i % 2 == 0);
            }
            Target(3,3,4);
            Target(Size-4,3,4);
            Target(3,Size-4,4);
            Target(Size-7,Size-7,2);

            // Both copies of the format bits for error correction M and mask 0.
            for (int i = 0; i < 15; i++)
            {
                bool b = (0x5412 & (1 << i)) != 0;
                if (i < 8) Mark(8, i < 6 ? i : i + 1, b);
                else Mark(i == 8 ? 7 : 14 - i, 8, b);
                if (i < 8) Mark(Size - 1 - i, 8, b);
                else Mark(8, Size - 15 + i, b);
            }
            Mark(8, Size-8, true);
            bit = 0;
            bool up = true;
            for (int right = Size - 1; right > 0; right -= 2)
            {
                if (right == 6) right--;
                for (int j = 0; j < Size; j++)
                {
                    int y = up ? Size - 1 - j : j;
                    for (int x = right; x >= right - 1; x--)
                    {
                        if (reserved[x,y]) continue;
                        bool b = bit < words.Length * 8 && (words[bit / 8] & (128 >> (bit % 8))) != 0;
                        dark[x,y] = b ^ ((x + y) % 2 == 0);
                        bit++;
                    }
                }
                up = !up;
            }

            int side = Size + 2 * Margin;
            var texture = new Texture2D(side, side, TextureFormat.RGB24, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    bool ink = x >= Margin && y >= Margin && x < side - Margin && y < side - Margin &&
                        dark[x - Margin, y - Margin];
                    texture.SetPixel(x, side - 1 - y, ink ? Color.black : Color.white);
                }
            texture.Apply(false);
            return texture;
        }

        // QR Reed-Solomon error correction in GF(256).
        static int Multiply(int a, int b)
        {
            int product = 0;
            while (b > 0)
            {
                if ((b & 1) != 0) product ^= a;
                a <<= 1;
                if (a >= 256) a ^= 0x11d;
                b >>= 1;
            }
            return product;
        }

        static void AppendParity(byte[] words)
        {
            var generator = new int[Parity + 1];
            generator[0] = 1;
            int root = 1;
            for (int i = 0; i < Parity; i++)
            {
                for (int j = i + 1; j > 0; j--)
                    generator[j] ^= Multiply(generator[j - 1], root);
                root = Multiply(root, 2);
            }
            var work = (byte[])words.Clone();
            for (int i = 0; i < Data; i++)
                for (int j = 1; j <= Parity; j++)
                    work[i + j] ^= (byte)Multiply(generator[j], work[i]);
            Array.Copy(work, Data, words, Data, Parity);
        }
    }
}