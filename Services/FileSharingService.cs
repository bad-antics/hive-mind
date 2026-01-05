using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using HiveMind.Models;

namespace HiveMind.Services
{
    /// <summary>
    /// File Sharing & Command Service - Part of Hive-Mind Command & Control
    /// Copyright (c) 2025 bad-antics Development Team & antX
    /// </summary>
    public class FileSharingService
    {
        private TcpListener? _server;
        private bool _isRunning = false;
        private SecurityService _security;
        
        // Event fired when a Spawn successfully connects
        public event Action<string, string>? SpawnConnected;

        public FileSharingService(SecurityService securityService)
        {
            _security = securityService;
        }

        public async Task<List<SharedResource>> GetExistingShares()
        {
            var shares = new List<SharedResource>();
            
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Share");
                using var collection = searcher.Get();
                
                foreach (ManagementObject share in collection)
                {
                    var name = share["Name"]?.ToString();
                    var path = share["Path"]?.ToString();
                    
                    if (!string.IsNullOrEmpty(name) && !name.EndsWith("$"))
                    {
                        shares.Add(new SharedResource
                        {
                            Name = name,
                            Type = "Folder",
                            Path = path ?? "Unknown"
                        });
                    }
                }
            }
            catch { }
            
            return shares;
        }

        public bool ShareFolder(string folderPath, string shareName)
        {
            try
            {
                using var shareClass = new ManagementClass("Win32_Share");
                var inParams = shareClass.GetMethodParameters("Create");
                inParams["Path"] = folderPath;
                inParams["Name"] = shareName;
                inParams["Type"] = 0; // Disk drive
                inParams["MaximumAllowed"] = null;
                inParams["Description"] = "Shared via Hive-Mind";
                
                var outParams = shareClass.InvokeMethod("Create", inParams, null);
                var returnValue = Convert.ToUInt32(outParams["ReturnValue"]);
                
                return returnValue == 0;
            }
            catch
            {
                return false;
            }
        }

        public bool RemoveShare(string shareName)
        {
            try
            {
                using var searcher = new ManagementObjectSearcher($"SELECT * FROM Win32_Share WHERE Name = '{shareName}'");
                using var collection = searcher.Get();
                
                foreach (ManagementObject share in collection)
                {
                    share.InvokeMethod("Delete", null);
                    return true;
                }
            }
            catch { }
            
            return false;
        }

        public Task StartServerAsync(int port)
        {
            _server = new TcpListener(IPAddress.Any, port);
            _server.Start();
            _isRunning = true;
            
            Console.WriteLine($"[HIVE-MIND] Server started on port {port}");
            System.Diagnostics.Debug.WriteLine($"Server started on port {port}");
            
            // Run server loop in background without blocking
            Task.Run(async () =>
            {
                while (_isRunning)
                {
                    try
                    {
                        Console.WriteLine("[HIVE-MIND] Waiting for connections...");
                        var client = await _server.AcceptTcpClientAsync();
                        Console.WriteLine($"[HIVE-MIND] Client connected from {client.Client.RemoteEndPoint}");
                        Task.Run(() => HandleClient(client));
                    }
                    catch (Exception ex)
                    {
                        if (_isRunning)
                        {
                            Console.WriteLine($"[ERROR] Server accept failed: {ex.Message}");
                        }
                    }
                }
            });
            
            return Task.CompletedTask;
        }

        public void StopServer()
        {
            _isRunning = false;
            _server?.Stop();
        }

