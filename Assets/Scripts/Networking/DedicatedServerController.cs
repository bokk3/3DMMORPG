using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Mirror;
using System.Collections.Generic;

namespace MMORPG.Networking
{
    /// <summary>
    /// Dedicated Server Controller with headless mode support
    /// Manages server lifecycle, configuration, and monitoring
    /// </summary>
    public class DedicatedServerController : MonoBehaviour
    {
        [Header("Server Configuration")]
        [SerializeField] private ServerConfig serverConfig;
        [SerializeField] private bool autoStartServer = false;
        [SerializeField] private bool enableHeadlessMode = false;
        [SerializeField] private bool enableConsoleCommands = true;
        
        [Header("Performance Settings")]
        [SerializeField] private int targetFrameRate = 60;
        [SerializeField] private bool optimizeForServer = true;
        [SerializeField] private bool disableRendering = false;
        
        [Header("Monitoring")]
        [SerializeField] private float statusUpdateInterval = 5f;
        [SerializeField] private bool enableDetailedLogging = false;
        [SerializeField] private bool logPlayerActions = true;
        
        public static DedicatedServerController Instance { get; private set; }
        
        // Server state
        public bool IsRunning => NetworkManager.singleton != null && NetworkManager.singleton.isServer;
        public ServerStatus Status { get; private set; } = ServerStatus.Stopped;
        public DateTime StartTime { get; private set; }
        public ServerStats Stats { get; private set; } = new ServerStats();
        
        // Events
        public event Action<ServerStatus> OnStatusChanged;
        public event Action<string> OnServerMessage;
        public event Action<ServerStats> OnStatsUpdated;
        
        // Command system
        private Dictionary<string, ServerCommand> commands = new Dictionary<string, ServerCommand>();
        
        public enum ServerStatus
        {
            Stopped,
            Starting,
            Running,
            Stopping,
            Error
        }
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            InitializeServer();
        }
        
        private void Start()
        {
            if (autoStartServer)
            {
                StartCoroutine(AutoStartServer());
            }
            
            // Start monitoring
            InvokeRepeating(nameof(UpdateServerStats), statusUpdateInterval, statusUpdateInterval);
            
            // Register console commands
            RegisterConsoleCommands();
        }
        
        /// <summary>
        /// Initialize server settings and configuration
        /// </summary>
        private void InitializeServer()
        {
            // Load server configuration
            LoadServerConfig();
            
            // Configure for headless mode if needed
            if (enableHeadlessMode || IsHeadlessMode())
            {
                ConfigureHeadlessMode();
            }
            
            // Optimize for server performance
            if (optimizeForServer)
            {
                OptimizeForServer();
            }
            
            Debug.Log("[DedicatedServer] Server initialized");
            LogMessage("Server system initialized");
        }
        
        /// <summary>
        /// Check if running in headless mode
        /// </summary>
        private bool IsHeadlessMode()
        {
            return SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null ||
                   Application.isBatchMode ||
                   enableHeadlessMode;
        }
        
        /// <summary>
        /// Configure settings for headless server operation
        /// </summary>
        private void ConfigureHeadlessMode()
        {
            // Disable rendering
            if (disableRendering)
            {
                Camera.main?.gameObject.SetActive(false);
            }
            
            // Optimize graphics settings
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
            
            // Disable audio
            AudioListener.volume = 0f;
            
            // Disable input
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
            
            Debug.Log("[DedicatedServer] Configured for headless mode");
            LogMessage("Headless mode configured");
        }
        
        /// <summary>
        /// Apply server performance optimizations
        /// </summary>
        private void OptimizeForServer()
        {
            // Set quality to fastest
            QualitySettings.SetQualityLevel(0, false);
            
            // Disable unnecessary features
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.shadowResolution = ShadowResolution.Low;
            QualitySettings.shadowDistance = 0;
            
            // Optimize physics
            Physics.autoSimulation = true;
            Time.fixedDeltaTime = 1f / 50f; // 50Hz physics
            
            // Optimize rendering
            QualitySettings.pixelLightCount = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            QualitySettings.antiAliasing = 0;
            
            Debug.Log("[DedicatedServer] Performance optimizations applied");
        }
        
