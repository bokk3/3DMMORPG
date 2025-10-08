using UnityEngine;
using Mirror;
using System.IO;
using System;

namespace MMORPG.Networking
{
    /// <summary>
    /// Cross-platform networking configuration for Windows, Linux, Mac, and WebGL
    /// Handles platform-specific network settings and optimizations
    /// </summary>
    public class PlatformNetworkConfig : MonoBehaviour
    {
        [Header("Platform Detection")]
        [SerializeField] private bool autoConfigureOnStart = true;
        [SerializeField] private bool logPlatformInfo = true;
        
        [Header("Platform-Specific Settings")]
        [SerializeField] private WindowsConfig windowsConfig;
        [SerializeField] private LinuxConfig linuxConfig;
        [SerializeField] private MacConfig macConfig;
        [SerializeField] private WebGLConfig webglConfig;
        [SerializeField] private MobileConfig mobileConfig;
        
        [Header("General Network Settings")]
        [SerializeField] private int defaultSendRate = 20;
        [SerializeField] private int defaultSyncRate = 10;
        [SerializeField] private float defaultTimeout = 30f;
        
        public static PlatformNetworkConfig Instance { get; private set; }
        
        public RuntimePlatform CurrentPlatform => Application.platform;
        public bool IsServer => NetworkManager.singleton != null && NetworkManager.singleton.isServer;
        public bool IsClient => NetworkManager.singleton != null && NetworkManager.singleton.isClient;
        public bool IsHeadless => SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
        
        // Platform capabilities
        public bool SupportsRelay => CurrentPlatform != RuntimePlatform.WebGLPlayer;
        public bool SupportsLAN => CurrentPlatform != RuntimePlatform.WebGLPlayer;
        public bool SupportsDirectConnection => CurrentPlatform != RuntimePlatform.WebGLPlayer;
        public bool RequiresWebSocket => CurrentPlatform == RuntimePlatform.WebGLPlayer;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        
        private void Start()
        {
            if (autoConfigureOnStart)
            {
                ConfigureForCurrentPlatform();
            }
        }
        
        /// <summary>
        /// Configure networking for the current platform
        /// </summary>
        public void ConfigureForCurrentPlatform()
        {
            if (logPlatformInfo)
            {
                LogPlatformInfo();
            }
            
            switch (CurrentPlatform)
            {
                case RuntimePlatform.WindowsPlayer:
                case RuntimePlatform.WindowsEditor:
                    ConfigureWindows();
                    break;
                    
                case RuntimePlatform.LinuxPlayer:
                case RuntimePlatform.LinuxEditor:
                    ConfigureLinux();
                    break;
                    
                case RuntimePlatform.OSXPlayer:
                case RuntimePlatform.OSXEditor:
                    ConfigureMac();
                    break;
                    
                case RuntimePlatform.WebGLPlayer:
                    ConfigureWebGL();
                    break;
                    
                case RuntimePlatform.Android:
                case RuntimePlatform.IPhonePlayer:
                    ConfigureMobile();
                    break;
                    
                default:
                    ConfigureDefault();
                    break;
            }
            
            // Apply general optimizations
            ApplyGeneralOptimizations();
            
            Debug.Log($"[PlatformNetworkConfig] Configured for {CurrentPlatform}");
        }
        
        /// <summary>
        /// Configure networking for Windows
        /// </summary>
        private void ConfigureWindows()
        {
            var config = windowsConfig ?? new WindowsConfig();
            
            // Windows-specific optimizations
            SetNetworkSettings(config.SendRate, config.SyncRate, config.Timeout);
            
            // Configure transports
            ConfigureKCPTransport(config.KCPConfig);
            ConfigureTelepathyTransport(config.TelepathyConfig);
            
            // Windows supports all networking features
            if (MultiTransportManager.Instance != null)
            {
                // Set optimal transport based on usage
                if (IsHeadless)
                {
                    // Dedicated server - prioritize performance
                    MultiTransportManager.Instance.SetConnectionType(MultiTransportManager.ConnectionType.Online);
                }
            }
            
            // Performance optimizations for Windows
            if (IsHeadless)
            {
                OptimizeForDedicatedServer();
            }
            
            Debug.Log("[PlatformNetworkConfig] Windows configuration applied");
        }
        
