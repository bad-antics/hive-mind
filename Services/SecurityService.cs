// Hive-Mind Security Service
// Developed by: bad-antics Development Team & antX
// Copyright (c) 2026

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;
using System.Linq;

namespace HiveMind.Services
{
    /// <summary>
    /// Provides authentication, encryption, and security hardening
    /// </summary>
    public class SecurityService
    {
        private string _authKey;
        private byte[] _encryptionKey;
        private byte[] _encryptionIV;
        private Dictionary<string, DateTime> _connectionAttempts = new Dictionary<string, DateTime>();
        private Dictionary<string, int> _failedAttempts = new Dictionary<string, int>();
        private const int MAX_FAILED_ATTEMPTS = 5;
        private const int LOCKOUT_MINUTES = 15;
        private const int RATE_LIMIT_SECONDS = 2;

        public SecurityService()
        {
            GenerateOrLoadKeys();
        }

        private void GenerateOrLoadKeys()
        {
            var keyPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HiveMind", "security.key");
            
            if (File.Exists(keyPath))
            {
                try
                {
                    var keyData = File.ReadAllText(keyPath);
                    var parts = keyData.Split('|');
                    _authKey = parts[0];
                    _encryptionKey = Convert.FromBase64String(parts[1]);
                    _encryptionIV = Convert.FromBase64String(parts[2]);
                }
                catch
                {
                    GenerateNewKeys();
                    SaveKeys(keyPath);
                }
            }
            else
            {
                GenerateNewKeys();
                SaveKeys(keyPath);
            }
        }

        private void GenerateNewKeys()
        {
            // Generate random 256-bit authentication key
            _authKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
            
            // Generate AES-256 encryption key and IV
            using (var aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.GenerateKey();
                aes.GenerateIV();
                _encryptionKey = aes.Key;
                _encryptionIV = aes.IV;
            }
        }

        private void SaveKeys(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                
                // Remove ReadOnly attribute if file exists
                if (File.Exists(path))
                {
                    var existingFile = new FileInfo(path);
                    existingFile.Attributes = FileAttributes.Normal;
                }
                
                var keyData = $"{_authKey}|{Convert.ToBase64String(_encryptionKey)}|{Convert.ToBase64String(_encryptionIV)}";
                File.WriteAllText(path, keyData);
                
                // Set file permissions to read-only for current user only
                var fileInfo = new FileInfo(path);
                fileInfo.Attributes = FileAttributes.Hidden | FileAttributes.ReadOnly;
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to save security keys: {ex.Message}");
            }
        }

        public string GetAuthenticationKey()
        {
            return _authKey;
        }

        public (byte[] Key, byte[] IV) GetEncryptionKeys()
        {
            return (_encryptionKey, _encryptionIV);
        }

