using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace hubw_locker.Services
{
    public static class UnlockCodeService
    {
        private const string DefaultSeed = "0mn1ssa2@25";
        private const string UnlockCodeRegistryValueName = "UnlockCode";
        private const int UnlockCodeLength = 8;
        private static readonly RegistryService registryService = new();

        public static string GenerateUnlockCode()
        {
            // var existingStoredCode = registryService.GetRegistryKey(UnlockCodeRegistryValueName);
            // if (!string.IsNullOrWhiteSpace(existingStoredCode))
            // {
            //     return existingStoredCode;
            // }

            var code = GenerateBase64UnlockCode();
            // var entropy = GetUnlockSeedBytes();
            var entropy = Encoding.UTF8.GetBytes(GetConfiguredSeed());

            var protectedCode = ProtectedData.Protect(
                userData: Encoding.UTF8.GetBytes(code),
                optionalEntropy: entropy,
                scope: DataProtectionScope.LocalMachine);

            var stored = Convert.ToBase64String(protectedCode);
            registryService.SetRegistryKey(UnlockCodeRegistryValueName, stored);
            return stored;
        }

        public static string? GetDecryptedUnlockCode()
        {
            var storedCode = registryService.GetRegistryKey(UnlockCodeRegistryValueName);
            if (string.IsNullOrWhiteSpace(storedCode))
            {
                storedCode = GenerateUnlockCode();
            }

            if (string.IsNullOrWhiteSpace(storedCode))
            {
                return null;
            }

            return TryDecodeAndDecrypt(storedCode, out var decryptedCode) ? decryptedCode : null;
        }

            // private static byte[] GetUnlockSeedBytes()
            // {
            //     return Encoding.UTF8.GetBytes(GetConfiguredSeed());
            // }

        public static bool IsValidUnlockCode(string? enteredCode)
        {
            if (string.IsNullOrWhiteSpace(enteredCode))
            {
                return false;
            }

            var storedCode = registryService.GetRegistryKey(UnlockCodeRegistryValueName);
            if (string.IsNullOrWhiteSpace(storedCode))
            {
                storedCode = GenerateUnlockCode();
            }

            if (string.IsNullOrWhiteSpace(storedCode))
            {
                return false;
            }

            return TryDecodeAndDecrypt(storedCode, out var decryptedCode) &&
                   string.Equals(enteredCode.Trim(), decryptedCode, StringComparison.Ordinal);
        }

        private static bool TryDecodeAndDecrypt(string code, out string decrypted)
        {
            decrypted = string.Empty;

            byte[] protectedBytes;
            try
            {
                protectedBytes = Convert.FromBase64String(NormalizeCode(code));
            }
            catch (FormatException)
            {
                return false;
            }

            var entropy = Encoding.UTF8.GetBytes(GetConfiguredSeed());
            byte[] unprotectedBytes;
            try
            {
                unprotectedBytes = ProtectedData.Unprotect(
                    encryptedData: protectedBytes,
                    optionalEntropy: entropy,
                    scope: DataProtectionScope.LocalMachine);
            }
            catch (CryptographicException)
            {
                return false;
            }

            decrypted = Encoding.UTF8.GetString(unprotectedBytes);
            return true;
        }

        private static string GetConfiguredSeed()
        {
            IConfiguration config = ConfigurationService.BuildConfiguration();
            var seed = config["FreezeOptions:UnlockSeed"];
            return string.IsNullOrWhiteSpace(seed) ? DefaultSeed : seed.Trim();
        }

        private static string GeneratePlaintextUnlockCode()
        {
            return RandomGenerators.CreateRandomPassword(UnlockCodeLength);
        }

        private static string GenerateBase64UnlockCode()
        {
            var plaintextCode = GeneratePlaintextUnlockCode();
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(plaintextCode));
        }

        private static string NormalizeCode(string code)
        {
            return code.Trim().Replace(" ", string.Empty, StringComparison.Ordinal);
        }
    }
}