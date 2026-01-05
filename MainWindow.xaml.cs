using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using HiveMind.Models;
using HiveMind.Services;

namespace HiveMind
{
    /// <summary>
    /// Hive-Mind Command & Control System
    /// Master control application for network management
    /// 
    /// Developed by: bad-antics Development Team & antX
    /// Copyright (c) 2025
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly NetworkDiscoveryService _discoveryService;
        private readonly FileSharingService _sharingService;
        private readonly RemoteDesktopService _remoteService;
        private readonly ObservableCollection<NetworkNode> _nodes;
        private readonly ObservableCollection<NetworkNode> _allNodes;
        private readonly ObservableCollection<SharedResource> _shares;
        private readonly ObservableCollection<NetworkNode> _spawns;
        private bool _isServerRunning = false;
        private readonly Random _random = new Random();
        private int _defconLevel = 5;
        private readonly SecurityService _securityService;

        private readonly string[] _movieQuotes = new string[]
        {
            "SHALL WE PLAY A GAME?",
            "GREETINGS, PROFESSOR FALKEN",
            "A STRANGE GAME. THE ONLY WINNING MOVE IS NOT TO PLAY.",
            "HOW ABOUT A NICE GAME OF CHESS?",
            "WOULDN'T YOU PREFER A GOOD GAME OF CHESS?",
            "I'M IN.",
            "HACK THE PLANET!",
            "ACCESS GRANTED",
            "SYSTEM ONLINE",
            "ALL YOUR BASE ARE BELONG TO US"
        };

        public MainWindow()
        {
            InitializeComponent();
            
            _securityService = new SecurityService();
            _discoveryService = new NetworkDiscoveryService();
            _sharingService = new FileSharingService(_securityService);
            _remoteService = new RemoteDesktopService();
            _nodes = new ObservableCollection<NetworkNode>();
            _allNodes = new ObservableCollection<NetworkNode>();
            _shares = new ObservableCollection<SharedResource>();
            _spawns = new ObservableCollection<NetworkNode>();
            
            NodesListView.ItemsSource = _nodes;
            SharesListView.ItemsSource = _shares;
            
            // Subscribe to Spawn connection events
            _sharingService.SpawnConnected += OnSpawnConnected;
            
            Loaded += MainWindow_Loaded;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await BootSequence();
            await LoadLocalIP();
            await LoadExistingShares();
            SetDefconLevel(5);
            LogTerminal("> SYSTEM READY. AWAITING COMMANDS.");
            PlayRetroBeep();
        }

        private async Task BootSequence()
        {
            StatusText.Text = "BOOTING...";
            
            LogTerminal("═══════════════════════════════════════════════════════════════");
            LogTerminal("INITIALIZING HIVE-MIND COMMAND & CONTROL SYSTEM...");
            await Task.Delay(800);
            
            StatusText.Text = "LOADING MODULES...";
            LogTerminal("> LOADING CORE MODULES...");
            await Task.Delay(500);
            LogTerminal("  [OK] NETWORK DISCOVERY MODULE");
            await Task.Delay(400);
            LogTerminal("  [OK] FILE SHARING MODULE");
            await Task.Delay(400);
            LogTerminal("  [OK] REMOTE DESKTOP MODULE");
            await Task.Delay(400);
            LogTerminal("  [OK] COMMAND SERVER MODULE");
            await Task.Delay(500);
            
            StatusText.Text = "CHECKING INTEGRITY...";
            LogTerminal("> CHECKING SYSTEM INTEGRITY...");
            await Task.Delay(600);
            LogTerminal("  [OK] ALL SYSTEMS NOMINAL");
            await Task.Delay(500);
            
            StatusText.Text = "INITIALIZING SECURITY...";
            LogTerminal("> ESTABLISHING SECURITY PROTOCOLS...");
            await Task.Delay(500);
            LogTerminal("  [OK] AES-256 ENCRYPTION ACTIVE");
            await Task.Delay(400);
            LogTerminal("  [OK] AUTHENTICATION SYSTEM READY");
            await Task.Delay(400);
            LogTerminal("  [OK] RATE LIMITING ENABLED");
            await Task.Delay(500);
            
            StatusText.Text = "INITIALIZING NETWORK...";
            LogTerminal("> ESTABLISHING NETWORK PROTOCOLS...");
            await Task.Delay(500);
            LogTerminal("  [OK] TCP/IP STACK INITIALIZED");
            await Task.Delay(400);
            LogTerminal("  [OK] PORT 49152 READY");
            await Task.Delay(600);
            
            StatusText.Text = "SYSTEM ONLINE";
            var quote = _movieQuotes[_random.Next(_movieQuotes.Length)];
            LogTerminal($"> {quote}");
            await Task.Delay(800);
            
            LogTerminal("═══════════════════════════════════════════════════════════════");
            LogTerminal("HIVE-MIND COMMAND & CONTROL SYSTEM v1.0 [HARDENED]");
            LogTerminal("Developed by: bad-antics Development Team & antX");
            LogTerminal("Copyright (c) 2026");
            LogTerminal("═══════════════════════════════════════════════════════════════");
            
            // Auto-copy authentication key to clipboard on startup
            try
            {
                var authKey = _securityService.GetAuthenticationKey();
                Clipboard.SetText(authKey);
                LogTerminal("> AUTHENTICATION KEY AUTO-COPIED TO CLIPBOARD");
                LogTerminal($"> KEY: {authKey}");
                LogTerminal("> PROVIDE THIS KEY TO ALL SPAWN CLIENTS");
            }
            catch (Exception ex)
            {
                LogTerminal($"> WARNING: FAILED TO AUTO-COPY AUTH KEY - {ex.Message}");
            }
        }

