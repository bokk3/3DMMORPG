using UnityEngine;
using Mirror;

namespace MMORPG.Networking
{
    /// <summary>
    /// Main networking integration script that ties all multiplayer systems together
    /// Automatically configures and initializes all networking components
    /// </summary>
    public class NetworkingIntegration : MonoBehaviour
    {
        [Header("Auto Setup")]
        [SerializeField] private bool autoSetupOnStart = true;
        [SerializeField] private bool createMissingComponents = true;
        [SerializeField] private bool configureForCurrentPlatform = true;
        
        [Header("Components")]
        [SerializeField] private MultiTransportManager transportManager;
        [SerializeField] private LANDiscovery lanDiscovery;
        [SerializeField] private DedicatedServerController serverController;
        [SerializeField] private RelayManager relayManager;
        [SerializeField] private PlatformNetworkConfig platformConfig;
        
        [Header("UI")]
        [SerializeField] private UI.MultiplayerUI multiplayerUI;
        
        public static NetworkingIntegration Instance { get; private set; }
        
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
            if (autoSetupOnStart)
            {
                SetupNetworking();
            }
        }
        
        /// <summary>
        /// Setup all networking components
        /// </summary>
        [ContextMenu("Setup Networking")]
        public void SetupNetworking()
        {
            Debug.Log("[NetworkingIntegration] Setting up multiplayer networking system...");
            
            // Find or create components
            FindOrCreateComponents();
            
            // Configure for current platform
            if (configureForCurrentPlatform && platformConfig != null)
            {
                platformConfig.ConfigureForCurrentPlatform();
            }
            
            // Setup event handlers
            SetupEventHandlers();
            
            Debug.Log("[NetworkingIntegration] Networking setup complete!");
        }
        
        /// <summary>
        /// Find existing components or create them if missing
        /// </summary>
        private void FindOrCreateComponents()
        {
            // Transport Manager
            if (transportManager == null)
            {
                transportManager = FindObjectOfType<MultiTransportManager>();
                if (transportManager == null && createMissingComponents)
                {
                    GameObject obj = new GameObject("MultiTransportManager");
                    obj.transform.SetParent(transform);
                    transportManager = obj.AddComponent<MultiTransportManager>();
                }
            }
            
            // LAN Discovery
            if (lanDiscovery == null)
            {
                lanDiscovery = FindObjectOfType<LANDiscovery>();
                if (lanDiscovery == null && createMissingComponents)
                {
                    GameObject obj = new GameObject("LANDiscovery");
                    obj.transform.SetParent(transform);
                    lanDiscovery = obj.AddComponent<LANDiscovery>();
                }
            }
            
            // Server Controller
            if (serverController == null)
            {
                serverController = FindObjectOfType<DedicatedServerController>();
                if (serverController == null && createMissingComponents)
                {
                    GameObject obj = new GameObject("DedicatedServerController");
                    obj.transform.SetParent(transform);
                    serverController = obj.AddComponent<DedicatedServerController>();
                }
            }
            
            // Relay Manager
            if (relayManager == null)
            {
                relayManager = FindObjectOfType<RelayManager>();
                if (relayManager == null && createMissingComponents)
                {
                    GameObject obj = new GameObject("RelayManager");
                    obj.transform.SetParent(transform);
                    relayManager = obj.AddComponent<RelayManager>();
                }
            }
            
            // Platform Config
            if (platformConfig == null)
            {
                platformConfig = FindObjectOfType<PlatformNetworkConfig>();
                if (platformConfig == null && createMissingComponents)
                {
                    GameObject obj = new GameObject("PlatformNetworkConfig");
                    obj.transform.SetParent(transform);
                    platformConfig = obj.AddComponent<PlatformNetworkConfig>();
                }
            }
            
            // Multiplayer UI
            if (multiplayerUI == null)
            {
                multiplayerUI = FindObjectOfType<UI.MultiplayerUI>();
            }
            
            // Main Thread Dispatcher
            if (FindObjectOfType<UnityMainThreadDispatcher>() == null && createMissingComponents)
            {
                GameObject obj = new GameObject("UnityMainThreadDispatcher");
                obj.transform.SetParent(transform);
                obj.AddComponent<UnityMainThreadDispatcher>();
            }
            
            Debug.Log("[NetworkingIntegration] Components found/created");
        }
        