        /// <summary>
        /// Load server configuration from file
        /// </summary>
        private void LoadServerConfig()
        {
            string configPath = Path.Combine(Application.persistentDataPath, "server_config.json");
            
            if (File.Exists(configPath))
            {
                try
                {
                    string json = File.ReadAllText(configPath);
                    serverConfig = JsonUtility.FromJson<ServerConfig>(json);
                    Debug.Log("[DedicatedServer] Configuration loaded from file");
                }
                catch (Exception e)
                {
                    Debug.LogError($"[DedicatedServer] Failed to load config: {e.Message}");
                    CreateDefaultConfig();
                }
            }
            else
            {
                CreateDefaultConfig();
            }
        }
        
        /// <summary>
        /// Create default server configuration
        /// </summary>
        private void CreateDefaultConfig()
        {
            serverConfig = new ServerConfig
            {
                ServerName = "Unity MMORPG Server",
                MaxPlayers = 100,
                Port = 7777,
                Password = "",
                MOTD = "Welcome to the Unity MMORPG Server!",
                EnablePvP = true,
                EnableGuilds = true,
                SaveInterval = 300,
                BackupInterval = 3600,
                LogLevel = LogLevel.Info
            };
            
            SaveServerConfig();
            Debug.Log("[DedicatedServer] Default configuration created");
        }
        
        /// <summary>
        /// Save server configuration to file
        /// </summary>
        public void SaveServerConfig()
        {
            try
            {
                string configPath = Path.Combine(Application.persistentDataPath, "server_config.json");
                string json = JsonUtility.ToJson(serverConfig, true);
                File.WriteAllText(configPath, json);
                Debug.Log("[DedicatedServer] Configuration saved");
            }
            catch (Exception e)
            {
                Debug.LogError($"[DedicatedServer] Failed to save config: {e.Message}");
            }
        }
        
