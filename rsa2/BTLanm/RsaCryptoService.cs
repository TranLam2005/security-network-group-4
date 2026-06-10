using System;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace BTLANM
{
    public class RsaManualService : IDisposable
    {
        private BigInteger _p, _q, _n, _phi, _e, _d;
        private bool _disposed = false;
        private bool _keysGenerated = false;

        // ==================== TẠO SỐ NGUYÊN TỐ LỚN (256 / 512 BIT) ====================
        public (BigInteger p, BigInteger q) GenerateRandomPrimes(int bitLength = 256)
        {
            BigInteger p = GenerateLargePrime(bitLength);
            BigInteger q;
            do
            {
                q = GenerateLargePrime(bitLength);
            } while (p == q);

            return (p, q);
        }

        private BigInteger GenerateLargePrime(int bitLength)
        {
            int byteLength = bitLength / 8;
            byte[] bytes = new byte[byteLength + 1]; // +1 byte để đảm bảo luôn là số dương

            using (var rng = RandomNumberGenerator.Create())
            {
                while (true)
                {
                    rng.GetBytes(bytes);
                    bytes[byteLength] = 0; // Đặt byte cuối cùng = 0 để BigInteger luôn dương
                    bytes[byteLength - 1] |= 0x80; // Bật bit cao nhất để đảm bảo đủ độ dài bit
                    bytes[0] |= 1; // Bật bit thấp nhất để đảm bảo là số lẻ

                    BigInteger p = new BigInteger(bytes);

                    if (IsPrime(p)) return p;
                }
            }
        }

        // ==================== KIỂM TRA SỐ NGUYÊN TỐ (MILLER-RABIN) ====================
        public static bool IsPrime(BigInteger source, int certainty = 10)
        {
            if (source == 2 || source == 3) return true;
            if (source < 2 || source % 2 == 0) return false;

            BigInteger d = source - 1;
            int s = 0;

            while (d % 2 == 0)
            {
                d /= 2;
                s += 1;
            }

            using (var rng = RandomNumberGenerator.Create())
            {
                byte[] bytes = new byte[source.GetByteCount()];
                BigInteger a;

                for (int i = 0; i < certainty; i++)
                {
                    do
                    {
                        rng.GetBytes(bytes);
                        bytes[bytes.Length - 1] &= 0x7F; // Đảm bảo số dương
                        a = new BigInteger(bytes);
                    }
                    while (a < 2 || a >= source - 2);

                    BigInteger x = BigInteger.ModPow(a, d, source);
                    if (x == 1 || x == source - 1) continue;

                    for (int r = 1; r < s; r++)
                    {
                        x = BigInteger.ModPow(x, 2, source);
                        if (x == 1) return false;
                        if (x == source - 1) break;
                    }

                    if (x != source - 1) return false;
                }
            }
            return true;
        }

        // ==================== TOÁN HỌC ====================
        private BigInteger GetGCD(BigInteger a, BigInteger b)
        {
            while (b != 0) { BigInteger temp = b; b = a % b; a = temp; }
            return a;
        }

        private BigInteger GetInverseModulo(BigInteger e, BigInteger phi)
        {
            BigInteger t = 0, newT = 1;
            BigInteger r = phi, newR = e;

            while (newR != 0)
            {
                BigInteger quotient = r / newR;
                BigInteger tempT = t; t = newT; newT = tempT - quotient * newT;
                BigInteger tempR = r; r = newR; newR = tempR - quotient * newR;
            }

            if (r > 1) return -1;
            if (t < 0) t += phi;
            return t;
        }

        // ==================== TẠO KHÓA ====================
        public (BigInteger e, BigInteger d, BigInteger n) GenerateKeys(BigInteger p, BigInteger q)
        {
            if (!IsPrime(p)) throw new ArgumentException("P không phải số nguyên tố.");
            if (!IsPrime(q)) throw new ArgumentException("Q không phải số nguyên tố.");
            if (p == q) throw new ArgumentException("P và Q phải khác nhau.");

            _p = p; _q = q;
            _n = _p * _q;
            _phi = (_p - 1) * (_q - 1);

            _e = 65537; // Khóa public E tiêu chuẩn
            if (GetGCD(_e, _phi) != 1)
            {
                _e = 3;
                while (_e < _phi && GetGCD(_e, _phi) != 1) _e += 2;
            }

            _d = GetInverseModulo(_e, _phi);
            if (_d == -1) throw new InvalidOperationException("Không tính được D. Thử lại.");

            _keysGenerated = true;
            return (_e, _d, _n);
        }

        public void ResetKeys()
        {
            _p = _q = _n = _phi = _e = _d = 0;
            _keysGenerated = false;
        }

        // ==================== KÝ ====================
        public string SignHash(string hexHash)
        {
            if (!_keysGenerated)
                throw new InvalidOperationException("Chưa tạo cặp khóa!");

            var parts = new System.Collections.Generic.List<string>();
            foreach (char c in hexHash)
            {
                BigInteger m = Convert.ToInt32(c.ToString(), 16);
                BigInteger s = BigInteger.ModPow(m, _d, _n);
                parts.Add(s.ToString());
            }
            return string.Join("-", parts);
        }

        // ==================== XÁC NHẬN ====================
        public bool VerifySignature(string plainText, string signatureStr, BigInteger pubE, BigInteger pubN)
        {
            byte[] inputBytes = Encoding.UTF8.GetBytes(plainText.Trim());
            byte[] hashBytes = SHA256.HashData(inputBytes);
            string computedHex = BytesToHex(hashBytes);

            string cleanSig = signatureStr.Replace("\r", "").Replace("\n", "").Trim();
            string[] segments = cleanSig.Split('-');

            var sb = new StringBuilder();
            foreach (string seg in segments)
            {
                if (string.IsNullOrWhiteSpace(seg)) continue;
                BigInteger sigVal = BigInteger.Parse(seg.Trim());
                BigInteger m = BigInteger.ModPow(sigVal, pubE, pubN);
                sb.Append(((int)m).ToString("x1"));
            }
            string recoveredHex = sb.ToString();

            return computedHex == recoveredHex;
        }

        // ==================== TIỆN ÍCH ====================
        public static string ComputeSHA256Hex(string text)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(text.Trim());
            byte[] hash = SHA256.HashData(bytes);
            return BytesToHex(hash);
        }

        private static string BytesToHex(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes) sb.Append(b.ToString("x2"));
            return sb.ToString();
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                ResetKeys();
                _disposed = true;
            }
            GC.SuppressFinalize(this);
        }
    }
}