        /// <summary>
        /// Setup event handlers between components
        /// </summary>
        private void SetupEventHandlers()
        {
            // LAN Discovery events
            if (lanDiscovery != null && multiplayerUI != null)
            {
                lanDiscovery.OnServerFound += OnLANServerFound;
                lanDiscovery.OnServerLost += OnLANServerLost;
                lanDiscovery.OnDiscoveryError += OnDiscoveryError;
            }
            
            // Transport Manager events
            if (transportManager != null)
            {
                transportManager.OnTransportChanged += OnTransportChanged;
                transportManager.OnConnectionError += OnConnectionError;
            }
            
            // Server Controller events
            if (serverController != null)
            {
                serverController.OnStatusChanged += OnServerStatusChanged;
                serverController.OnServerMessage += OnServerMessage;
            }
            
            // Relay Manager events
            if (relayManager != null)
            {
                relayManager.OnRelayInitialized += OnRelayInitialized;
                relayManager.OnJoinCodeGenerated += OnJoinCodeGenerated;
                relayManager.OnRelayError += OnRelayError;
            }
            
            // Multiplayer UI events
            if (multiplayerUI != null)
            {
                multiplayerUI.OnHostServer += OnHostServerRequested;
                multiplayerUI.OnJoinServer += OnJoinServerRequested;
                multiplayerUI.OnDisconnect += OnDisconnectRequested;
            }
            
            Debug.Log("[NetworkingIntegration] Event handlers setup");
        }
        
        // Event handlers
        private void OnLANServerFound(LANServerInfo serverInfo)
        {
            Debug.Log($"[NetworkingIntegration] LAN server found: {serverInfo.ServerName}");
        }
        
        private void OnLANServerLost(string serverKey)
        {
            Debug.Log($"[NetworkingIntegration] LAN server lost: {serverKey}");
        }
        
        private void OnDiscoveryError(string error)
        {
            Debug.LogError($"[NetworkingIntegration] Discovery error: {error}");
        }
        
        private void OnTransportChanged(MultiTransportManager.ConnectionType connectionType)
        {
            Debug.Log($"[NetworkingIntegration] Transport changed to: {connectionType}");
        }
        
        private void OnConnectionError(string error)
        {
            Debug.LogError($"[NetworkingIntegration] Connection error: {error}");
        }
        
        private void OnServerStatusChanged(DedicatedServerController.ServerStatus status)
        {
            Debug.Log($"[NetworkingIntegration] Server status: {status}");
        }
        
        private void OnServerMessage(string message)
        {
            Debug.Log($"[NetworkingIntegration] Server: {message}");
        }
        
        private void OnRelayInitialized()
        {
            Debug.Log("[NetworkingIntegration] Relay initialized");
        }
        
        private void OnJoinCodeGenerated(string joinCode)
        {
            Debug.Log($"[NetworkingIntegration] Join code generated: {joinCode}");
        }
        
        private void OnRelayError(string error)
        {
            Debug.LogError($"[NetworkingIntegration] Relay error: {error}");
        }
        
        private void OnHostServerRequested(string serverName, int port, bool isLAN)
        {
            Debug.Log($"[NetworkingIntegration] Host server requested: {serverName}:{port} (LAN: {isLAN})");
            
            if (isLAN)
            {
                HostLANServer(serverName, port);
            }
            else
            {
                HostOnlineServer(serverName, port);
            }
        }
        
        private void OnJoinServerRequested(string address, int port)
        {
            Debug.Log($"[NetworkingIntegration] Join server requested: {address}:{port}");
            JoinServer(address, port);
        }
        
