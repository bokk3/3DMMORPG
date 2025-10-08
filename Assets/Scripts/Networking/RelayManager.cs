using System;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Networking.Transport.Relay;
using Unity.Netcode.Transports.UTP;
using Mirror;

namespace MMORPG.Networking
{
    /// <summary>
    /// Unity Relay Service integration for NAT traversal and online multiplayer
    /// Enables players to connect through firewalls and NAT without port forwarding
    /// </summary>
    public class RelayManager : MonoBehaviour
    {
        [Header("Relay Configuration")]
        [SerializeField] private int maxConnections = 100;
        [SerializeField] private string region = ""; // Auto-select best region if empty
        [SerializeField] private bool enableRelay = true;
        [SerializeField] private bool autoAuthenticate = true;
        
        [Header("Debug Settings")]
        [SerializeField] private bool enableDebugLogs = true;
        [SerializeField] private bool showConnectionCodes = false;
        
        public static RelayManager Instance { get; private set; }
        
        // Relay state
        public bool IsInitialized { get; private set; }
        public bool IsAuthenticated { get; private set; }
        public bool IsHostingRelay { get; private set; }
        public bool IsConnectedToRelay { get; private set; }
        
        // Current relay session
        public string CurrentJoinCode { get; private set; }
        public string CurrentAllocationId { get; private set; }
        
        // Events
        public event Action OnRelayInitialized;
        public event Action<string> OnRelayError;
        public event Action<string> OnJoinCodeGenerated;
        public event Action OnRelayConnected;
        public event Action OnRelayDisconnected;
        
        private Allocation hostAllocation;
        private JoinAllocation clientAllocation;
        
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
        
        private async void Start()
        {
            if (enableRelay)
            {
                await InitializeRelay();
            }
        }
        