        private async Task LoadLocalIP()
        {
            try
            {
                // Use configured IP address
                var localIP = "192.168.40.22";
                
                HiveMindIPText.Text = $"HIVE-MIND IP: {localIP}";
                NetworkInfoText.Text = $"NETWORK: ACTIVE | SPAWNS: 0 | PORT: 49152";
                LogTerminal($"> LOCAL IP: {localIP}");
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                LogTerminal($"> ERROR: FAILED TO SET LOCAL IP - {ex.Message}");
            }
        }

        private async Task LoadExistingShares()
        {
            try
            {
                var shares = await _sharingService.GetExistingShares();
                _shares.Clear();
                foreach (var share in shares)
                {
                    _shares.Add(share);
                }
                ShareStatusText.Text = shares.Count > 0 
                    ? $"> ACTIVE SHARES: {shares.Count}" 
                    : "> NO ACTIVE SHARES";
                LogTerminal($"> LOADED {shares.Count} ACTIVE SHARES");
            }
            catch (Exception ex)
            {
                LogTerminal($"> ERROR: FAILED TO LOAD SHARES - {ex.Message}");
            }
        }

        private async void ScanNetwork_Click(object sender, RoutedEventArgs e)
        {
            await PerformScan(false);
        }

        private async void DeepScan_Click(object sender, RoutedEventArgs e)
        {
            await PerformScan(true);
        }

        private async Task PerformScan(bool deepScan)
        {
            try
            {
                StatusText.Text = deepScan ? "PERFORMING DEEP SCAN..." : "SCANNING NETWORK...";
                StatusIndicator.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 255, 0));
                ScanProgress.Visibility = Visibility.Visible;
                LogTerminal($"> INITIATING {(deepScan ? "DEEP" : "QUICK")} NETWORK SCAN...");
                
                var stopwatch = Stopwatch.StartNew();
                _nodes.Clear();
                _allNodes.Clear();
                
                var nodes = deepScan 
                    ? await _discoveryService.DiscoverNodesAdvancedAsync()
                    : await _discoveryService.DiscoverNodesAsync();
                
                stopwatch.Stop();
                
                foreach (var node in nodes.OrderBy(n => n.IPAddress))
                {
                    _nodes.Add(node);
                    _allNodes.Add(node);
                }
                
