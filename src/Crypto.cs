using System;
using System.Security.Cryptography;
using System.Text;

namespace PanelApp
{
    /// Encrypts and authenticates every message between phone and PC.
    /// HMAC-SHA256 in counter mode for secrecy, then HMAC-SHA256 over the result (encrypt-then-MAC),
    /// with separate keys for each direction. The phone gets its key from the QR code, never in clear.
    static class Crypto
    {
        public static byte[] Random(int n)
        {
            var b = new byte[n];
            using (var r = RandomNumberGenerator.Create()) r.GetBytes(b);
            return b;
        }

        public static string B64(byte[] b) { return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_'); }

        public static byte[] UnB64(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            return Convert.FromBase64String(s + new string('=', (4 - s.Length % 4) % 4));
        }

        static byte[] Mac(byte[] key, params byte[][] parts)
        {
            using (var h = new HMACSHA256(key))
            {
                foreach (var p in parts) h.TransformBlock(p, 0, p.Length, null, 0);
                h.TransformFinalBlock(new byte[0], 0, 0);
                return h.Hash;
            }
        }

        static byte[] Sub(byte[] key, string label) { return Mac(key, Encoding.ASCII.GetBytes(label)); }

        static byte[] Mask(byte[] key, byte[] nonce, byte[] data)
        {
            var o = new byte[data.Length];
            using (var h = new HMACSHA256(key))
            {
                var block = new byte[20];
                Buffer.BlockCopy(nonce, 0, block, 0, 16);
                for (int i = 0, n = 0; i < data.Length; i += 32, n++)
                {
                    block[16] = (byte)(n >> 24); block[17] = (byte)(n >> 16); block[18] = (byte)(n >> 8); block[19] = (byte)n;
                    var ks = h.ComputeHash(block);
                    for (int j = 0; j < 32 && i + j < data.Length; j++) o[i + j] = (byte)(data[i + j] ^ ks[j]);
                }
            }
            return o;
        }

        /// Returns null when the message was not made with this key.
        public static byte[] Open(byte[] key, byte[] blob, out byte[] nonce)
        {
            nonce = null;
            if (blob.Length < 48) return null;
            var n = new byte[16]; var ct = new byte[blob.Length - 48]; var mac = new byte[32];
            Buffer.BlockCopy(blob, 0, n, 0, 16);
            Buffer.BlockCopy(blob, 16, ct, 0, ct.Length);
            Buffer.BlockCopy(blob, 16 + ct.Length, mac, 0, 32);
            var want = Mac(Sub(key, "phone-mac"), n, ct);
            int diff = 0;
            for (int i = 0; i < 32; i++) diff |= want[i] ^ mac[i];
            if (diff != 0) return null;
            nonce = n;
            return Mask(Sub(key, "phone-enc"), n, ct);
        }

        /// The reply is tied to the request's nonce, so an old reply can't be passed off as a new one.
        public static byte[] Seal(byte[] key, byte[] requestNonce, byte[] data)
        {
            var n = Random(16);
            var ct = Mask(Sub(key, "pc-enc"), n, data);
            var mac = Mac(Sub(key, "pc-mac"), requestNonce, n, ct);
            var o = new byte[48 + ct.Length];
            Buffer.BlockCopy(n, 0, o, 0, 16);
            Buffer.BlockCopy(ct, 0, o, 16, ct.Length);
            Buffer.BlockCopy(mac, 0, o, 16 + ct.Length, 32);
            return o;
        }
    }
}