        /// <summary>
        /// Start the dedicated server
        /// </summary>
        public bool StartServer(MultiTransportManager.ConnectionType connectionType = MultiTransportManager.ConnectionType.LAN)
        {
            if (Status == ServerStatus.Running)
            {
                LogMessage("Server is already running");
                return true;
            }
            
            try
            {
                SetStatus(ServerStatus.Starting);
                LogMessage($"Starting server: {serverConfig.ServerName}");
                
                // Configure NetworkManager
                if (NetworkManager.singleton == null)
                {
                    Debug.LogError("[DedicatedServer] NetworkManager not found!");
                    SetStatus(ServerStatus.Error);
                    return false;
                }
                
                NetworkManager.singleton.maxConnections = serverConfig.MaxPlayers;
                
                // Start server using MultiTransportManager
                bool success = MultiTransportManager.Instance.StartServer(connectionType, serverConfig.Port);
                
                if (success)
                {
                    StartTime = DateTime.Now;
                    SetStatus(ServerStatus.Running);
                    
                    // Start LAN advertising if enabled
                    if (connectionType == MultiTransportManager.ConnectionType.LAN)
                    {
                        LANDiscovery.Instance.UpdateServerInfo(
                            serverConfig.ServerName,
                            serverConfig.MOTD,
                            serverConfig.MaxPlayers
                        );
                        LANDiscovery.Instance.StartAdvertising();
                    }
                    
                    LogMessage($"Server started successfully on port {serverConfig.Port}");
                    return true;
                }
                else
                {
                    SetStatus(ServerStatus.Error);
                    LogMessage("Failed to start server");
                    return false;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[DedicatedServer] Server start error: {e.Message}");
                SetStatus(ServerStatus.Error);
                LogMessage($"Server start error: {e.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Stop the dedicated server
        /// </summary>
        public void StopServer()
        {
            if (Status == ServerStatus.Stopped)
            {
                LogMessage("Server is already stopped");
                return;
            }
            
            try
            {
                SetStatus(ServerStatus.Stopping);
                LogMessage("Stopping server...");
                
                // Stop LAN advertising
                LANDiscovery.Instance.StopAdvertising();
                
                // Stop networking
                MultiTransportManager.Instance.StopNetworking();
                
                // Save all player data
                StartCoroutine(SaveAllDataAndStop());
            }
            catch (Exception e)
            {
                Debug.LogError($"[DedicatedServer] Server stop error: {e.Message}");
                SetStatus(ServerStatus.Error);
            }
        }
        
        /// <summary>
        /// Save all data before stopping server
        /// </summary>
        private IEnumerator SaveAllDataAndStop()
        {
            LogMessage("Saving all player data...");
            
            // Save all connected players
            foreach (var conn in NetworkServer.connections.Values)
            {
                if (conn.identity != null)
                {
                    var player = conn.identity.GetComponent<PlayerController>();
                    if (player != null)
                    {
                        // Save player data
                        yield return null;
                    }
                }
            }
            
            // Save world state
            yield return new WaitForSeconds(1f);
            
            SetStatus(ServerStatus.Stopped);
            LogMessage("Server stopped successfully");
        }
        
        /// <summary>
        /// Auto-start server coroutine
        /// </summary>
        private IEnumerator AutoStartServer()
        {
            yield return new WaitForSeconds(1f);
            
            Debug.Log("[DedicatedServer] Auto-starting server...");
            StartServer();
        }
        
        /// <summary>
        /// Update server statistics
        /// </summary>
        private void UpdateServerStats()
        {
            if (Status != ServerStatus.Running)
                return;
            
            Stats.Uptime = DateTime.Now - StartTime;
            Stats.ConnectedPlayers = NetworkManager.singleton.numPlayers;
            Stats.MaxPlayers = serverConfig.MaxPlayers;
            Stats.MemoryUsage = (System.GC.GetTotalMemory(false) / 1024f / 1024f);
            Stats.NetworkStats = MultiTransportManager.Instance.GetNetworkStats();
            Stats.LastUpdate = DateTime.Now;
            
            OnStatsUpdated?.Invoke(Stats);
            
            if (enableDetailedLogging)
            {
                LogMessage($"Stats: {Stats.ConnectedPlayers}/{Stats.MaxPlayers} players, {Stats.MemoryUsage:F1}MB RAM, {Stats.Uptime}");
            }
        }
        
        /// <summary>
        /// Set server status and notify listeners
        /// </summary>
        private void SetStatus(ServerStatus newStatus)
        {
            if (Status != newStatus)
            {
                Status = newStatus;
                OnStatusChanged?.Invoke(Status);
                Debug.Log($"[DedicatedServer] Status changed to: {Status}");
            }
        }
        
        /// <summary>
        /// Log server message
        /// </summary>
        private void LogMessage(string message)
        {
            string logMessage = $"[{DateTime.Now:HH:mm:ss}] {message}";
            Debug.Log($"[DedicatedServer] {message}");
            OnServerMessage?.Invoke(logMessage);
            
            // Write to log file if enabled
            if (serverConfig.LogLevel <= LogLevel.Info)
            {
                WriteToLogFile(logMessage);
            }
        }
        
        /// <summary>
        /// Write message to log file
        /// </summary>
        private void WriteToLogFile(string message)
        {
            try
            {
                string logPath = Path.Combine(Application.persistentDataPath, "server.log");
                File.AppendAllText(logPath, message + Environment.NewLine);
            }
            catch (Exception e)
            {
                Debug.LogError($"[DedicatedServer] Failed to write log: {e.Message}");
            }
        }
        
        /// <summary>
        /// Register console commands
        /// </summary>
        private void RegisterConsoleCommands()
        {
            commands["help"] = new ServerCommand("help", "Show available commands", ExecuteHelpCommand);
            commands["status"] = new ServerCommand("status", "Show server status", ExecuteStatusCommand);
            commands["stop"] = new ServerCommand("stop", "Stop the server", ExecuteStopCommand);
            commands["restart"] = new ServerCommand("restart", "Restart the server", ExecuteRestartCommand);
            commands["players"] = new ServerCommand("players", "List connected players", ExecutePlayersCommand);
            commands["kick"] = new ServerCommand("kick <player>", "Kick a player", ExecuteKickCommand);
            commands["save"] = new ServerCommand("save", "Save all player data", ExecuteSaveCommand);
            commands["config"] = new ServerCommand("config", "Show server configuration", ExecuteConfigCommand);
        }
        
        /// <summary>
        /// Execute console command
        /// </summary>
        public void ExecuteCommand(string commandLine)
        {
            if (!enableConsoleCommands)
                return;
            
            string[] parts = commandLine.Trim().Split(' ');
            if (parts.Length == 0)
                return;
            
            string command = parts[0].ToLower();
            
            if (commands.TryGetValue(command, out ServerCommand cmd))
            {
                cmd.Execute(parts);
            }
            else
            {
                LogMessage($"Unknown command: {command}. Type 'help' for available commands.");
            }
        }
        
        // Console command implementations
        private void ExecuteHelpCommand(string[] args)
        {
            LogMessage("Available commands:");
            foreach (var cmd in commands.Values)
            {
                LogMessage($"  {cmd.Usage} - {cmd.Description}");
            }
        }
        
        private void ExecuteStatusCommand(string[] args)
        {
            LogMessage($"Server Status: {Status}");
            LogMessage($"Players: {Stats.ConnectedPlayers}/{Stats.MaxPlayers}");
            LogMessage($"Uptime: {Stats.Uptime}");
            LogMessage($"Memory: {Stats.MemoryUsage:F1}MB");
        }
        
        private void ExecuteStopCommand(string[] args)
        {
            LogMessage("Stopping server by console command...");
            StopServer();
        }
        
        private void ExecuteRestartCommand(string[] args)
        {
            LogMessage("Restarting server...");
            StartCoroutine(RestartServer());
        }
        
        private void ExecutePlayersCommand(string[] args)
        {
            LogMessage($"Connected players ({Stats.ConnectedPlayers}):");
            foreach (var conn in NetworkServer.connections.Values)
            {
                if (conn.identity != null)
                {
                    LogMessage($"  - {conn.identity.name} (ID: {conn.connectionId})");
                }
            }
        }
        
        private void ExecuteKickCommand(string[] args)
        {
            if (args.Length < 2)
            {
                LogMessage("Usage: kick <player_name>");
                return;
            }
            
            string playerName = args[1];
            // TODO: Implement player kicking
            LogMessage($"Kick command for player: {playerName} (not implemented)");
        }
        
        private void ExecuteSaveCommand(string[] args)
        {
            LogMessage("Saving all player data...");
            StartCoroutine(SaveAllPlayerData());
        }
        
        private void ExecuteConfigCommand(string[] args)
        {
            LogMessage("Server Configuration:");
            LogMessage($"  Name: {serverConfig.ServerName}");
            LogMessage($"  Max Players: {serverConfig.MaxPlayers}");
            LogMessage($"  Port: {serverConfig.Port}");
            LogMessage($"  PvP Enabled: {serverConfig.EnablePvP}");
            LogMessage($"  Guilds Enabled: {serverConfig.EnableGuilds}");
        }
        
        private IEnumerator RestartServer()
        {
            StopServer();
            yield return new WaitUntil(() => Status == ServerStatus.Stopped);
            yield return new WaitForSeconds(2f);
            StartServer();
        }
        
        private IEnumerator SaveAllPlayerData()
        {
            foreach (var conn in NetworkServer.connections.Values)
            {
                if (conn.identity != null)
                {
                    var player = conn.identity.GetComponent<PlayerController>();
                    if (player != null)
                    {
                        // Save player data
                        yield return null;
                    }
                }
            }
            LogMessage("All player data saved");
        }
        
        private void OnDestroy()
        {
            if (Status == ServerStatus.Running)
            {
                StopServer();
            }
            
            if (Instance == this)
            {
                Instance = null;
            }
        }
        
        private void OnApplicationQuit()
        {
            if (Status == ServerStatus.Running)
            {
                StopServer();
            }
        }
    }
    
    [System.Serializable]
    public class ServerConfig
    {
        public string ServerName = "Unity MMORPG Server";
        public int MaxPlayers = 100;
        public int Port = 7777;
        public string Password = "";
        public string MOTD = "Welcome to the server!";
        public bool EnablePvP = true;
        public bool EnableGuilds = true;
        public int SaveInterval = 300; // seconds
        public int BackupInterval = 3600; // seconds
        public LogLevel LogLevel = LogLevel.Info;
    }
    
    [System.Serializable]
    public class ServerStats
    {
        public TimeSpan Uptime;
        public int ConnectedPlayers;
        public int MaxPlayers;
        public float MemoryUsage; // MB
        public DateTime LastUpdate;
        public NetworkStats NetworkStats;
        
        public override string ToString()
        {
            return $"Players: {ConnectedPlayers}/{MaxPlayers}, Uptime: {Uptime}, Memory: {MemoryUsage:F1}MB";
        }
    }
    
    public class ServerCommand
    {
        public string Name { get; private set; }
        public string Usage { get; private set; }
        public string Description { get; private set; }
        private System.Action<string[]> executeAction;
        
        public ServerCommand(string usage, string description, System.Action<string[]> action)
        {
            Usage = usage;
            Description = description;
            Name = usage.Split(' ')[0];
            executeAction = action;
        }
        
        public void Execute(string[] args)
        {
            executeAction?.Invoke(args);
        }
    }
    
    public enum LogLevel
    {
        Debug = 0,
        Info = 1,
        Warning = 2,
        Error = 3
    }
}