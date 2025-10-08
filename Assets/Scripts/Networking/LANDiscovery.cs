using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using Mirror;
using Newtonsoft.Json;

namespace MMORPG.Networking
{
    /// <summary>
    /// LAN Server Discovery system using UDP broadcasting
    /// Allows automatic detection of servers on the local network
    /// </summary>
    public class LANDiscovery : MonoBehaviour
    {
        [Header("Discovery Settings")]
        [SerializeField] private int discoveryPort = 47777;
        [SerializeField] private float broadcastInterval = 2f;
        [SerializeField] private float serverTimeout = 10f;
        [SerializeField] private int maxRetries = 3;
        
        [Header("Server Info")]
        [SerializeField] private string serverName = "MMORPG Server";
        [SerializeField] private string serverDescription = "A Unity 3D MMORPG Server";
        [SerializeField] private int maxPlayers = 100;
        
        public static LANDiscovery Instance { get; private set; }
        
        // Discovery state
        private UdpClient udpClient;
        private UdpClient broadcastClient;
        private Thread discoveryThread;
        private bool isDiscovering = false;
        private bool isAdvertising = false;
        
        // Discovered servers
        private Dictionary<string, LANServerInfo> discoveredServers = new Dictionary<string, LANServerInfo>();
        private float lastCleanup = 0f;
        
        // Events
        public event Action<LANServerInfo> OnServerFound;
        public event Action<string> OnServerLost;
        public event Action<string> OnDiscoveryError;
        
        // Properties
        public bool IsDiscovering => isDiscovering;
        public bool IsAdvertising => isAdvertising;
        public IReadOnlyDictionary<string, LANServerInfo> DiscoveredServers => discoveredServers;
        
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
        
        private void Update()
        {
            // Cleanup expired servers
            if (Time.time - lastCleanup > 1f)
            {
                CleanupExpiredServers();
                lastCleanup = Time.time;
            }
        }
        