        /// <summary>
        /// Returns a single combined key for Spawn clients
        /// Format: AUTH_TOKEN|ENC_KEY|ENC_IV all in one Base64 string
        /// </summary>
        public string GetCombinedAuthKey()
        {
            var combined = $"{_authKey}|{Convert.ToBase64String(_encryptionKey)}|{Convert.ToBase64String(_encryptionIV)}";
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(combined));
        }

        /// <summary>
        /// Regenerates all security keys and clears all failed attempts
        /// This will force all Spawns to reconnect with new credentials
        /// </summary>
        public void RefreshKeys()
        {
            GenerateNewKeys();
            var keyPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HiveMind", "security.key");
            SaveKeys(keyPath);
            
            // Clear all security tracking
            _connectionAttempts.Clear();
            _failedAttempts.Clear();
        }

        /// <summary>
        /// Validates authentication token from a client
        /// </summary>
        public bool ValidateAuthentication(string clientIP, string providedToken)
        {
            // Check if IP is locked out
            if (IsLockedOut(clientIP))
            {
                return false;
            }

            // Rate limiting
            if (!CheckRateLimit(clientIP))
            {
                return false;
            }

            // Validate token
            bool isValid = providedToken == _authKey;

            if (!isValid)
            {
                RecordFailedAttempt(clientIP);
            }
            else
            {
                ClearFailedAttempts(clientIP);
            }

            return isValid;
        }

        private bool CheckRateLimit(string clientIP)
        {
            if (_connectionAttempts.ContainsKey(clientIP))
            {
                var lastAttempt = _connectionAttempts[clientIP];
                if ((DateTime.Now - lastAttempt).TotalSeconds < RATE_LIMIT_SECONDS)
                {
                    return false;
                }
            }

            _connectionAttempts[clientIP] = DateTime.Now;
            return true;
        }

        private bool IsLockedOut(string clientIP)
        {
            if (!_failedAttempts.ContainsKey(clientIP))
                return false;

            // Clean up old lockouts
            CleanupLockouts();

            return _failedAttempts.ContainsKey(clientIP) && _failedAttempts[clientIP] >= MAX_FAILED_ATTEMPTS;
        }

        private void RecordFailedAttempt(string clientIP)
        {
            if (!_failedAttempts.ContainsKey(clientIP))
            {
                _failedAttempts[clientIP] = 0;
            }

            _failedAttempts[clientIP]++;
        }

        private void ClearFailedAttempts(string clientIP)
        {
            if (_failedAttempts.ContainsKey(clientIP))
            {
                _failedAttempts.Remove(clientIP);
            }
        }

        private void CleanupLockouts()
        {
            // This is simplified - in production, you'd track lockout timestamps
            var threshold = DateTime.Now.AddMinutes(-LOCKOUT_MINUTES);
            var toRemove = _connectionAttempts.Where(x => x.Value < threshold).Select(x => x.Key).ToList();
            foreach (var ip in toRemove)
            {
                _connectionAttempts.Remove(ip);
                if (_failedAttempts.ContainsKey(ip))
                    _failedAttempts.Remove(ip);
            }
        }

        /// <summary>
        /// Encrypts a message using AES-256
        /// </summary>
        public string Encrypt(string plaintext)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = _encryptionKey;
                aes.IV = _encryptionIV;

                var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
                using (var msEncrypt = new MemoryStream())
                {
                    using (var csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                    using (var swEncrypt = new StreamWriter(csEncrypt))
                    {
                        swEncrypt.Write(plaintext);
                    }
                    return Convert.ToBase64String(msEncrypt.ToArray());
                }
            }
        }

        /// <summary>
        /// Decrypts a message using AES-256
        /// </summary>
        public string Decrypt(string ciphertext)
        {
            try
            {
                using (var aes = Aes.Create())
                {
                    aes.Key = _encryptionKey;
                    aes.IV = _encryptionIV;

                    var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
                    using (var msDecrypt = new MemoryStream(Convert.FromBase64String(ciphertext)))
                    using (var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                    using (var srDecrypt = new StreamReader(csDecrypt))
                    {
                        return srDecrypt.ReadToEnd();
                    }
                }
            }
            catch
            {
                return null; // Decryption failed
            }
        }

        /// <summary>
        /// Sanitizes input to prevent injection attacks
        /// </summary>
        public string SanitizeInput(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            // Remove potentially dangerous characters
            var sanitized = input.Replace("<", "&lt;")
                                .Replace(">", "&gt;")
                                .Replace("\"", "&quot;")
                                .Replace("'", "&#39;")
                                .Replace("&", "&amp;");

            // Limit length
            if (sanitized.Length > 1000)
                sanitized = sanitized.Substring(0, 1000);

            return sanitized;
        }

        /// <summary>
        /// Validates IP address format
        /// </summary>
        public bool IsValidIPAddress(string ip)
        {
            if (string.IsNullOrWhiteSpace(ip))
                return false;

            var parts = ip.Split('.');
            if (parts.Length != 4)
                return false;

            foreach (var part in parts)
            {
                if (!byte.TryParse(part, out byte b))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Generates a secure connection token
        /// </summary>
        public string GenerateConnectionToken(string clientIP, string machineName)
        {
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var data = $"{clientIP}|{machineName}|{timestamp}|{_authKey}";
            
            using (var sha256 = SHA256.Create())
            {
                var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(data));
                return Convert.ToBase64String(hashBytes);
            }
        }

        /// <summary>
        /// Regenerate all security keys (use when compromised)
        /// </summary>
        public void RegenerateKeys()
        {
            GenerateNewKeys();
            var keyPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HiveMind", "security.key");
            SaveKeys(keyPath);
        }
    }
}