        /// <summary>
        /// Configure networking for Linux
        /// </summary>
        private void ConfigureLinux()
        {
            var config = linuxConfig ?? new LinuxConfig();
            
            // Linux-specific optimizations
            SetNetworkSettings(config.SendRate, config.SyncRate, config.Timeout);
            
            // Configure transports
            ConfigureKCPTransport(config.KCPConfig);
            ConfigureTelepathyTransport(config.TelepathyConfig);
            
            // Linux server optimizations
            if (IsHeadless)
            {
                OptimizeForDedicatedServer();
                
                // Linux-specific server optimizations
                Application.targetFrameRate = config.ServerFrameRate;
                
                // Disable unnecessary systems
                AudioListener.volume = 0f;
                
                // Set process priority (if supported)
                try
                {
                    System.Diagnostics.Process.GetCurrentProcess().PriorityClass = 
                        System.Diagnostics.ProcessPriorityClass.High;
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[PlatformNetworkConfig] Could not set process priority: {e.Message}");
                }
            }
            
            Debug.Log("[PlatformNetworkConfig] Linux configuration applied");
        }
        
        /// <summary>
        /// Configure networking for Mac
        /// </summary>
        private void ConfigureMac()
        {
            var config = macConfig ?? new MacConfig();
            
            // Mac-specific optimizations
            SetNetworkSettings(config.SendRate, config.SyncRate, config.Timeout);
            
            // Configure transports
            ConfigureKCPTransport(config.KCPConfig);
            ConfigureTelepathyTransport(config.TelepathyConfig);
            
            // Mac may have different firewall settings
            if (LANDiscovery.Instance != null)
            {
                // Mac may need different broadcast settings
                LANDiscovery.Instance.enabled = config.EnableLANDiscovery;
            }
            
            // Mac-specific network optimizations
            if (config.OptimizeForBattery && Application.isMobilePlatform)
            {
                // Reduce network activity to save battery
                SetNetworkSettings(10, 5, 60f);
            }
            
            Debug.Log("[PlatformNetworkConfig] Mac configuration applied");
        }
        
        /// <summary>
        /// Configure networking for WebGL
        /// </summary>
        private void ConfigureWebGL()
        {
            var config = webglConfig ?? new WebGLConfig();
            
            // WebGL has significant limitations
            SetNetworkSettings(config.SendRate, config.SyncRate, config.Timeout);
            
            // WebGL can only be a client, never a server
            if (NetworkManager.singleton != null)
            {
                // Disable server hosting UI elements
                var ui = MultiplayerUI.Instance;
                if (ui != null)
                {
                    // Hide host options in UI
                    Debug.Log("[PlatformNetworkConfig] WebGL: Hiding server hosting options");
                }
            }
            
            // Disable LAN discovery (not supported in WebGL)
            if (LANDiscovery.Instance != null)
            {
                LANDiscovery.Instance.enabled = false;
            }
            
            // WebGL must use WebSocket transport
            ConfigureWebSocketTransport(config);
            
            // WebGL performance optimizations
            Application.targetFrameRate = config.TargetFrameRate;
            
            // Reduce network overhead for web browsers
            if (NetworkManager.singleton != null)
            {
                NetworkManager.singleton.sendRate = Mathf.Min(NetworkManager.singleton.sendRate, 15);
            }
            
            Debug.Log("[PlatformNetworkConfig] WebGL configuration applied");
        }
        
        /// <summary>
        /// Configure networking for mobile platforms
        /// </summary>
        private void ConfigureMobile()
        {
            var config = mobileConfig ?? new MobileConfig();
            
            // Mobile-specific optimizations for battery and data usage
            SetNetworkSettings(config.SendRate, config.SyncRate, config.Timeout);
            
            // Reduce network activity to save battery and data
            if (config.OptimizeForBattery)
            {
                SetNetworkSettings(10, 5, 45f);
            }
            
            // Mobile devices are always clients
            if (LANDiscovery.Instance != null)
            {
                LANDiscovery.Instance.enabled = config.EnableLANDiscovery;
            }
            
            // Configure for mobile network conditions
            ConfigureKCPTransport(new KCPTransportConfig
            {
                NoDelay = true,
                SendWindowSize = 2048, // Smaller for mobile
                ReceiveWindowSize = 2048,
                Timeout = 30000,
                FastResend = 2,
                CongestionWindow = false
            });
            
            // Mobile-specific UI optimizations
            Application.targetFrameRate = config.TargetFrameRate;
            
            Debug.Log("[PlatformNetworkConfig] Mobile configuration applied");
        }
        
        /// <summary>
        /// Configure default settings for unknown platforms
        /// </summary>
        private void ConfigureDefault()
        {
            Debug.LogWarning($"[PlatformNetworkConfig] Unknown platform: {CurrentPlatform}, using default settings");
            
            SetNetworkSettings(defaultSendRate, defaultSyncRate, defaultTimeout);
            ConfigureKCPTransport(new KCPTransportConfig());
            ConfigureTelepathyTransport(new TelepathyTransportConfig());
        }
        
