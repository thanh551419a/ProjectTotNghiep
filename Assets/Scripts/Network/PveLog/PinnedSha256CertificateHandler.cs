#if UNITY_5_3_OR_NEWER
using System;
using System.Security.Cryptography;
using UnityEngine.Networking;

namespace Network.PveLog
{
    /// <summary>
    /// Enforces strict X.509 SHA-256 certificate fingerprint pinning for the self-signed TLS
    /// endpoint on pve-log-server (https://103.77.208.216:8443) across Windows & Android IL2CPP.
    /// Never bypasses TLS validation globally and rejects any certificate whose SHA-256 DER digest
    /// does not match the configured 32-byte fingerprint in constant time.
    /// </summary>
    public sealed class PinnedSha256CertificateHandler : CertificateHandler
    {
        private const int Sha256ByteLength = 32;
        private readonly byte[] expectedHashBytes;

        public PinnedSha256CertificateHandler(string expectedSha256Hex)
        {
            expectedHashBytes = TryParseSha256Hex(expectedSha256Hex);
        }

        public bool HasValidConfiguredPin =>
            expectedHashBytes != null && expectedHashBytes.Length == Sha256ByteLength;

        protected override bool ValidateCertificate(byte[] certificateData)
        {
            if (!HasValidConfiguredPin || certificateData == null || certificateData.Length == 0)
            {
                return false;
            }

            byte[] actualHash;
            using (SHA256 sha256 = SHA256.Create())
            {
                actualHash = sha256.ComputeHash(certificateData);
            }

            if (actualHash == null || actualHash.Length != Sha256ByteLength)
            {
                return false;
            }

            // Constant-time comparison
            int diff = 0;
            for (int i = 0; i < Sha256ByteLength; i++)
            {
                diff |= actualHash[i] ^ expectedHashBytes[i];
            }
            return diff == 0;
        }

        public static byte[] TryParseSha256Hex(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
            {
                return null;
            }

            Span<char> clean = stackalloc char[64];
            int count = 0;
            for (int i = 0; i < hex.Length; i++)
            {
                char c = hex[i];
                if (c == ':' || c == '-' || char.IsWhiteSpace(c))
                {
                    continue;
                }
                if (!IsHexChar(c) || count >= 64)
                {
                    return null;
                }
                clean[count++] = c;
            }

            if (count != 64)
            {
                return null;
            }

            byte[] bytes = new byte[Sha256ByteLength];
            for (int i = 0; i < Sha256ByteLength; i++)
            {
                int hi = HexValue(clean[i * 2]);
                int lo = HexValue(clean[i * 2 + 1]);
                if (hi < 0 || lo < 0) return null;
                bytes[i] = (byte)((hi << 4) | lo);
            }
            return bytes;
        }

        private static bool IsHexChar(char c) =>
            (c >= '0' && c <= '9') ||
            (c >= 'a' && c <= 'f') ||
            (c >= 'A' && c <= 'F');

        private static int HexValue(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'f') return c - 'a' + 10;
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }
    }
}
#endif
