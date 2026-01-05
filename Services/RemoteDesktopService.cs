using System;
using System.Diagnostics;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;

namespace HiveMind.Services
{
    /// <summary>
    /// Remote Desktop Service - Part of Hive-Mind Command & Control
    /// Copyright (c) 2025 bad-antics Development Team & antX
    /// </summary>
    public class RemoteDesktopService
    {
        public async Task<bool> ConnectRDP(string ipAddress)
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "mstsc.exe",
                        Arguments = $"/v:{ipAddress}",
                        UseShellExecute = true
                    }
                };
                
                process.Start();
                await Task.Delay(1000);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> ConnectVNC(string ipAddress)
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = $"/c start vncviewer.exe {ipAddress}",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };
                
                process.Start();
                await Task.Delay(500);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> ConnectSSH(string ipAddress)
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-NoExit -Command \"ssh {ipAddress}\"",
                        UseShellExecute = true
                    }
                };
                
                process.Start();
                await Task.Delay(500);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> OpenFiles(string ipAddress)
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "explorer.exe",
                        Arguments = $"\\\\{ipAddress}",
                        UseShellExecute = true
                    }
                };
                
                process.Start();
                await Task.Delay(500);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<(bool HasRDP, bool HasVNC, bool HasSSH, bool HasSMB)> DetectServices(string ipAddress)
        {
            var rdp = await TestPort(ipAddress, 3389);
            var vnc = await TestPort(ipAddress, 5900);
            var ssh = await TestPort(ipAddress, 22);
            var smb = await TestPort(ipAddress, 445);
            
            return (rdp, vnc, ssh, smb);
        }

        private async Task<bool> TestPort(string ip, int port)
        {
            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(ip, 100);
                
                if (reply.Status != IPStatus.Success)
                    return false;
                
                using var client = new System.Net.Sockets.TcpClient();
                var result = client.BeginConnect(ip, port, null, null);
                var success = result.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(1));
                
                if (success)
                    client.EndConnect(result);
                
                return success;
            }
            catch
            {
                return false;
            }
        }
    }
}