        /// <summary>
        /// Set general network settings
        /// </summary>
        private void SetNetworkSettings(int sendRate, int syncRate, float timeout)
        {
            if (NetworkManager.singleton != null)
            {
                NetworkManager.singleton.sendRate = sendRate;
                NetworkManager.singleton.syncRate = syncRate;
                
                // Set timeout for client connections
                NetworkManager.singleton.timeout = timeout;
            }
        }
        
        /// <summary>
        /// Configure KCP transport settings
        /// </summary>
        private void ConfigureKCPTransport(KCPTransportConfig config)
        {
            var kcpTransport = FindObjectOfType<kcp2k.KcpTransport>();
            if (kcpTransport != null)
            {
                kcpTransport.NoDelay = config.NoDelay;
                kcpTransport.SendWindowSize = (uint)config.SendWindowSize;
                kcpTransport.ReceiveWindowSize = (uint)config.ReceiveWindowSize;
                kcpTransport.Timeout = config.Timeout;
                kcpTransport.FastResend = config.FastResend;
                kcpTransport.CongestionWindow = config.CongestionWindow;
                
                Debug.Log("[PlatformNetworkConfig] KCP transport configured");
            }
        }
        
        /// <summary>
        /// Configure Telepathy transport settings
        /// </summary>
        private void ConfigureTelepathyTransport(TelepathyTransportConfig config)
        {
            var telepathyTransport = FindObjectOfType<TelepathyTransport>();
            if (telepathyTransport != null)
            {
                telepathyTransport.NoDelay = config.NoDelay;
                telepathyTransport.MaxConnections = config.MaxConnections;
                telepathyTransport.SendTimeout = config.SendTimeout;
                telepathyTransport.ReceiveTimeout = config.ReceiveTimeout;
                
                Debug.Log("[PlatformNetworkConfig] Telepathy transport configured");
            }
        }
        
        /// <summary>
        /// Configure WebSocket transport for WebGL
        /// </summary>
        private void ConfigureWebSocketTransport(WebGLConfig config)
        {
            // Look for WebSocket transport
            var wsTransport = FindObjectOfType<Mirror.SimpleWeb.SimpleWebTransport>();
            if (wsTransport != null)
            {
                wsTransport.maxConnections = config.MaxConnections;
                wsTransport.handshakeMaxSize = config.HandshakeMaxSize;
                wsTransport.maxMessageSize = config.MaxMessageSize;
                
                // Set WebSocket as the primary transport
                if (NetworkManager.singleton != null)
                {
                    NetworkManager.singleton.transport = wsTransport;
                }
                
                Debug.Log("[PlatformNetworkConfig] WebSocket transport configured for WebGL");
            }
            else
            {
                Debug.LogError("[PlatformNetworkConfig] WebSocket transport not found for WebGL!");
            }
        }
        
        /// <summary>
        /// Apply general optimizations
        /// </summary>
        private void ApplyGeneralOptimizations()
        {
            // Set appropriate quality settings based on platform
            if (IsHeadless)
            {
                QualitySettings.SetQualityLevel(0, false);
            }
            else if (Application.isMobilePlatform)
            {
                QualitySettings.SetQualityLevel(1, false);
            }
            
            // Optimize garbage collection
            if (IsServer)
            {
                // Server needs consistent performance
                System.GC.Collect();
            }
        }
        
        /// <summary>
        /// Optimize for dedicated server
        /// </summary>
        private void OptimizeForDedicatedServer()
        {
            // Disable rendering
            if (Camera.main != null)
            {
                Camera.main.enabled = false;
            }
            
            // Disable audio
            AudioListener.volume = 0f;
            
            // Set server-optimized quality
            QualitySettings.SetQualityLevel(0, false);
            QualitySettings.vSyncCount = 0;
            
            // Optimize frame rate for server
            Application.targetFrameRate = 60;
            
            // Disable unnecessary rendering features
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.shadowResolution = ShadowResolution.Low;
            QualitySettings.shadowDistance = 0;
            
            Debug.Log("[PlatformNetworkConfig] Dedicated server optimizations applied");
        }
        
        /// <summary>
        /// Log detailed platform information
        /// </summary>
        private void LogPlatformInfo()
        {
            Debug.Log($"[PlatformNetworkConfig] Platform Information:");
            Debug.Log($"  Platform: {CurrentPlatform}");
            Debug.Log($"  Operating System: {SystemInfo.operatingSystem}");
            Debug.Log($"  Device Type: {SystemInfo.deviceType}");
            Debug.Log($"  Graphics Device: {SystemInfo.graphicsDeviceType}");
            Debug.Log($"  Is Headless: {IsHeadless}");
            Debug.Log($"  Supports Relay: {SupportsRelay}");
            Debug.Log($"  Supports LAN: {SupportsLAN}");
            Debug.Log($"  Requires WebSocket: {RequiresWebSocket}");
            Debug.Log($"  Network Reachability: {Application.internetReachability}");
        }
        
