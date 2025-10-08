using System;
using UnityEngine;
using Mirror;
using kcp2k;

namespace MMORPG.Networking
{
    /// <summary>
    /// Manages multiple Mirror transports for LAN and Online play
    /// Switches between KCP (online) and Telepathy (LAN) based on connection type
    /// </summary>
    public class MultiTransportManager : MonoBehaviour
    {
        [Header("Transport Configuration")]
        [SerializeField] private KcpTransport kcpTransport;
        [SerializeField] private TelepathyTransport telepathyTransport;
        [SerializeField] private MultiplexTransport multiplexTransport;
        
        [Header("Connection Settings")]
        [SerializeField] private int defaultLANPort = 7777;
        [SerializeField] private int defaultOnlinePort = 7778;
        [SerializeField] private bool enableIPv4 = true;
        [SerializeField] private bool enableIPv6 = false;
        
        [Header("Performance Settings")]
        [SerializeField] private int maxConnections = 100;
        [SerializeField] private bool enableNoDelay = true;
        [SerializeField] private int sendWindowSize = 4096;
        [SerializeField] private int receiveWindowSize = 4096;
        
        public enum ConnectionType
        {
            LAN,
            Online,
            Auto
        }
        
        public static MultiTransportManager Instance { get; private set; }
        
        public ConnectionType CurrentConnectionType { get; private set; }
        public bool IsConfigured { get; private set; }
        
        // Events
        public event Action<ConnectionType> OnTransportChanged;
        public event Action<string> OnConnectionError;
        
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            InitializeTransports();
        }
        
        private void Start()
        {
            ConfigureTransports();
        }
        
        /// <summary>
        /// Initialize and find transport components
        /// </summary>
        private void InitializeTransports()
        {
            // Find or create transport components
            if (multiplexTransport == null)
                multiplexTransport = FindObjectOfType<MultiplexTransport>();
            
            if (kcpTransport == null)
                kcpTransport = FindObjectOfType<KcpTransport>();
            
            if (telepathyTransport == null)
                telepathyTransport = FindObjectOfType<TelepathyTransport>();
            
            // Create missing transports
            if (multiplexTransport == null)
            {
                GameObject transportObj = new GameObject("MultiplexTransport");
                transportObj.transform.SetParent(transform);
                multiplexTransport = transportObj.AddComponent<MultiplexTransport>();
            }
            
            if (kcpTransport == null)
            {
                GameObject kcpObj = new GameObject("KCP Transport");
                kcpObj.transform.SetParent(transform);
                kcpTransport = kcpObj.AddComponent<KcpTransport>();
            }
            
            if (telepathyTransport == null)
            {
                GameObject telepathyObj = new GameObject("Telepathy Transport");
                telepathyObj.transform.SetParent(transform);
                telepathyTransport = telepathyObj.AddComponent<TelepathyTransport>();
            }
        }
        
        /// <summary>
        /// Configure transport settings for optimal performance
        /// </summary>
        private void ConfigureTransports()
        {
            // Configure KCP Transport (Online)
            kcpTransport.Port = (ushort)defaultOnlinePort;
            kcpTransport.DualMode = enableIPv6;
            kcpTransport.NoDelay = enableNoDelay;
            kcpTransport.SendWindowSize = (uint)sendWindowSize;
            kcpTransport.ReceiveWindowSize = (uint)receiveWindowSize;
            kcpTransport.MaxConnections = maxConnections;
            
            // Configure Telepathy Transport (LAN)
            telepathyTransport.port = (ushort)defaultLANPort;
            telepathyTransport.MaxConnections = maxConnections;
            telepathyTransport.NoDelay = enableNoDelay;
            telepathyTransport.SendTimeout = 5000;
            telepathyTransport.ReceiveTimeout = 30000;
            
            // Configure Multiplex Transport
            if (multiplexTransport.transports == null || multiplexTransport.transports.Length == 0)
            {
                multiplexTransport.transports = new Transport[] { kcpTransport, telepathyTransport };
            }
            
            // Set as NetworkManager transport
            if (NetworkManager.singleton != null)
            {
                NetworkManager.singleton.transport = multiplexTransport;
            }
            
            IsConfigured = true;
            Debug.Log("[MultiTransport] Transport configuration completed");
        }
        
        /// <summary>
        /// Set the active transport for the next connection
        /// </summary>
        public void SetConnectionType(ConnectionType connectionType)
        {
            if (!IsConfigured)
            {
                Debug.LogError("[MultiTransport] Transports not configured yet!");
                OnConnectionError?.Invoke("Transport system not ready");
                return;
            }
            
            CurrentConnectionType = connectionType;
            
            switch (connectionType)
            {
                case ConnectionType.LAN:
                    SetLANTransport();
                    break;
                case ConnectionType.Online:
                    SetOnlineTransport();
                    break;
                case ConnectionType.Auto:
                    SetAutoTransport();
                    break;
            }
            
            OnTransportChanged?.Invoke(connectionType);
            Debug.Log($"[MultiTransport] Switched to {connectionType} mode");
        }
        