        /// <summary>
        /// Start discovering LAN servers
        /// </summary>
        public bool StartDiscovery()
        {
            if (isDiscovering)
            {
                Debug.LogWarning("[LANDiscovery] Already discovering servers");
                return true;
            }
            
            try
            {
                // Create UDP client for receiving broadcasts
                udpClient = new UdpClient(discoveryPort);
                udpClient.EnableBroadcast = true;
                udpClient.Client.ReceiveTimeout = 1000;
                
                // Start discovery thread
                isDiscovering = true;
                discoveryThread = new Thread(DiscoveryLoop);
                discoveryThread.IsBackground = true;
                discoveryThread.Start();
                
                Debug.Log($"[LANDiscovery] Started LAN discovery on port {discoveryPort}");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[LANDiscovery] Failed to start discovery: {e.Message}");
                OnDiscoveryError?.Invoke($"Discovery start failed: {e.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Stop discovering LAN servers
        /// </summary>
        public void StopDiscovery()
        {
            if (!isDiscovering)
                return;
            
            isDiscovering = false;
            
            try
            {
                udpClient?.Close();
                udpClient?.Dispose();
                udpClient = null;
                
                discoveryThread?.Join(1000);
                discoveryThread = null;
                
                discoveredServers.Clear();
                
                Debug.Log("[LANDiscovery] Stopped LAN discovery");
            }
            catch (Exception e)
            {
                Debug.LogError($"[LANDiscovery] Error stopping discovery: {e.Message}");
            }
        }
        
        /// <summary>
        /// Start advertising this server on LAN
        /// </summary>
        public bool StartAdvertising()
        {
            if (isAdvertising)
            {
                Debug.LogWarning("[LANDiscovery] Already advertising server");
                return true;
            }
            
            if (!NetworkManager.singleton.isServer)
            {
                Debug.LogError("[LANDiscovery] Cannot advertise - not a server");
                return false;
            }
            
            try
            {
                // Create UDP client for broadcasting
                broadcastClient = new UdpClient();
                broadcastClient.EnableBroadcast = true;
                
                isAdvertising = true;
                InvokeRepeating(nameof(BroadcastServerInfo), 0f, broadcastInterval);
                
                Debug.Log($"[LANDiscovery] Started advertising server every {broadcastInterval}s");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[LANDiscovery] Failed to start advertising: {e.Message}");
                OnDiscoveryError?.Invoke($"Advertising start failed: {e.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Stop advertising this server
        /// </summary>
        public void StopAdvertising()
        {
            if (!isAdvertising)
                return;
            
            isAdvertising = false;
            CancelInvoke(nameof(BroadcastServerInfo));
            
            try
            {
                broadcastClient?.Close();
                broadcastClient?.Dispose();
                broadcastClient = null;
                
                Debug.Log("[LANDiscovery] Stopped advertising server");
            }
            catch (Exception e)
            {
                Debug.LogError($"[LANDiscovery] Error stopping advertising: {e.Message}");
            }
        }
        
        /// <summary>
        /// Discovery loop running in background thread
        /// </summary>
        private void DiscoveryLoop()
        {
            IPEndPoint endPoint = new IPEndPoint(IPAddress.Any, discoveryPort);
            
            while (isDiscovering)
            {
                try
                {
                    if (udpClient?.Available > 0)
                    {
                        byte[] data = udpClient.Receive(ref endPoint);
                        string message = Encoding.UTF8.GetString(data);
                        
                        // Process received server info on main thread
                        UnityMainThreadDispatcher.Instance.Enqueue(() => ProcessServerMessage(message, endPoint.Address));
                    }
                    
                    Thread.Sleep(100);
                }
                catch (SocketException e)
                {
                    if (e.SocketErrorCode != SocketError.TimedOut)
                    {
                        Debug.LogError($"[LANDiscovery] Socket error: {e.Message}");
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"[LANDiscovery] Discovery error: {e.Message}");
                    break;
                }
            }
        }
        
        /// <summary>
        /// Process received server message
        /// </summary>
        private void ProcessServerMessage(string message, IPAddress senderIP)
        {
            try
            {
                var serverInfo = JsonConvert.DeserializeObject<LANServerInfo>(message);
                if (serverInfo != null && serverInfo.IsValid())
                {
                    serverInfo.IPAddress = senderIP.ToString();
                    serverInfo.LastSeen = Time.time;
                    
                    string serverKey = $"{serverInfo.IPAddress}:{serverInfo.Port}";
                    
                    bool isNewServer = !discoveredServers.ContainsKey(serverKey);
                    discoveredServers[serverKey] = serverInfo;
                    
                    if (isNewServer)
                    {
                        Debug.Log($"[LANDiscovery] Found server: {serverInfo.ServerName} at {serverKey}");
                        OnServerFound?.Invoke(serverInfo);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[LANDiscovery] Failed to parse server message: {e.Message}");
            }
        }
        
        /// <summary>
        /// Broadcast server information to LAN
        /// </summary>
        private void BroadcastServerInfo()
        {
            if (!isAdvertising || broadcastClient == null)
                return;
            
            try
            {
                var serverInfo = new LANServerInfo
                {
                    ServerName = serverName,
                    Description = serverDescription,
                    Port = MultiTransportManager.Instance.GetCurrentPort(),
                    MaxPlayers = maxPlayers,
                    CurrentPlayers = NetworkManager.singleton.numPlayers,
                    Version = Application.version,
                    HasPassword = false, // TODO: Add password support
                    GameMode = "MMORPG",
                    LastSeen = Time.time
                };
                
                string json = JsonConvert.SerializeObject(serverInfo);
                byte[] data = Encoding.UTF8.GetBytes(json);
                
                IPEndPoint broadcastEndPoint = new IPEndPoint(IPAddress.Broadcast, discoveryPort);
                broadcastClient.Send(data, data.Length, broadcastEndPoint);
                
                Debug.Log($"[LANDiscovery] Broadcasted server info: {serverInfo.ServerName}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[LANDiscovery] Failed to broadcast server info: {e.Message}");
            }
        }
        
        /// <summary>
        /// Remove expired servers from the list
        /// </summary>
        private void CleanupExpiredServers()
        {
            var keysToRemove = new List<string>();
            
            foreach (var kvp in discoveredServers)
            {
                if (Time.time - kvp.Value.LastSeen > serverTimeout)
                {
                    keysToRemove.Add(kvp.Key);
                }
            }
            
            foreach (string key in keysToRemove)
            {
                Debug.Log($"[LANDiscovery] Server timed out: {key}");
                OnServerLost?.Invoke(key);
                discoveredServers.Remove(key);
            }
        }
        
        /// <summary>
        /// Manually refresh server discovery
        /// </summary>
        public void RefreshServers()
        {
            discoveredServers.Clear();
            Debug.Log("[LANDiscovery] Cleared server list for refresh");
        }
        
        /// <summary>
        /// Get server info by address
        /// </summary>
        public LANServerInfo GetServerInfo(string address)
        {
            return discoveredServers.TryGetValue(address, out LANServerInfo info) ? info : null;
        }
        
        /// <summary>
        /// Connect to a discovered LAN server
        /// </summary>
        public bool ConnectToServer(LANServerInfo serverInfo)
        {
            if (serverInfo == null || !serverInfo.IsValid())
            {
                Debug.LogError("[LANDiscovery] Invalid server info for connection");
                return false;
            }
            
            try
            {
                return MultiTransportManager.Instance.StartClient(
                    MultiTransportManager.ConnectionType.LAN,
                    serverInfo.IPAddress,
                    serverInfo.Port
                );
            }
            catch (Exception e)
            {
                Debug.LogError($"[LANDiscovery] Failed to connect to server: {e.Message}");
                OnDiscoveryError?.Invoke($"Connection failed: {e.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Update server advertising info
        /// </summary>
        public void UpdateServerInfo(string name, string description, int maxPlayers)
        {
            serverName = name;
            serverDescription = description;
            this.maxPlayers = maxPlayers;
            
            Debug.Log($"[LANDiscovery] Updated server info: {name}");
        }
        
        private void OnDestroy()
        {
            StopDiscovery();
            StopAdvertising();
            
            if (Instance == this)
            {
                Instance = null;
            }
        }
        
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                StopDiscovery();
                StopAdvertising();
            }
            else if (NetworkManager.singleton.isServer)
            {
                StartAdvertising();
            }
        }
    }
    
    /// <summary>
    /// Information about a discovered LAN server
    /// </summary>
    [System.Serializable]
    public class LANServerInfo
    {
        public string ServerName;
        public string Description;
        public string IPAddress;
        public int Port;
        public int MaxPlayers;
        public int CurrentPlayers;
        public string Version;
        public bool HasPassword;
        public string GameMode;
        public float LastSeen;
        
        public bool IsValid()
        {
            return !string.IsNullOrEmpty(ServerName) &&
                   Port > 0 && Port < 65536 &&
                   MaxPlayers > 0;
        }
        
        public bool IsFull()
        {
            return CurrentPlayers >= MaxPlayers;
        }
        
        public float GetPing()
        {
            // Simple ping estimation based on last seen time
            return (Time.time - LastSeen) * 1000f;
        }
        
        public override string ToString()
        {
            return $"{ServerName} ({CurrentPlayers}/{MaxPlayers}) - {IPAddress}:{Port}";
        }
    }
    
    /// <summary>
    /// Unity Main Thread Dispatcher for cross-thread operations
    /// </summary>
    public class UnityMainThreadDispatcher : MonoBehaviour
    {
        private static readonly Queue<System.Action> executionQueue = new Queue<System.Action>();
        public static UnityMainThreadDispatcher Instance { get; private set; }
        
        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        public void Update()
        {
            lock (executionQueue)
            {
                while (executionQueue.Count > 0)
                {
                    executionQueue.Dequeue().Invoke();
                }
            }
        }
        
        public void Enqueue(System.Action action)
        {
            lock (executionQueue)
            {
                executionQueue.Enqueue(action);
            }
        }
    }
}