        private void OnDisconnectRequested()
        {
            Debug.Log("[NetworkingIntegration] Disconnect requested");
            Disconnect();
        }
        
        /// <summary>
        /// Host a LAN server
        /// </summary>
        public void HostLANServer(string serverName, int port)
        {
            if (transportManager != null)
            {
                bool success = transportManager.StartServer(MultiTransportManager.ConnectionType.LAN, port);
                
                if (success && lanDiscovery != null)
                {
                    lanDiscovery.UpdateServerInfo(serverName, "MMORPG Server", 100);
                    lanDiscovery.StartAdvertising();
                }
            }
        }
        
        /// <summary>
        /// Host an online server using Relay
        /// </summary>
        public async void HostOnlineServer(string serverName, int port)
        {
            if (relayManager != null)
            {
                await relayManager.StartServerWithRelay();
            }
            else if (transportManager != null)
            {
                transportManager.StartServer(MultiTransportManager.ConnectionType.Online, port);
            }
        }
        
        /// <summary>
        /// Join a server
        /// </summary>
        public void JoinServer(string address, int port)
        {
            if (transportManager != null)
            {
                var connectionType = address.Contains("localhost") || address.StartsWith("192.168.") ?
                    MultiTransportManager.ConnectionType.LAN :
                    MultiTransportManager.ConnectionType.Online;
                
                transportManager.StartClient(connectionType, address, port);
            }
        }
        
        /// <summary>
        /// Join a server using relay code
        /// </summary>
        public async void JoinServerWithRelay(string joinCode)
        {
            if (relayManager != null)
            {
                await relayManager.ConnectToServerWithRelay(joinCode);
            }
        }
        
        /// <summary>
        /// Disconnect from current session
        /// </summary>
        public void Disconnect()
        {
            if (transportManager != null)
            {
                transportManager.StopNetworking();
            }
            
            if (lanDiscovery != null)
            {
                lanDiscovery.StopAdvertising();
                lanDiscovery.StopDiscovery();
            }
            
            if (relayManager != null)
            {
                _ = relayManager.LeaveRelay();
            }
        }
        
        /// <summary>
        /// Get networking status information
        /// </summary>
        public NetworkingStatus GetNetworkingStatus()
        {
            var status = new NetworkingStatus();
            
            if (NetworkManager.singleton != null)
            {
                status.IsNetworkActive = NetworkManager.singleton.isNetworkActive;
                status.IsServer = NetworkManager.singleton.isServer;
                status.IsClient = NetworkManager.singleton.isClient;
                status.PlayerCount = NetworkManager.singleton.numPlayers;
            }
            
            if (transportManager != null)
            {
                status.NetworkStats = transportManager.GetNetworkStats();
            }
            
            if (lanDiscovery != null)
            {
                status.LANServersCount = lanDiscovery.DiscoveredServers.Count;
                status.IsAdvertising = lanDiscovery.IsAdvertising;
            }
            
            if (relayManager != null)
            {
                status.IsUsingRelay = relayManager.IsHostingRelay || relayManager.IsConnectedToRelay;
                status.RelayJoinCode = relayManager.CurrentJoinCode;
            }
            
            if (platformConfig != null)
            {
                status.PlatformInfo = platformConfig.GetBuildConfig();
            }
            
            return status;
        }
        
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
    
    [System.Serializable]
    public class NetworkingStatus
    {
        public bool IsNetworkActive;
        public bool IsServer;
        public bool IsClient;
        public int PlayerCount;
        public NetworkStats NetworkStats;
        public int LANServersCount;
        public bool IsAdvertising;
        public bool IsUsingRelay;
        public string RelayJoinCode;
        public PlatformBuildConfig PlatformInfo;
        
        public override string ToString()
        {
            return $"Network Active: {IsNetworkActive}, Players: {PlayerCount}, Platform: {PlatformInfo?.Platform}";
        }
    }
}