        /// <summary>
        /// Configure for LAN play using Telepathy
        /// </summary>
        private void SetLANTransport()
        {
            multiplexTransport.transport = telepathyTransport;
            NetworkManager.singleton.networkAddress = "localhost";
            
            Debug.Log("[MultiTransport] Configured for LAN play (Telepathy)");
        }
        
        /// <summary>
        /// Configure for online play using KCP
        /// </summary>
        private void SetOnlineTransport()
        {
            multiplexTransport.transport = kcpTransport;
            
            Debug.Log("[MultiTransport] Configured for Online play (KCP)");
        }
        
        /// <summary>
        /// Auto-detect best transport based on target address
        /// </summary>
        private void SetAutoTransport()
        {
            string targetAddress = NetworkManager.singleton.networkAddress;
            
            // Check if it's a local address
            if (IsLocalAddress(targetAddress))
            {
                SetLANTransport();
                CurrentConnectionType = ConnectionType.LAN;
            }
            else
            {
                SetOnlineTransport();
                CurrentConnectionType = ConnectionType.Online;
            }
        }
        
        /// <summary>
        /// Check if an address is local/LAN
        /// </summary>
        private bool IsLocalAddress(string address)
        {
            if (string.IsNullOrEmpty(address))
                return true;
            
            // Common local addresses
            return address == "localhost" ||
                   address == "127.0.0.1" ||
                   address.StartsWith("192.168.") ||
                   address.StartsWith("10.") ||
                   address.StartsWith("172.");
        }
        
        /// <summary>
        /// Start server with specified connection type
        /// </summary>
        public bool StartServer(ConnectionType connectionType, int port = -1)
        {
            try
            {
                SetConnectionType(connectionType);
                
                // Set custom port if provided
                if (port > 0)
                {
                    if (connectionType == ConnectionType.LAN)
                        telepathyTransport.port = (ushort)port;
                    else
                        kcpTransport.Port = (ushort)port;
                }
                
                NetworkManager.singleton.StartServer();
                
                Debug.Log($"[MultiTransport] Server started in {connectionType} mode on port {GetCurrentPort()}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[MultiTransport] Failed to start server: {e.Message}");
                OnConnectionError?.Invoke($"Server start failed: {e.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Start client with specified connection type and address
        /// </summary>
        public bool StartClient(ConnectionType connectionType, string address, int port = -1)
        {
            try
            {
                SetConnectionType(connectionType);
                
                // Set connection details
                NetworkManager.singleton.networkAddress = address;
                
                if (port > 0)
                {
                    if (connectionType == ConnectionType.LAN)
                        telepathyTransport.port = (ushort)port;
                    else
                        kcpTransport.Port = (ushort)port;
                }
                
                NetworkManager.singleton.StartClient();
                
                Debug.Log($"[MultiTransport] Client connecting to {address}:{GetCurrentPort()} in {connectionType} mode");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[MultiTransport] Failed to connect client: {e.Message}");
                OnConnectionError?.Invoke($"Connection failed: {e.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Get the current active port
        /// </summary>
        public int GetCurrentPort()
        {
            if (CurrentConnectionType == ConnectionType.LAN)
                return telepathyTransport.port;
            else
                return kcpTransport.Port;
        }
        
        /// <summary>
        /// Get transport information for display
        /// </summary>
        public string GetTransportInfo()
        {
            string info = $"Current: {CurrentConnectionType}\n";
            info += $"LAN Port: {telepathyTransport.port}\n";
            info += $"Online Port: {kcpTransport.Port}\n";
            info += $"Max Connections: {maxConnections}\n";
            info += $"IPv6 Enabled: {enableIPv6}";
            
            return info;
        }
        
        /// <summary>
        /// Stop all networking
        /// </summary>
        public void StopNetworking()
        {
            if (NetworkManager.singleton != null)
            {
                if (NetworkManager.singleton.isNetworkActive)
                {
                    NetworkManager.singleton.StopHost();
                    NetworkManager.singleton.StopServer();
                    NetworkManager.singleton.StopClient();
                }
            }
            
            Debug.Log("[MultiTransport] All networking stopped");
        }
        
        /// <summary>
        /// Get network statistics
        /// </summary>
        public NetworkStats GetNetworkStats()
        {
            var stats = new NetworkStats();
            
            if (NetworkManager.singleton != null && NetworkManager.singleton.isNetworkActive)
            {
                stats.IsConnected = true;
                stats.ConnectionCount = NetworkManager.singleton.numPlayers;
                stats.IsServer = NetworkManager.singleton.isServer;
                stats.IsClient = NetworkManager.singleton.isClient;
                stats.TransportType = CurrentConnectionType.ToString();
                stats.Port = GetCurrentPort();
            }
            
            return stats;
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
    public class NetworkStats
    {
        public bool IsConnected;
        public int ConnectionCount;
        public bool IsServer;
        public bool IsClient;
        public string TransportType;
        public int Port;
        
        public override string ToString()
        {
            return $"Connected: {IsConnected} | Players: {ConnectionCount} | Transport: {TransportType} | Port: {Port}";
        }
    }
}