        /// <summary>
        /// Get platform-specific build configuration
        /// </summary>
        public PlatformBuildConfig GetBuildConfig()
        {
            return new PlatformBuildConfig
            {
                Platform = CurrentPlatform,
                SupportsServer = CurrentPlatform != RuntimePlatform.WebGLPlayer && CurrentPlatform != RuntimePlatform.Android && CurrentPlatform != RuntimePlatform.IPhonePlayer,
                SupportsLAN = SupportsLAN,
                SupportsRelay = SupportsRelay,
                RequiresWebSocket = RequiresWebSocket,
                OptimalTransport = GetOptimalTransport(),
                RecommendedMaxPlayers = GetRecommendedMaxPlayers()
            };
        }
        
        private string GetOptimalTransport()
        {
            switch (CurrentPlatform)
            {
                case RuntimePlatform.WebGLPlayer:
                    return "WebSocket";
                case RuntimePlatform.LinuxPlayer when IsHeadless:
                    return "KCP";
                default:
                    return "KCP + Telepathy";
            }
        }
        
        private int GetRecommendedMaxPlayers()
        {
            switch (CurrentPlatform)
            {
                case RuntimePlatform.WebGLPlayer:
                    return 20;
                case RuntimePlatform.Android:
                case RuntimePlatform.IPhonePlayer:
                    return 50;
                case RuntimePlatform.LinuxPlayer when IsHeadless:
                    return 200;
                default:
                    return 100;
            }
        }
        
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
    
    // Platform-specific configuration classes
    [System.Serializable]
    public class WindowsConfig
    {
        public int SendRate = 30;
        public int SyncRate = 20;
        public float Timeout = 30f;
        public KCPTransportConfig KCPConfig = new KCPTransportConfig();
        public TelepathyTransportConfig TelepathyConfig = new TelepathyTransportConfig();
    }
    
    [System.Serializable]
    public class LinuxConfig
    {
        public int SendRate = 30;
        public int SyncRate = 20;
        public float Timeout = 30f;
        public int ServerFrameRate = 60;
        public KCPTransportConfig KCPConfig = new KCPTransportConfig();
        public TelepathyTransportConfig TelepathyConfig = new TelepathyTransportConfig();
    }
    
    [System.Serializable]
    public class MacConfig
    {
        public int SendRate = 25;
        public int SyncRate = 15;
        public float Timeout = 30f;
        public bool EnableLANDiscovery = true;
        public bool OptimizeForBattery = false;
        public KCPTransportConfig KCPConfig = new KCPTransportConfig();
        public TelepathyTransportConfig TelepathyConfig = new TelepathyTransportConfig();
    }
    
    [System.Serializable]
    public class WebGLConfig
    {
        public int SendRate = 15;
        public int SyncRate = 10;
        public float Timeout = 45f;
        public int TargetFrameRate = 30;
        public int MaxConnections = 20;
        public int HandshakeMaxSize = 3000;
        public int MaxMessageSize = 16384;
    }
    
    [System.Serializable]
    public class MobileConfig
    {
        public int SendRate = 15;
        public int SyncRate = 10;
        public float Timeout = 45f;
        public int TargetFrameRate = 30;
        public bool EnableLANDiscovery = false;
        public bool OptimizeForBattery = true;
    }
    
    [System.Serializable]
    public class KCPTransportConfig
    {
        public bool NoDelay = true;
        public int SendWindowSize = 4096;
        public int ReceiveWindowSize = 4096;
        public int Timeout = 10000;
        public int FastResend = 2;
        public bool CongestionWindow = false;
    }
    
    [System.Serializable]
    public class TelepathyTransportConfig
    {
        public bool NoDelay = true;
        public int MaxConnections = 1000;
        public int SendTimeout = 5000;
        public int ReceiveTimeout = 30000;
    }
    
    public class PlatformBuildConfig
    {
        public RuntimePlatform Platform;
        public bool SupportsServer;
        public bool SupportsLAN;
        public bool SupportsRelay;
        public bool RequiresWebSocket;
        public string OptimalTransport;
        public int RecommendedMaxPlayers;
        
        public override string ToString()
        {
            return $"Platform: {Platform}, Server: {SupportsServer}, Transport: {OptimalTransport}, Max Players: {RecommendedMaxPlayers}";
        }
    }
}