        /// <summary>
        /// Initialize Unity Services and Relay
        /// </summary>
        public async Task<bool> InitializeRelay()
        {
            if (IsInitialized)
            {
                LogDebug("Relay already initialized");
                return true;
            }
            
            try
            {
                LogDebug("Initializing Unity Services...");
                
                // Initialize Unity Services
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                {
                    await UnityServices.InitializeAsync();
                }
                
                // Authenticate if enabled
                if (autoAuthenticate && !IsAuthenticated)
                {
                    await AuthenticateAnonymously();
                }
                
                IsInitialized = true;
                OnRelayInitialized?.Invoke();
                
                LogDebug("Relay initialized successfully");
                return true;
            }
            catch (Exception e)
            {
                LogError($"Failed to initialize Relay: {e.Message}");
                OnRelayError?.Invoke($"Relay initialization failed: {e.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Authenticate user anonymously
        /// </summary>
        private async Task<bool> AuthenticateAnonymously()
        {
            try
            {
                if (AuthenticationService.Instance.IsSignedIn)
                {
                    IsAuthenticated = true;
                    LogDebug($"Already authenticated: {AuthenticationService.Instance.PlayerId}");
                    return true;
                }
                
                LogDebug("Authenticating anonymously...");
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
                
                IsAuthenticated = true;
                LogDebug($"Authentication successful: {AuthenticationService.Instance.PlayerId}");
                return true;
            }
            catch (Exception e)
            {
                LogError($"Authentication failed: {e.Message}");
                OnRelayError?.Invoke($"Authentication failed: {e.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Create a relay allocation and start hosting
        /// </summary>
        public async Task<string> StartRelayHost()
        {
            if (!IsInitialized || !IsAuthenticated)
            {
                LogError("Relay not initialized or authenticated");
                OnRelayError?.Invoke("Relay not ready");
                return null;
            }
            
            try
            {
                LogDebug($"Creating relay allocation for {maxConnections} players...");
                
                // Create allocation
                CreateAllocationRequest allocationRequest = new CreateAllocationRequest
                {
                    MaxConnections = maxConnections
                };
                
                if (!string.IsNullOrEmpty(region))
                {
                    allocationRequest.Region = region;
                }
                
                hostAllocation = await RelayService.Instance.CreateAllocationAsync(allocationRequest);
                CurrentAllocationId = hostAllocation.AllocationId.ToString();
                
                LogDebug($"Allocation created: {CurrentAllocationId}");
                
                // Get join code
                string joinCode = await RelayService.Instance.GetJoinCodeAsync(hostAllocation.AllocationId);
                CurrentJoinCode = joinCode;
                
                LogDebug($"Join code generated: {(showConnectionCodes ? joinCode : "[HIDDEN]")}");
                
                // Configure transport for relay
                ConfigureTransportForRelay(hostAllocation);
                
                IsHostingRelay = true;
                OnJoinCodeGenerated?.Invoke(joinCode);
                
                LogDebug("Relay host started successfully");
                return joinCode;
            }
            catch (Exception e)
            {
                LogError($"Failed to start relay host: {e.Message}");
                OnRelayError?.Invoke($"Failed to start relay host: {e.Message}");
                return null;
            }
        }
        
        /// <summary>
        /// Join a relay using a join code
        /// </summary>
        public async Task<bool> JoinRelay(string joinCode)
        {
            if (!IsInitialized || !IsAuthenticated)
            {
                LogError("Relay not initialized or authenticated");
                OnRelayError?.Invoke("Relay not ready");
                return false;
            }
            
            if (string.IsNullOrEmpty(joinCode))
            {
                LogError("Join code is empty");
                OnRelayError?.Invoke("Invalid join code");
                return false;
            }
            
            try
            {
                LogDebug($"Joining relay with code: {(showConnectionCodes ? joinCode : "[HIDDEN]")}");
                
                // Join allocation
                JoinAllocationRequest joinRequest = new JoinAllocationRequest
                {
                    // Additional configuration can be added here
                };
                
                clientAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode, joinRequest);
                CurrentJoinCode = joinCode;
                
                LogDebug($"Joined allocation: {clientAllocation.AllocationId}");
                
                // Configure transport for relay
                ConfigureTransportForRelay(clientAllocation);
                
                IsConnectedToRelay = true;
                OnRelayConnected?.Invoke();
                
                LogDebug("Successfully joined relay");
                return true;
            }
            catch (Exception e)
            {
                LogError($"Failed to join relay: {e.Message}");
                OnRelayError?.Invoke($"Failed to join relay: {e.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// Configure Mirror transport for relay connection
        /// </summary>
        private void ConfigureTransportForRelay(Allocation allocation)
        {
            try
            {
                // Get relay server data
                var relayServerData = new RelayServerData(allocation, "dtls");
                
                // Configure KCP transport for relay
                var kcpTransport = FindObjectOfType<kcp2k.KcpTransport>();
                if (kcpTransport != null)
                {
                    // Set relay server endpoint
                    kcpTransport.Port = (ushort)allocation.RelayServer.Port;
                    
                    LogDebug($"Configured KCP transport for relay: {allocation.RelayServer.IpV4}:{allocation.RelayServer.Port}");
                }
                
                // Update MultiTransportManager
                if (MultiTransportManager.Instance != null)
                {
                    MultiTransportManager.Instance.SetConnectionType(MultiTransportManager.ConnectionType.Online);
                }
                
                LogDebug("Transport configured for relay");
            }
            catch (Exception e)
            {
                LogError($"Failed to configure transport for relay: {e.Message}");
                throw;
            }
        }
        
        /// <summary>
        /// Configure Mirror transport for relay connection (client version)
        /// </summary>
        private void ConfigureTransportForRelay(JoinAllocation allocation)
        {
            try
            {
                // Get relay server data
                var relayServerData = new RelayServerData(allocation, "dtls");
                
                // Configure KCP transport for relay
                var kcpTransport = FindObjectOfType<kcp2k.KcpTransport>();
                if (kcpTransport != null)
                {
                    // Set relay server endpoint
                    kcpTransport.Port = (ushort)allocation.RelayServer.Port;
                    
                    LogDebug($"Configured KCP transport for relay: {allocation.RelayServer.IpV4}:{allocation.RelayServer.Port}");
                }
                
                // Update MultiTransportManager
                if (MultiTransportManager.Instance != null)
                {
                    MultiTransportManager.Instance.SetConnectionType(MultiTransportManager.ConnectionType.Online);
                }
                
                LogDebug("Transport configured for relay");
            }
            catch (Exception e)
            {
                LogError($"Failed to configure transport for relay: {e.Message}");
                throw;
            }
        }
        
        /// <summary>
        /// Start server using relay
        /// </summary>
        public async Task<bool> StartServerWithRelay()
        {
            string joinCode = await StartRelayHost();
            
            if (string.IsNullOrEmpty(joinCode))
            {
                return false;
            }
            
            try
            {
                // Start Mirror server
                bool success = MultiTransportManager.Instance.StartServer(MultiTransportManager.ConnectionType.Online);
                
                if (success)
                {
                    LogDebug("Server started with relay successfully");
                    return true;
                }
                else
                {
                    LogError("Failed to start Mirror server with relay");
                    await LeaveRelay();
                    return false;
                }
            }
            catch (Exception e)
            {
                LogError($"Error starting server with relay: {e.Message}");
                await LeaveRelay();
                return false;
            }
        }
        
        /// <summary>
        /// Connect to server using relay
        /// </summary>
        public async Task<bool> ConnectToServerWithRelay(string joinCode)
        {
            bool joined = await JoinRelay(joinCode);
            
            if (!joined)
            {
                return false;
            }
            
            try
            {
                // Connect Mirror client
                bool success = MultiTransportManager.Instance.StartClient(
                    MultiTransportManager.ConnectionType.Online,
                    "localhost", // Relay handles routing
                    0 // Port handled by relay
                );
                
                if (success)
                {
                    LogDebug("Client connected to server via relay");
                    return true;
                }
                else
                {
                    LogError("Failed to connect Mirror client via relay");
                    await LeaveRelay();
                    return false;
                }
            }
            catch (Exception e)
            {
                LogError($"Error connecting to server via relay: {e.Message}");
                await LeaveRelay();
                return false;
            }
        }
        
        /// <summary>
        /// Leave current relay session
        /// </summary>
        public async Task LeaveRelay()
        {
            try
            {
                if (IsHostingRelay || IsConnectedToRelay)
                {
                    LogDebug("Leaving relay session...");
                    
                    // Stop networking
                    MultiTransportManager.Instance?.StopNetworking();
                    
                    // Clear relay data
                    hostAllocation = null;
                    clientAllocation = null;
                    CurrentJoinCode = null;
                    CurrentAllocationId = null;
                    
                    IsHostingRelay = false;
                    IsConnectedToRelay = false;
                    
                    OnRelayDisconnected?.Invoke();
                    
                    LogDebug("Left relay session");
                }
            }
            catch (Exception e)
            {
                LogError($"Error leaving relay: {e.Message}");
            }
            
            await Task.CompletedTask;
        }
        
        /// <summary>
        /// Get available regions for relay
        /// </summary>
        public async Task<string[]> GetAvailableRegions()
        {
            try
            {
                if (!IsInitialized || !IsAuthenticated)
                {
                    LogError("Relay not initialized");
                    return new string[0];
                }
                
                var regions = await RelayService.Instance.ListRegionsAsync();
                string[] regionIds = new string[regions.Count];
                
                for (int i = 0; i < regions.Count; i++)
                {
                    regionIds[i] = regions[i].Id;
                }
                
                LogDebug($"Available regions: {string.Join(", ", regionIds)}");
                return regionIds;
            }
            catch (Exception e)
            {
                LogError($"Failed to get regions: {e.Message}");
                return new string[0];
            }
        }
        
        /// <summary>
        /// Set relay region
        /// </summary>
        public void SetRegion(string newRegion)
        {
            region = newRegion;
            LogDebug($"Region set to: {region}");
        }
        
        /// <summary>
        /// Get connection quality info
        /// </summary>
        public RelayConnectionInfo GetConnectionInfo()
        {
            var info = new RelayConnectionInfo();
            
            if (IsHostingRelay && hostAllocation != null)
            {
                info.IsHost = true;
                info.AllocationId = hostAllocation.AllocationId.ToString();
                info.Region = hostAllocation.Region;
                info.JoinCode = CurrentJoinCode;
                info.RelayServerIP = hostAllocation.RelayServer.IpV4;
                info.RelayServerPort = hostAllocation.RelayServer.Port;
            }
            else if (IsConnectedToRelay && clientAllocation != null)
            {
                info.IsHost = false;
                info.AllocationId = clientAllocation.AllocationId.ToString();
                info.Region = clientAllocation.Region;
                info.JoinCode = CurrentJoinCode;
                info.RelayServerIP = clientAllocation.RelayServer.IpV4;
                info.RelayServerPort = clientAllocation.RelayServer.Port;
            }
            
            return info;
        }
        
        /// <summary>
        /// Check if relay is required for connection
        /// </summary>
        public static bool IsRelayRequired(string targetAddress)
        {
            // Check if target is public IP (not local)
            return !string.IsNullOrEmpty(targetAddress) &&
                   targetAddress != "localhost" &&
                   targetAddress != "127.0.0.1" &&
                   !targetAddress.StartsWith("192.168.") &&
                   !targetAddress.StartsWith("10.") &&
                   !targetAddress.StartsWith("172.");
        }
        
        private void LogDebug(string message)
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[RelayManager] {message}");
            }
        }
        
        private void LogError(string message)
        {
            Debug.LogError($"[RelayManager] {message}");
        }
        
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
        
        private async void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && (IsHostingRelay || IsConnectedToRelay))
            {
                await LeaveRelay();
            }
        }
        
        private async void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && (IsHostingRelay || IsConnectedToRelay))
            {
                await LeaveRelay();
            }
        }
    }
    
    /// <summary>
    /// Information about current relay connection
    /// </summary>
    [System.Serializable]
    public class RelayConnectionInfo
    {
        public bool IsHost;
        public string AllocationId;
        public string Region;
        public string JoinCode;
        public string RelayServerIP;
        public int RelayServerPort;
        public DateTime ConnectedAt = DateTime.Now;
        
        public override string ToString()
        {
            return $"Relay {(IsHost ? "Host" : "Client")} - Region: {Region}, Server: {RelayServerIP}:{RelayServerPort}";
        }
    }
    
    /// <summary>
    /// Helper class for Unity Relay integration with Mirror
    /// </summary>
    public static class RelayExtensions
    {
        /// <summary>
        /// Start hosting with automatic relay setup
        /// </summary>
        public static async Task<string> StartHostWithRelay(this MultiTransportManager transportManager)
        {
            if (RelayManager.Instance == null)
            {
                Debug.LogError("RelayManager not found!");
                return null;
            }
            
            await RelayManager.Instance.InitializeRelay();
            return await RelayManager.Instance.StartRelayHost();
        }
        
        /// <summary>
        /// Connect to host using relay join code
        /// </summary>
        public static async Task<bool> ConnectWithRelay(this MultiTransportManager transportManager, string joinCode)
        {
            if (RelayManager.Instance == null)
            {
                Debug.LogError("RelayManager not found!");
                return false;
            }
            
            await RelayManager.Instance.InitializeRelay();
            return await RelayManager.Instance.ConnectToServerWithRelay(joinCode);
        }
    }
}