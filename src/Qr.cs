using System;
using System.Collections.Generic;
using System.Text;

namespace PanelApp
{
    /// Small QR encoder: byte mode, error correction M, versions 4 and 5 (up to 84 characters).
    static class Qr
    {
        public static bool[,] Encode(string text)
        {
            var bytes = Encoding.ASCII.GetBytes(text);
            int v = bytes.Length <= 62 ? 4 : 5;
            if (bytes.Length > 84) throw new ArgumentException("Too long for this QR code.");
            int perBlock = v == 4 ? 32 : 43, ecc = v == 4 ? 18 : 24, size = 17 + 4 * v;
            var bits = new List<bool>();
            Action<int, int> put = (val, n) => { for (int i = n - 1; i >= 0; i--) bits.Add((val >> i & 1) == 1); };
            put(4, 4); put(bytes.Length, 8);
            foreach (var b in bytes) put(b, 8);
            put(0, Math.Min(4, perBlock * 16 - bits.Count));
            while (bits.Count % 8 != 0) bits.Add(false);
            for (int p = 0; bits.Count < perBlock * 16; p++) put(p % 2 == 0 ? 0xEC : 0x11, 8);
            var blocks = new byte[2][]; var checks = new byte[2][];
            for (int k = 0; k < 2; k++)
            {
                blocks[k] = new byte[perBlock];
                for (int i = 0; i < perBlock * 8; i++) if (bits[k * perBlock * 8 + i]) blocks[k][i / 8] |= (byte)(0x80 >> i % 8);
                checks[k] = Ecc(blocks[k], ecc);
            }
            var stream = new List<byte>();
            for (int i = 0; i < perBlock; i++) { stream.Add(blocks[0][i]); stream.Add(blocks[1][i]); }
            for (int i = 0; i < ecc; i++) { stream.Add(checks[0][i]); stream.Add(checks[1][i]); }

            var m = new bool[size, size]; var used = new bool[size, size];
            Action<int, int, bool> set = (x, y, on) => { if (x >= 0 && y >= 0 && x < size && y < size) { m[x, y] = on; used[x, y] = true; } };
            foreach (var c in new[] { new[] { 3, 3 }, new[] { size - 4, 3 }, new[] { 3, size - 4 } })
                for (int dx = -4; dx <= 4; dx++) for (int dy = -4; dy <= 4; dy++)
                    { int r = Math.Max(Math.Abs(dx), Math.Abs(dy)); set(c[0] + dx, c[1] + dy, r != 2 && r != 4); }
            for (int i = 8; i < size - 8; i++) { set(i, 6, i % 2 == 0); set(6, i, i % 2 == 0); }
            int a = size - 7;
            for (int dx = -2; dx <= 2; dx++) for (int dy = -2; dy <= 2; dy++) set(a + dx, a + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
            // Format information: level M (00), mask 0
            int f = 0, rem = 0;
            for (int i = 0; i < 10; i++) rem = rem << 1 ^ (rem >> 9) * 0x537;
            f = (0 << 10 | rem) ^ 0x5412;
            Func<int, bool> fb = i => (f >> i & 1) == 1;
            for (int i = 0; i <= 5; i++) set(8, i, fb(i));
            set(8, 7, fb(6)); set(8, 8, fb(7)); set(7, 8, fb(8));
            for (int i = 9; i < 15; i++) set(14 - i, 8, fb(i));
            for (int i = 0; i < 8; i++) set(size - 1 - i, 8, fb(i));
            for (int i = 8; i < 15; i++) set(8, size - 15 + i, fb(i));
            set(8, size - 8, true);

            int bit = 0;
            for (int right = size - 1; right >= 1; right -= 2)
            {
                if (right == 6) right = 5;
                for (int vert = 0; vert < size; vert++)
                    for (int j = 0; j < 2; j++)
                    {
                        int x = right - j; bool up = (right + 1 & 2) == 0; int y = up ? size - 1 - vert : vert;
                        if (used[x, y]) continue;
                        bool on = bit < stream.Count * 8 && (stream[bit / 8] >> 7 - bit % 8 & 1) == 1;
                        bit++;
                        m[x, y] = on ^ (x + y) % 2 == 0;
                    }
            }
            return m;
        }

        static int Mul(int x, int y)
        {
            int z = 0;
            for (int i = 7; i >= 0; i--) { z = z << 1 ^ (z >> 7) * 0x11D; z ^= (y >> i & 1) * x; }
            return z & 0xFF;
        }

        static byte[] Ecc(byte[] data, int degree)
        {
            var gen = new int[degree]; gen[degree - 1] = 1; int root = 1;
            for (int i = 0; i < degree; i++)
            {
                for (int j = 0; j < degree; j++) { gen[j] = Mul(gen[j], root); if (j + 1 < degree) gen[j] ^= gen[j + 1]; }
                root = Mul(root, 2);
            }
            var res = new byte[degree];
            foreach (var b in data)
            {
                int factor = b ^ res[0];
                Array.Copy(res, 1, res, 0, degree - 1); res[degree - 1] = 0;
                for (int i = 0; i < degree; i++) res[i] ^= (byte)Mul(gen[i], factor);
            }
            return res;
        }
    }
}