        private void HandleClient(TcpClient client)
        {
            var logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HiveMind", "server.log");
            void Log(string msg) { File.AppendAllText(logPath, $"{DateTime.Now:HH:mm:ss} {msg}\n"); }
            
            try
            {
                var remoteEndPoint = client.Client.RemoteEndPoint as IPEndPoint;
                var clientIP = remoteEndPoint?.Address.ToString() ?? "UNKNOWN";
                
                Log($"[CONNECT] Client from {clientIP}");
                System.Diagnostics.Debug.WriteLine($"HandleClient: IP={clientIP}");
                
                using var stream = client.GetStream();
                var buffer = new byte[4096];
                int bytesRead = stream.Read(buffer, 0, buffer.Length);
                
                Log($"[READ] {bytesRead} bytes from {clientIP}");
                System.Diagnostics.Debug.WriteLine($"Bytes read: {bytesRead}");
                
                if (bytesRead > 0)
                {
                    var encrypted = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    Log($"[DECRYPT] Attempting decryption...");
                    var decrypted = _security.Decrypt(encrypted);
                    
                    Log($"[DECRYPT] Result: {(decrypted != null ? "SUCCESS" : "FAILED")}");
                    System.Diagnostics.Debug.WriteLine($"Decrypted: {(decrypted != null ? "SUCCESS" : "FAILED")}");
                    
                    if (decrypted == null)
                    {
                        // Decryption failed - invalid client
                        Log($"[AUTH] FAILED - Decryption failed for {clientIP}");
                        var errorResponse = _security.Encrypt("ERROR: AUTHENTICATION FAILED");
                        var errorBytes = Encoding.UTF8.GetBytes(errorResponse);
                        stream.Write(errorBytes, 0, errorBytes.Length);
                        return;
                    }
                    
                    // Parse decrypted message: AUTH|<token>|<command>
                    var parts = decrypted.Split('|');
                    Log($"[PARSE] Message parts: {parts.Length}, Content: {decrypted}");
                    if (parts.Length < 2)
                    {
                        var errorResponse = _security.Encrypt("ERROR: INVALID MESSAGE FORMAT");
                        var errorBytes = Encoding.UTF8.GetBytes(errorResponse);
                        stream.Write(errorBytes, 0, errorBytes.Length);
                        return;
                    }
                    
                    var authToken = parts[1];
                    Log($"[AUTH] Validating token for {clientIP}...");
                    if (!_security.ValidateAuthentication(clientIP, authToken))
                    {
                        Log($"[AUTH] FAILED - Invalid token for {clientIP}");
                        var errorResponse = _security.Encrypt("ERROR: AUTHENTICATION FAILED - ACCESS DENIED");
                        var errorBytes = Encoding.UTF8.GetBytes(errorResponse);
                        stream.Write(errorBytes, 0, errorBytes.Length);
                        return;
                    }
                    
                    // Authentication successful
                    var sanitizedCommand = _security.SanitizeInput(parts.Length > 2 ? parts[2] : "");
                    var hostname = parts.Length > 3 ? _security.SanitizeInput(parts[3]) : "UNKNOWN";
                    
                    // Log connection for debugging
                    Log($"[SUCCESS] Spawn authenticated: IP={clientIP}, Hostname={hostname}");
                    Console.WriteLine($"[HIVE-MIND] Spawn authenticated: IP={clientIP}, Hostname={hostname}, Parts={parts.Length}");
                    System.Diagnostics.Debug.WriteLine($"Spawn connected: IP={clientIP}, Hostname={hostname}, Parts={parts.Length}");
                    
                    // Notify that spawn connected
                    Console.WriteLine($"[HIVE-MIND] Invoking SpawnConnected event...");
                    Log($"[EVENT] Invoking SpawnConnected event...");
                    SpawnConnected?.Invoke(clientIP, hostname);
                    Console.WriteLine($"[HIVE-MIND] SpawnConnected event invoked");
                    Log($"[EVENT] SpawnConnected event completed");
                    
                    var successMessage = $"HIVE-MIND: AUTHENTICATION SUCCESSFUL. SPAWN CONNECTED. COMMAND: {sanitizedCommand}";
                    var response = _security.Encrypt(successMessage);
                    var responseBytes = Encoding.UTF8.GetBytes(response);
                    stream.Write(responseBytes, 0, responseBytes.Length);
                }
            }
            catch (Exception ex)
            {
                var errorLogPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HiveMind", "server.log");
                File.AppendAllText(errorLogPath, $"{DateTime.Now:HH:mm:ss} [ERROR] {ex.Message}\n{ex.StackTrace}\n");
            }
            finally
            {
                client.Close();
            }
        }
    }
}