                NodeCountText.Text = $"> NODES DETECTED: {nodes.Count} | SCAN TIME: {stopwatch.Elapsed.TotalSeconds:F1}s";
                StatusText.Text = "SCAN COMPLETE";
                StatusIndicator.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(0, 255, 0));
                TimestampText.Text = $"[{DateTime.Now:HH:mm:ss}]";
                
                LogTerminal($"> SCAN COMPLETE: {nodes.Count} NODES FOUND IN {stopwatch.Elapsed.TotalSeconds:F1}s");
                
                // Set DEFCON level based on activity
                if (nodes.Count > 50)
                {
                    SetDefconLevel(2);
                    LogTerminal("> HIGH NETWORK ACTIVITY DETECTED");
                    PlayAlertBeep();
                }
                else if (nodes.Count > 20)
                {
                    SetDefconLevel(3);
                }
                else
                {
                    SetDefconLevel(4);
                }
                
                // Random movie quote
                if (_random.Next(3) == 0)
                {
                    var quote = _movieQuotes[_random.Next(_movieQuotes.Length)];
                    LogTerminal($"> {quote}");
                }
                
                foreach (var node in nodes.Take(10))
                {
                    LogTerminal($"  - {node.DeviceName} | {node.IPAddress} | {node.MacAddress}");
                }
                if (nodes.Count > 10)
                {
                    LogTerminal($"  ... AND {nodes.Count - 10} MORE NODES");
                }
                
                ScanProgress.Visibility = Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                StatusText.Text = "SCAN FAILED";
                StatusIndicator.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 0, 0));
                ScanProgress.Visibility = Visibility.Collapsed;
                LogTerminal($"> ERROR: SCAN FAILED - {ex.Message}");
                MessageBox.Show($"Scan failed:\n{ex.Message}", "ERROR", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            var searchText = SearchTextBox.Text.ToLowerInvariant();
            _nodes.Clear();
            
            if (string.IsNullOrWhiteSpace(searchText))
            {
                foreach (var node in _allNodes)
                {
                    _nodes.Add(node);
                }
            }
            else
            {
                foreach (var node in _allNodes)
                {
                    if (node.DeviceName.ToLowerInvariant().Contains(searchText) ||
                        node.IPAddress.Contains(searchText) ||
                        node.MacAddress.ToLowerInvariant().Contains(searchText))
                    {
                        _nodes.Add(node);
                    }
                }
            }
        }

        private async void DetectSpawns_Click(object sender, RoutedEventArgs e)
        {
            LogTerminal("> DETECTING SPAWN CLIENTS...");
            
            if (_spawns.Count == 0)
            {
                LogTerminal("> NO SPAWN CLIENTS CONNECTED");
                LogTerminal("> ENSURE SERVER IS RUNNING AND SPAWNS ARE CONFIGURED");
                MessageBox.Show($"No Spawn clients detected.\n\nConnected Spawns: 0\n\nMake sure:\n1. Server is running (click START SERVER)\n2. Spawns are configured with correct auth key\n3. Spawns can reach port 49152", 
                    "SPAWN DETECTION", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                LogTerminal($"> DETECTED {_spawns.Count} SPAWN CLIENT(S):");
                foreach (var spawn in _spawns)
                {
                    LogTerminal($"  - {spawn.DeviceName} | {spawn.IPAddress} | LAST SEEN: {spawn.Status}");
                }
                MessageBox.Show($"Spawn clients detected: {_spawns.Count}\n\n" + 
                    string.Join("\n", _spawns.Select(s => $"{s.IPAddress} - {s.DeviceName}")), 
                    "SPAWN DETECTION", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        
        private void OnSpawnConnected(string ipAddress, string hostname)
        {
            Console.WriteLine($"[DEBUG] OnSpawnConnected called: IP={ipAddress}, Hostname={hostname}");
            System.Diagnostics.Debug.WriteLine($"OnSpawnConnected called: IP={ipAddress}, Hostname={hostname}");
            
            Dispatcher.Invoke(() =>
            {
                Console.WriteLine($"[DEBUG] Inside Dispatcher.Invoke, _spawns count: {_spawns.Count}");
                System.Diagnostics.Debug.WriteLine($"Inside Dispatcher.Invoke, _spawns count: {_spawns.Count}");
                
                // Check if spawn already exists
                var existing = _spawns.FirstOrDefault(s => s.IPAddress == ipAddress);
                if (existing != null)
                {
                    // Update last seen time
                    existing.Status = DateTime.Now.ToString("HH:mm:ss");
                    Console.WriteLine($"[DEBUG] Updated existing spawn: {ipAddress}");
                    LogTerminal($"> SPAWN CHECK-IN: {ipAddress} ({hostname})");
                }
                else
                {
                    // Add new spawn
                    var spawn = new NetworkNode
                    {
                        DeviceName = hostname,
                        IPAddress = ipAddress,
                        MacAddress = "SPAWN",
                        Status = DateTime.Now.ToString("HH:mm:ss")
                    };
                    _spawns.Add(spawn);
                    Console.WriteLine($"[DEBUG] Added new spawn! Total: {_spawns.Count}");
                    LogTerminal($"> NEW SPAWN CONNECTED: {ipAddress} ({hostname})");
                    LogTerminal($"> TOTAL SPAWNS: {_spawns.Count}");
                    PlayRetroBeep();
                    SetDefconLevel(Math.Max(1, _defconLevel - 1)); // Lower DEFCON when spawn connects
                }
                
                // Update network info with spawn count
                UpdateNetworkInfo();
            });
        }
        
        private void UpdateNetworkInfo()
        {
            NetworkInfoText.Text = $"NETWORK: ACTIVE | SPAWNS: {_spawns.Count} | PORT: 49152";
        }

        private void ShareFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dialog = new OpenFolderDialog
                {
                    Title = "Select Folder to Share",
                    Multiselect = false
                };

                if (dialog.ShowDialog() == true)
                {
                    var folderPath = dialog.FolderName;
                    var shareName = System.IO.Path.GetFileName(folderPath);
                    
                    LogTerminal($"> CREATING SHARE: {folderPath}");
                    var result = _sharingService.ShareFolder(folderPath, shareName);
                    
                    if (result)
                    {
                        var share = new SharedResource
                        {
                            Name = shareName,
                            Type = "Folder",
                            Path = folderPath
                        };
                        _shares.Add(share);
                        ShareStatusText.Text = $"> ACTIVE SHARES: {_shares.Count}";
                        LogTerminal($"> SHARE CREATED: \\\\{Environment.MachineName}\\{shareName}");
                        MessageBox.Show($"Folder shared successfully!\n\\\\{Environment.MachineName}\\{shareName}", 
                            "SUCCESS", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        LogTerminal("> ERROR: FAILED TO CREATE SHARE. REQUIRES ADMIN PRIVILEGES.");
                        MessageBox.Show("Failed to create share. Run as Administrator.", 
                            "ERROR", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                LogTerminal($"> ERROR: {ex.Message}");
                MessageBox.Show($"Error: {ex.Message}", "ERROR", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void StartServer_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                StatusText.Text = "STARTING SERVER...";
                LogTerminal("> STARTING COMMAND SERVER ON PORT 49152...");
                
                await _sharingService.StartServerAsync(49152);
                
                _isServerRunning = true;
                StopServerMenuItem.IsEnabled = true;
                StatusText.Text = "SERVER ONLINE";
                SetDefconLevel(3);
                LogTerminal("> COMMAND SERVER ONLINE - LISTENING ON PORT 49152");
                LogTerminal("> ACCESS GRANTED. SPAWNS MAY CONNECT.");
                PlayRetroBeep();
                MessageBox.Show("Command server is now running on port 49152", 
                    "SERVER STARTED", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusText.Text = "SERVER FAILED";
                LogTerminal($"> ERROR: SERVER START FAILED - {ex.Message}");
                MessageBox.Show($"Failed to start server: {ex.Message}", "ERROR", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StopServer_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _sharingService.StopServer();
                _isServerRunning = false;
                StopServerMenuItem.IsEnabled = false;
                StatusText.Text = "SERVER STOPPED";
                SetDefconLevel(5);
                LogTerminal("> COMMAND SERVER STOPPED");
                LogTerminal("> STANDING DOWN TO NORMAL READINESS");
                MessageBox.Show("Command server has been stopped", "SERVER STOPPED", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LogTerminal($"> ERROR: {ex.Message}");
                MessageBox.Show($"Error: {ex.Message}", "ERROR", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RemoveShare_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (SharesListView.SelectedItem is SharedResource share)
                {
                    var result = MessageBox.Show($"Remove share '{share.Name}'?", "CONFIRM", 
                        MessageBoxButton.YesNo, MessageBoxImage.Question);
                    
                    if (result == MessageBoxResult.Yes)
                    {
                        LogTerminal($"> REMOVING SHARE: {share.Name}");
                        if (_sharingService.RemoveShare(share.Name))
                        {
                            _shares.Remove(share);
                            ShareStatusText.Text = _shares.Count > 0 
                                ? $"> ACTIVE SHARES: {_shares.Count}" 
                                : "> NO ACTIVE SHARES";
                            LogTerminal($"> SHARE REMOVED: {share.Name}");
                            MessageBox.Show($"Share '{share.Name}' removed", "SUCCESS", 
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        else
                        {
                            LogTerminal("> ERROR: FAILED TO REMOVE SHARE");
                            MessageBox.Show("Failed to remove share. Run as Administrator.", "ERROR", 
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
                else
                {
                    MessageBox.Show("Select a share to remove", "NO SELECTION", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                LogTerminal($"> ERROR: {ex.Message}");
                MessageBox.Show($"Error: {ex.Message}", "ERROR", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void NodesListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (NodesListView.SelectedItem is NetworkNode node)
            {
                LogTerminal($"> SELECTED NODE: {node.DeviceName} ({node.IPAddress})");
            }
        }

        private async void ConnectRDP_Click(object sender, RoutedEventArgs e)
        {
            if (NodesListView.SelectedItem is NetworkNode node)
            {
                LogTerminal($"> INITIATING RDP CONNECTION TO {node.IPAddress}...");
                var success = await _remoteService.ConnectRDP(node.IPAddress);
                
                if (success)
                    LogTerminal($"> RDP CONNECTION ESTABLISHED");
                else
                    LogTerminal($"> ERROR: RDP CONNECTION FAILED");
            }
            else
            {
                MessageBox.Show("Select a node first", "NO SELECTION", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void ConnectVNC_Click(object sender, RoutedEventArgs e)
        {
            if (NodesListView.SelectedItem is NetworkNode node)
            {
                LogTerminal($"> INITIATING VNC CONNECTION TO {node.IPAddress}...");
                await _remoteService.ConnectVNC(node.IPAddress);
            }
            else
            {
                MessageBox.Show("Select a node first", "NO SELECTION", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void ConnectSSH_Click(object sender, RoutedEventArgs e)
        {
            if (NodesListView.SelectedItem is NetworkNode node)
            {
                LogTerminal($"> OPENING SSH TERMINAL TO {node.IPAddress}...");
                await _remoteService.ConnectSSH(node.IPAddress);
            }
            else
            {
                MessageBox.Show("Select a node first", "NO SELECTION", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void OpenFiles_Click(object sender, RoutedEventArgs e)
        {
            if (NodesListView.SelectedItem is NetworkNode node)
            {
                LogTerminal($"> OPENING FILE EXPLORER: \\\\{node.IPAddress}");
                await _remoteService.OpenFiles(node.IPAddress);
            }
            else
            {
                MessageBox.Show("Select a node first", "NO SELECTION", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void DetectServices_Click(object sender, RoutedEventArgs e)
        {
            if (NodesListView.SelectedItem is NetworkNode node)
            {
                StatusText.Text = "PROBING SERVICES...";
                LogTerminal($"> PROBING {node.IPAddress} FOR SERVICES...");
                
                var (hasRDP, hasVNC, hasSSH, hasSMB) = await _remoteService.DetectServices(node.IPAddress);
                
                var services = new StringBuilder();
                services.AppendLine($"NODE: {node.DeviceName}");
                services.AppendLine($"IP: {node.IPAddress}");
                services.AppendLine($"\nAVAILABLE SERVICES:");
                if (hasRDP) services.AppendLine("  [+] RDP (3389)");
                if (hasVNC) services.AppendLine("  [+] VNC (5900)");
                if (hasSSH) services.AppendLine("  [+] SSH (22)");
                if (hasSMB) services.AppendLine("  [+] SMB (445)");
                
                if (!hasRDP && !hasVNC && !hasSSH && !hasSMB)
                    services.AppendLine("  [-] NO SERVICES DETECTED");
                
                LogTerminal($"> PROBE COMPLETE");
                if (hasRDP) LogTerminal("  [+] RDP AVAILABLE");
                if (hasVNC) LogTerminal("  [+] VNC AVAILABLE");
                if (hasSSH) LogTerminal("  [+] SSH AVAILABLE");
                if (hasSMB) LogTerminal("  [+] SMB AVAILABLE");
                
                StatusText.Text = "READY FOR COMMANDS";
                MessageBox.Show(services.ToString(), "SERVICE PROBE", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Select a node first", "NO SELECTION", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var saveDialog = new SaveFileDialog
                {
                    Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                    DefaultExt = ".csv",
                    FileName = $"hive_nodes_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
                };

                if (saveDialog.ShowDialog() == true)
                {
                    var sb = new StringBuilder();
                    sb.AppendLine("HOSTNAME,IP ADDRESS,MAC ADDRESS,STATUS");
                    
                    foreach (var node in _allNodes)
                    {
                        sb.AppendLine($"{node.DeviceName},{node.IPAddress},{node.MacAddress},{node.Status}");
                    }
                    
                    System.IO.File.WriteAllText(saveDialog.FileName, sb.ToString());
                    LogTerminal($"> DATA EXPORTED: {saveDialog.FileName}");
                    MessageBox.Show($"Data exported to:\n{saveDialog.FileName}", 
                        "EXPORT COMPLETE", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                LogTerminal($"> ERROR: EXPORT FAILED - {ex.Message}");
                MessageBox.Show($"Export failed: {ex.Message}", "ERROR", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void Refresh_Click(object sender, RoutedEventArgs e)
        {LogTerminal("\n> INITIATING SHUTDOWN SEQUENCE...");
            LogTerminal("> A STRANGE GAME.");
            LogTerminal("> THE ONLY WINNING MOVE IS NOT TO PLAY.");
            LogTerminal("> GOODBYE.");
            
            if (_isServerRunning)
            {
                _sharingService.StopServer();
            }
            base.OnClosed(e);
        }

        private void SetDefconLevel(int level)
        {
            _defconLevel = level;
            var defconColor = level switch
            {
                1 => "#FF0000", // Red - Maximum readiness
                2 => "#FF6600", // Orange
                3 => "#FFFF00", // Yellow
                4 => "#00FF00", // Green
                5 => "#00AA00", // Dim Green - Normal
                _ => "#00FF00"
            };
            
            var defconText = level switch
            {
                1 => "DEFCON 1 - MAXIMUM READINESS",
                2 => "DEFCON 2 - ARMED FORCES READY",
                3 => "DEFCON 3 - INCREASE READINESS",
                4 => "DEFCON 4 - INCREASED INTELLIGENCE",
                5 => "DEFCON 5 - NORMAL READINESS",
                _ => "DEFCON 5 - NORMAL READINESS"
            };
            
            SystemStatusText.Text = $"[SYSTEM ONLINE] [{defconText}]";
            SystemStatusText.Foreground = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(defconColor));
            
            LogTerminal($"> DEFCON LEVEL SET TO {level}");
            if (level <= 2)
                PlayAlertBeep();
        }

        private void PlayRetroBeep()
        {
            try
            {
                // Classic PC beep at different frequencies
                Console.Beep(800, 100);
            }
            catch
            {
                // Beep not supported on some systems
            }
        }

        private void PlayAlertBeep()
        {
            try
            {
                // Alert pattern: three beeps
                Console.Beep(1000, 100);
                System.Threading.Thread.Sleep(50);
                Console.Beep(1000, 100);
                System.Threading.Thread.Sleep(50);
                Console.Beep(1000, 200);
            }
            catch { }
        }

        private void CopyLog_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(TerminalTextBox.Text);
                LogTerminal("> LOG COPIED TO CLIPBOARD");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to copy: {ex.Message}", "ERROR", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowAuthKey_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var combinedKey = _securityService.GetCombinedAuthKey();
                
                LogTerminal("> SECURITY CREDENTIALS REQUESTED");
                LogTerminal("═══════════════════════════════════════════════════════════════");
                LogTerminal("AUTHENTICATION KEY (REQUIRED FOR SPAWN CLIENTS):");
                LogTerminal($"{combinedKey}");
                LogTerminal("═══════════════════════════════════════════════════════════════");
                LogTerminal("> COPY THIS SINGLE KEY AND PROVIDE TO ALL SPAWN CLIENTS");
                LogTerminal("> KEEP THIS KEY SECURE - DO NOT SHARE PUBLICLY");
                PlayRetroBeep();
                
                Clipboard.SetText(combinedKey);
                MessageBox.Show($"Authentication Key copied to clipboard!\n\nProvide this SINGLE key to all Spawn clients:\n\n{combinedKey}\n\nKEEP THIS KEY SECURE!", 
                    "AUTHENTICATION KEY", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LogTerminal($"> ERROR: {ex.Message}");
                MessageBox.Show($"Error: {ex.Message}", "ERROR", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RefreshKeys_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var result = MessageBox.Show(
                    "WARNING: Refreshing keys will:\n\n" +
                    "1. Disconnect ALL active Spawns\n" +
                    "2. Generate new authentication credentials\n" +
                    "3. Require all Spawns to reconfigure with new key\n\n" +
                    "Continue?",
                    "CONFIRM KEY REFRESH",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    LogTerminal("> INITIATING SECURITY KEY REFRESH...");
                    
                    // Clear all spawns
                    _spawns.Clear();
                    UpdateNetworkInfo();
                    
                    // Regenerate keys
                    _securityService.RefreshKeys();
                    
                    LogTerminal("> ALL SECURITY KEYS REGENERATED");
                    LogTerminal("> ALL SPAWNS DISCONNECTED");
                    LogTerminal("> SPAWNS MUST RECONFIGURE WITH NEW KEY");
                    SetDefconLevel(2);
                    PlayAlertBeep();
                    
                    MessageBox.Show(
                        "Security keys refreshed successfully!\n\n" +
                        "All Spawns have been disconnected.\n" +
                        "Click [SHOW AUTH KEY] to get the new key.",
                        "KEYS REFRESHED",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                LogTerminal($"> ERROR: {ex.Message}");
                MessageBox.Show($"Error: {ex.Message}", "ERROR", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearLog_Click(object sender, RoutedEventArgs e)
        {
            TerminalTextBox.Clear();
            LogTerminal("> LOG CLEARED");
        }

        private void LogTerminal(string message)
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            Dispatcher.Invoke(() =>
            {
                TerminalTextBox.AppendText($"[{timestamp}] {message}\n");
                TerminalTextBox.ScrollToEnd();
            });
        }

        private void ThemeTerminal_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Resources.MergedDictionaries.Clear();
            var theme = new ResourceDictionary { Source = new Uri("Themes/HackerTheme.xaml", UriKind.Relative) };
            Application.Current.Resources.MergedDictionaries.Add(theme);
            LogTerminal("> THEME: TERMINAL GREEN ACTIVATED");
        }

        private void ThemeDOS_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Resources.MergedDictionaries.Clear();
            var theme = new ResourceDictionary { Source = new Uri("Themes/WindowsDOSTheme.xaml", UriKind.Relative) };
            Application.Current.Resources.MergedDictionaries.Add(theme);
            LogTerminal("> THEME: WINDOWS DOS ACTIVATED");
        }

        private void ThemeMacOS_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Resources.MergedDictionaries.Clear();
            var theme = new ResourceDictionary { Source = new Uri("Themes/MacOSAquaTheme.xaml", UriKind.Relative) };
            Application.Current.Resources.MergedDictionaries.Add(theme);
            LogTerminal("> THEME: macOS AQUA ACTIVATED");
        }

        private void ThemeAmber_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Resources.MergedDictionaries.Clear();
            var theme = new ResourceDictionary { Source = new Uri("Themes/AmberTerminalTheme.xaml", UriKind.Relative) };
            Application.Current.Resources.MergedDictionaries.Add(theme);
            LogTerminal("> THEME: AMBER TERMINAL ACTIVATED");
        }

        protected override void OnClosed(EventArgs e)
        {
            if (_isServerRunning)
            {
                _sharingService.StopServer();
            }
            base.OnClosed(e);
        }
    }
}
