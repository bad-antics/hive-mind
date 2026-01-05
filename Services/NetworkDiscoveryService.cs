using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HiveMind.Models;

namespace HiveMind.Services
{
    /// <summary>
    /// Network Discovery Service - Part of Hive-Mind Command & Control
    /// Copyright (c) 2025 bad-antics Development Team & antX
    /// </summary>
    public class NetworkDiscoveryService
    {
        public async Task<List<NetworkNode>> DiscoverNodesAsync()
        {
            var nodes = new List<NetworkNode>();
            var localIP = GetLocalIP();
            var subnet = GetSubnet(localIP);

            var tasks = new List<Task<NetworkNode?>>();
            for (int i = 1; i < 255; i++)
            {
                string ip = $"{subnet}.{i}";
                tasks.Add(PingAndDiscoverAsync(ip));
            }

            var results = await Task.WhenAll(tasks);
            nodes.AddRange(results.Where(n => n != null)!);
            
            return nodes;
        }

        public async Task<List<NetworkNode>> DiscoverNodesAdvancedAsync()
        {
            var nodes = new List<NetworkNode>();
            
            // Combine ping scan with ARP cache
            var pingNodes = await DiscoverNodesAsync();
            var arpNodes = await GetNodesFromArpCache();
            
            // Merge results
            foreach (var node in pingNodes)
            {
                if (!nodes.Any(n => n.IPAddress == node.IPAddress))
                    nodes.Add(node);
            }
            
            foreach (var node in arpNodes)
            {
                if (!nodes.Any(n => n.IPAddress == node.IPAddress))
                    nodes.Add(node);
            }
            
            return nodes;
        }

        private async Task<NetworkNode?> PingAndDiscoverAsync(string ip)
        {
            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(ip, 500);
                
                if (reply.Status == IPStatus.Success)
                {
                    var hostName = await GetHostNameAsync(ip);
                    var macAddress = GetMacFromArpTable(ip);
                    
                    return new NetworkNode
                    {
                        DeviceName = hostName,
                        IPAddress = ip,
                        MacAddress = macAddress,
                        Status = "Active",
                        IsOnline = true
                    };
                }
            }
            catch { }
            
            return null;
        }

        private async Task<List<NetworkNode>> GetNodesFromArpCache()
        {
            var nodes = new List<NetworkNode>();
            
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "arp",
                        Arguments = "-a",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };
                
                process.Start();
                var output = await process.StandardOutput.ReadToEndAsync();
                await process.WaitForExitAsync();
                
                var regex = new Regex(@"(\d+\.\d+\.\d+\.\d+)\s+([\da-fA-F]{2}[:-]){5}([\da-fA-F]{2})");
                var matches = regex.Matches(output);
                
                foreach (Match match in matches)
                {
                    var ip = match.Groups[1].Value;
                    var mac = match.Value.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)[1];
                    
                    if (!ip.EndsWith(".255") && !ip.EndsWith(".0"))
                    {
                        var hostName = await GetHostNameAsync(ip);
                        nodes.Add(new NetworkNode
                        {
                            DeviceName = hostName,
                            IPAddress = ip,
                            MacAddress = mac,
                            Status = "ARP Cache",
                            IsOnline = true
                        });
                    }
                }
            }
            catch { }
            
            return nodes;
        }

        private string GetMacFromArpTable(string ip)
        {
            try
            {
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "arp",
                        Arguments = $"-a {ip}",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };
                
                process.Start();
                var output = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                
                var regex = new Regex(@"([\da-fA-F]{2}[:-]){5}([\da-fA-F]{2})");
                var match = regex.Match(output);
                
                if (match.Success)
                    return match.Value;
            }
            catch { }
            
            return "Unknown";
        }

        private async Task<string> GetHostNameAsync(string ip)
        {
            try
            {
                var hostEntry = await Dns.GetHostEntryAsync(ip);
                return hostEntry.HostName;
            }
            catch
            {
                return ip;
            }
        }

        private string GetLocalIP()
        {
            var host = Dns.GetHostEntry(Dns.GetHostName());
            return host.AddressList
                .FirstOrDefault(ip => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                ?.ToString() ?? "127.0.0.1";
        }

        private string GetSubnet(string ip)
        {
            var parts = ip.Split('.');
            return $"{parts[0]}.{parts[1]}.{parts[2]}";
        }
    }
}
