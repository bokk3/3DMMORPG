using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Mirror;

namespace MMORPG.UI
{
    /// <summary>
    /// Comprehensive Multiplayer UI system for hosting, joining, and server management
    /// Features RuneScape-inspired styling and user-friendly interface
    /// </summary>
    public class MultiplayerUI : MonoBehaviour
    {
        [Header("UI Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject hostServerPanel;
        [SerializeField] private GameObject joinServerPanel;
        [SerializeField] private GameObject serverBrowserPanel;
        [SerializeField] private GameObject connectingPanel;
        [SerializeField] private GameObject serverStatusPanel;
        
        [Header("Main Menu")]
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private TextMeshProUGUI versionText;
        
        [Header("Host Server")]
        [SerializeField] private TMP_InputField serverNameInput;
        [SerializeField] private TMP_InputField serverDescriptionInput;
        [SerializeField] private TMP_InputField maxPlayersInput;
        [SerializeField] private TMP_InputField portInput;
        [SerializeField] private Toggle lanToggle;
        [SerializeField] private Toggle onlineToggle;
        [SerializeField] private Toggle passwordToggle;
        [SerializeField] private TMP_InputField passwordInput;
        [SerializeField] private Button startServerButton;
        [SerializeField] private Button backFromHostButton;
        
        [Header("Join Server")]
        [SerializeField] private Button joinLANButton;
        [SerializeField] private Button joinOnlineButton;
        [SerializeField] private Button directConnectButton;
        [SerializeField] private Button backFromJoinButton;
        
        [Header("Server Browser")]
        [SerializeField] private Transform serverListContent;
        [SerializeField] private GameObject serverEntryPrefab;
        [SerializeField] private Button refreshButton;
        [SerializeField] private Button backFromBrowserButton;
        [SerializeField] private TextMeshProUGUI serverCountText;
        [SerializeField] private TMP_InputField serverFilterInput;
        
        [Header("Direct Connect")]
        [SerializeField] private TMP_InputField ipAddressInput;
        [SerializeField] private TMP_InputField connectPortInput;
        [SerializeField] private Button connectButton;
        [SerializeField] private Button cancelConnectButton;
        
        [Header("Connection Status")]
        [SerializeField] private TextMeshProUGUI connectionStatusText;
        [SerializeField] private Slider connectionProgressSlider;
        [SerializeField] private Button cancelConnectionButton;
        
        [Header("Server Status (In-Game)")]
        [SerializeField] private TextMeshProUGUI playerCountText;
        [SerializeField] private TextMeshProUGUI uptimeText;
        [SerializeField] private TextMeshProUGUI pingText;
        [SerializeField] private Button disconnectButton;
        
        [Header("Styling")]
        [SerializeField] private Color runeScapeGold = new Color(1f, 0.84f, 0f);
        [SerializeField] private Color runeScapeBrown = new Color(0.4f, 0.2f, 0.1f);
        [SerializeField] private Font runeScapeFont;
        
        public static MultiplayerUI Instance { get; private set; }
        
        // UI State
        private UIPanel currentPanel = UIPanel.MainMenu;
        private List<ServerEntryUI> serverEntries = new List<ServerEntryUI>();
        private bool isConnecting = false;
        
        // Events
        public event Action<string, int, bool> OnHostServer;
        public event Action<string, int> OnJoinServer;
        public event Action OnDisconnect;
        
        public enum UIPanel
        {
            MainMenu,
            HostServer,
            JoinServer,
            ServerBrowser,
            DirectConnect,
            Connecting,
            ServerStatus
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
            
            InitializeUI();
        }
        
        private void Start()
        {
            SetupEventHandlers();
            ApplyRuneScapeStyling();
            ShowPanel(UIPanel.MainMenu);
            
            // Set version text
            if (versionText != null)
                versionText.text = $"Version {Application.version}";
        }
        
        /// <summary>
        /// Initialize UI components and references
        /// </summary>
        private void InitializeUI()
        {
            // Ensure all panels exist
            if (mainMenuPanel == null)
                Debug.LogError("[MultiplayerUI] Main Menu Panel not assigned!");
            
            if (serverEntryPrefab == null)
                Debug.LogError("[MultiplayerUI] Server Entry Prefab not assigned!");
            
            // Set default values
            if (serverNameInput != null)
                serverNameInput.text = "My MMORPG Server";
            
            if (maxPlayersInput != null)
                maxPlayersInput.text = "100";
            
            if (portInput != null)
                portInput.text = "7777";
            
            if (connectPortInput != null)
                connectPortInput.text = "7777";
            
            Debug.Log("[MultiplayerUI] UI initialized");
        }
        
        /// <summary>
        /// Set up button event handlers
        /// </summary>
        private void SetupEventHandlers()
        {
            // Main Menu
            if (hostButton != null)
                hostButton.onClick.AddListener(() => ShowPanel(UIPanel.HostServer));
            
            if (joinButton != null)
                joinButton.onClick.AddListener(() => ShowPanel(UIPanel.JoinServer));
            
            if (quitButton != null)
                quitButton.onClick.AddListener(QuitApplication);
            
            // Host Server
            if (startServerButton != null)
                startServerButton.onClick.AddListener(StartServer);
            
            if (backFromHostButton != null)
                backFromHostButton.onClick.AddListener(() => ShowPanel(UIPanel.MainMenu));
            
            if (passwordToggle != null)
                passwordToggle.onValueChanged.AddListener(OnPasswordToggleChanged);
            
            // Join Server
            if (joinLANButton != null)
                joinLANButton.onClick.AddListener(() => ShowServerBrowser(true));
            
            if (joinOnlineButton != null)
                joinOnlineButton.onClick.AddListener(() => ShowServerBrowser(false));
            
            if (directConnectButton != null)
                directConnectButton.onClick.AddListener(() => ShowPanel(UIPanel.DirectConnect));
            
            if (backFromJoinButton != null)
                backFromJoinButton.onClick.AddListener(() => ShowPanel(UIPanel.MainMenu));
            
            // Server Browser
            if (refreshButton != null)
                refreshButton.onClick.AddListener(RefreshServerList);
            
            if (backFromBrowserButton != null)
                backFromBrowserButton.onClick.AddListener(() => ShowPanel(UIPanel.JoinServer));
            
            if (serverFilterInput != null)
                serverFilterInput.onValueChanged.AddListener(OnServerFilterChanged);
            
            // Direct Connect
            if (connectButton != null)
                connectButton.onClick.AddListener(DirectConnect);
            
            if (cancelConnectButton != null)
                cancelConnectButton.onClick.AddListener(() => ShowPanel(UIPanel.JoinServer));
            
            // Connection
            if (cancelConnectionButton != null)
                cancelConnectionButton.onClick.AddListener(CancelConnection);
            
            // Server Status
            if (disconnectButton != null)
                disconnectButton.onClick.AddListener(DisconnectFromServer);
            
            Debug.Log("[MultiplayerUI] Event handlers set up");
        }
        
        /// <summary>
        /// Apply RuneScape-inspired styling to UI elements
        /// </summary>
        private void ApplyRuneScapeStyling()
        {
            // Apply styling to buttons
            Button[] buttons = FindObjectsOfType<Button>();
            foreach (Button button in buttons)
            {
                ApplyButtonStyling(button);
            }
            
            // Apply styling to input fields
            TMP_InputField[] inputFields = FindObjectsOfType<TMP_InputField>();
            foreach (TMP_InputField inputField in inputFields)
            {
                ApplyInputFieldStyling(inputField);
            }
            
            // Apply styling to text elements
            TextMeshProUGUI[] texts = FindObjectsOfType<TextMeshProUGUI>();
            foreach (TextMeshProUGUI text in texts)
            {
                ApplyTextStyling(text);
            }
            
            Debug.Log("[MultiplayerUI] RuneScape styling applied");
        }
        
        private void ApplyButtonStyling(Button button)
        {
            if (button == null) return;
            
            // Set colors
            ColorBlock colors = button.colors;
            colors.normalColor = runeScapeBrown;
            colors.highlightedColor = runeScapeGold;
            colors.pressedColor = Color.yellow;
            colors.selectedColor = runeScapeGold;
            button.colors = colors;
            
            // Set font if available
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            if (text != null && runeScapeFont != null)
            {
                text.color = runeScapeGold;
                text.fontStyle = FontStyles.Bold;
            }
        }
        
        private void ApplyInputFieldStyling(TMP_InputField inputField)
        {
            if (inputField == null) return;
            
            // Set colors
            ColorBlock colors = inputField.colors;
            colors.normalColor = runeScapeBrown;
            colors.highlightedColor = runeScapeGold;
            colors.selectedColor = runeScapeGold;
            inputField.colors = colors;
            
            // Set text color
            if (inputField.textComponent != null)
            {
                inputField.textComponent.color = Color.white;
            }
        }
        
        private void ApplyTextStyling(TextMeshProUGUI text)
        {
            if (text == null) return;
            
            // Set default colors
            if (text.color == Color.black || text.color.a < 0.1f)
            {
                text.color = runeScapeGold;
            }
            
            // Apply font if available
            if (runeScapeFont != null)
            {
                text.fontStyle = FontStyles.Bold;
            }
        }
        
        /// <summary>
        /// Show specified UI panel
        /// </summary>
        public void ShowPanel(UIPanel panel)
        {
            // Hide all panels
            mainMenuPanel?.SetActive(false);
            hostServerPanel?.SetActive(false);
            joinServerPanel?.SetActive(false);
            serverBrowserPanel?.SetActive(false);
            connectingPanel?.SetActive(false);
            serverStatusPanel?.SetActive(false);
            
            // Show requested panel
            switch (panel)
            {
                case UIPanel.MainMenu:
                    mainMenuPanel?.SetActive(true);
                    break;
                case UIPanel.HostServer:
                    hostServerPanel?.SetActive(true);
                    break;
                case UIPanel.JoinServer:
                    joinServerPanel?.SetActive(true);
                    break;
                case UIPanel.ServerBrowser:
                    serverBrowserPanel?.SetActive(true);
                    RefreshServerList();
                    break;
                case UIPanel.DirectConnect:
                    // Show direct connect within join server panel
                    joinServerPanel?.SetActive(true);
                    break;
                case UIPanel.Connecting:
                    connectingPanel?.SetActive(true);
                    break;
                case UIPanel.ServerStatus:
                    serverStatusPanel?.SetActive(true);
                    break;
            }
            
            currentPanel = panel;
            Debug.Log($"[MultiplayerUI] Switched to panel: {panel}");
        }
        
        /// <summary>
        /// Start hosting a server
        /// </summary>
        private void StartServer()
        {
            try
            {
                string serverName = serverNameInput?.text ?? "MMORPG Server";
                string description = serverDescriptionInput?.text ?? "A Unity MMORPG Server";
                int maxPlayers = int.Parse(maxPlayersInput?.text ?? "100");
                int port = int.Parse(portInput?.text ?? "7777");
                bool isLAN = lanToggle?.isOn ?? true;
                bool hasPassword = passwordToggle?.isOn ?? false;
                string password = passwordInput?.text ?? "";
                
                // Validate input
                if (string.IsNullOrEmpty(serverName))
                {
                    ShowMessage("Server name cannot be empty!");
                    return;
                }
                
                if (maxPlayers < 1 || maxPlayers > 1000)
                {
                    ShowMessage("Max players must be between 1 and 1000!");
                    return;
                }
                
                if (port < 1024 || port > 65535)
                {
                    ShowMessage("Port must be between 1024 and 65535!");
                    return;
                }
                
                // Update server configuration
                if (LANDiscovery.Instance != null)
                {
                    LANDiscovery.Instance.UpdateServerInfo(serverName, description, maxPlayers);
                }
                
                // Start server
                var connectionType = isLAN ? 
                    Networking.MultiTransportManager.ConnectionType.LAN : 
                    Networking.MultiTransportManager.ConnectionType.Online;
                
                bool success = Networking.MultiTransportManager.Instance.StartServer(connectionType, port);
                
                if (success)
                {
                    ShowPanel(UIPanel.ServerStatus);
                    ShowMessage($"Server '{serverName}' started successfully!");
                    
                    // Start LAN advertising if needed
                    if (isLAN && LANDiscovery.Instance != null)
                    {
                        LANDiscovery.Instance.StartAdvertising();
                    }
                }
                else
                {
                    ShowMessage("Failed to start server!");
                }
            }
            catch (Exception e)
            {
                ShowMessage($"Error starting server: {e.Message}");
                Debug.LogError($"[MultiplayerUI] Server start error: {e.Message}");
            }
        }
        
        /// <summary>
        /// Show server browser for LAN or Online servers
        /// </summary>
        private void ShowServerBrowser(bool isLAN)
        {
            ShowPanel(UIPanel.ServerBrowser);
            
            if (isLAN)
            {
                // Start LAN discovery
                if (LANDiscovery.Instance != null)
                {
                    LANDiscovery.Instance.StartDiscovery();
                }
            }
            else
            {
                // TODO: Implement online server browser
                ShowMessage("Online server browser not yet implemented!");
            }
        }
        
        /// <summary>
        /// Refresh the server list
        /// </summary>
        private void RefreshServerList()
        {
            ClearServerList();
            
            if (LANDiscovery.Instance != null && LANDiscovery.Instance.IsDiscovering)
            {
                LANDiscovery.Instance.RefreshServers();
                PopulateLANServers();
            }
            
            UpdateServerCount();
        }
        
        /// <summary>
        /// Clear the server list UI
        /// </summary>
        private void ClearServerList()
        {
            foreach (var entry in serverEntries)
            {
                if (entry != null && entry.gameObject != null)
                {
                    Destroy(entry.gameObject);
                }
            }
            serverEntries.Clear();
        }
        
        /// <summary>
        /// Populate LAN servers in the browser
        /// </summary>
        private void PopulateLANServers()
        {
            if (LANDiscovery.Instance == null || serverListContent == null)
                return;
            
            var servers = LANDiscovery.Instance.DiscoveredServers;
            
            foreach (var server in servers.Values)
            {
                if (serverEntryPrefab != null)
                {
                    GameObject entryObj = Instantiate(serverEntryPrefab, serverListContent);
                    ServerEntryUI entry = entryObj.GetComponent<ServerEntryUI>();
                    
                    if (entry != null)
                    {
                        entry.Setup(server, OnServerEntryClicked);
                        serverEntries.Add(entry);
                    }
                }
            }
        }
        
        /// <summary>
        /// Handle server entry click
        /// </summary>
        private void OnServerEntryClicked(Networking.LANServerInfo serverInfo)
        {
            if (serverInfo != null)
            {
                ConnectToServer(serverInfo.IPAddress, serverInfo.Port);
            }
        }
        
        /// <summary>
        /// Direct connect to server
        /// </summary>
        private void DirectConnect()
        {
            try
            {
                string ipAddress = ipAddressInput?.text ?? "localhost";
                int port = int.Parse(connectPortInput?.text ?? "7777");
                
                if (string.IsNullOrEmpty(ipAddress))
                {
                    ShowMessage("IP Address cannot be empty!");
                    return;
                }
                
                ConnectToServer(ipAddress, port);
            }
            catch (Exception e)
            {
                ShowMessage($"Invalid connection details: {e.Message}");
            }
        }
        
        /// <summary>
        /// Connect to a server
        /// </summary>
        private void ConnectToServer(string address, int port)
        {
            if (isConnecting)
            {
                ShowMessage("Already connecting to a server!");
                return;
            }
            
            try
            {
                ShowPanel(UIPanel.Connecting);
                isConnecting = true;
                
                UpdateConnectionStatus($"Connecting to {address}:{port}...", 0.1f);
                
                // Determine connection type
                var connectionType = address.Contains("localhost") || address.StartsWith("192.168.") || address.StartsWith("10.") ?
                    Networking.MultiTransportManager.ConnectionType.LAN :
                    Networking.MultiTransportManager.ConnectionType.Online;
                
                bool success = Networking.MultiTransportManager.Instance.StartClient(connectionType, address, port);
                
                if (!success)
                {
                    isConnecting = false;
                    ShowMessage("Failed to initiate connection!");
                    ShowPanel(UIPanel.JoinServer);
                }
            }
            catch (Exception e)
            {
                isConnecting = false;
                ShowMessage($"Connection error: {e.Message}");
                ShowPanel(UIPanel.JoinServer);
                Debug.LogError($"[MultiplayerUI] Connection error: {e.Message}");
            }
        }
        
        /// <summary>
        /// Cancel ongoing connection
        /// </summary>
        private void CancelConnection()
        {
            if (isConnecting)
            {
                Networking.MultiTransportManager.Instance.StopNetworking();
                isConnecting = false;
                ShowMessage("Connection cancelled");
            }
            
            ShowPanel(UIPanel.JoinServer);
        }
        
        /// <summary>
        /// Disconnect from current server
        /// </summary>
        private void DisconnectFromServer()
        {
            Networking.MultiTransportManager.Instance.StopNetworking();
            OnDisconnect?.Invoke();
            ShowPanel(UIPanel.MainMenu);
            ShowMessage("Disconnected from server");
        }
        
        /// <summary>
        /// Update connection status display
        /// </summary>
        private void UpdateConnectionStatus(string status, float progress)
        {
            if (connectionStatusText != null)
                connectionStatusText.text = status;
            
            if (connectionProgressSlider != null)
                connectionProgressSlider.value = progress;
        }
        
        /// <summary>
        /// Update server count display
        /// </summary>
        private void UpdateServerCount()
        {
            if (serverCountText != null)
            {
                int count = LANDiscovery.Instance?.DiscoveredServers.Count ?? 0;
                serverCountText.text = $"Servers Found: {count}";
            }
        }
        
        /// <summary>
        /// Handle server filter input
        /// </summary>
        private void OnServerFilterChanged(string filter)
        {
            // TODO: Implement server filtering
            Debug.Log($"[MultiplayerUI] Server filter: {filter}");
        }
        
        /// <summary>
        /// Handle password toggle change
        /// </summary>
        private void OnPasswordToggleChanged(bool enabled)
        {
            if (passwordInput != null)
            {
                passwordInput.gameObject.SetActive(enabled);
            }
        }
        
        /// <summary>
        /// Show a message to the user
        /// </summary>
        private void ShowMessage(string message)
        {
            Debug.Log($"[MultiplayerUI] {message}");
            // TODO: Implement proper message display system
        }
        
        /// <summary>
        /// Quit the application
        /// </summary>
        private void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        
        /// <summary>
        /// Update server status display (called from game loop)
        /// </summary>
        public void UpdateServerStatus()
        {
            if (currentPanel != UIPanel.ServerStatus)
                return;
            
            if (NetworkManager.singleton != null && NetworkManager.singleton.isNetworkActive)
            {
                // Update player count
                if (playerCountText != null)
                {
                    playerCountText.text = $"Players: {NetworkManager.singleton.numPlayers}";
                }
                
                // Update uptime (if server)
                if (uptimeText != null && NetworkManager.singleton.isServer)
                {
                    var uptime = DateTime.Now - (Networking.DedicatedServerController.Instance?.StartTime ?? DateTime.Now);
                    uptimeText.text = $"Uptime: {uptime:hh\\:mm\\:ss}";
                }
                
                // Update ping (if client)
                if (pingText != null && NetworkManager.singleton.isClient)
                {
                    // TODO: Implement ping calculation
                    pingText.text = "Ping: --ms";
                }
            }
        }
        
        private void Update()
        {
            // Update UI based on network state
            if (currentPanel == UIPanel.ServerStatus)
            {
                UpdateServerStatus();
            }
            
            // Handle connection state changes
            if (isConnecting && NetworkManager.singleton != null)
            {
                if (NetworkManager.singleton.isClient && NetworkClient.isConnected)
                {
                    isConnecting = false;
                    ShowPanel(UIPanel.ServerStatus);
                    ShowMessage("Connected successfully!");
                }
                else if (!NetworkManager.singleton.isNetworkActive)
                {
                    isConnecting = false;
                    ShowMessage("Connection failed!");
                    ShowPanel(UIPanel.JoinServer);
                }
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
    
    /// <summary>
    /// UI component for individual server entries in the browser
    /// </summary>
    public class ServerEntryUI : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private TextMeshProUGUI serverNameText;
        [SerializeField] private TextMeshProUGUI playerCountText;
        [SerializeField] private TextMeshProUGUI pingText;
        [SerializeField] private TextMeshProUGUI descriptionText;
        [SerializeField] private Button joinButton;
        [SerializeField] private Image lockIcon;
        
        private Networking.LANServerInfo serverInfo;
        private System.Action<Networking.LANServerInfo> onJoinClicked;
        
        public void Setup(Networking.LANServerInfo info, System.Action<Networking.LANServerInfo> joinCallback)
        {
            serverInfo = info;
            onJoinClicked = joinCallback;
            
            // Update UI elements
            if (serverNameText != null)
                serverNameText.text = info.ServerName;
            
            if (playerCountText != null)
                playerCountText.text = $"{info.CurrentPlayers}/{info.MaxPlayers}";
            
            if (pingText != null)
                pingText.text = $"{info.GetPing():F0}ms";
            
            if (descriptionText != null)
                descriptionText.text = info.Description;
            
            if (lockIcon != null)
                lockIcon.gameObject.SetActive(info.HasPassword);
            
            // Set up join button
            if (joinButton != null)
            {
                joinButton.onClick.RemoveAllListeners();
                joinButton.onClick.AddListener(() => onJoinClicked?.Invoke(serverInfo));
                joinButton.interactable = !info.IsFull();
            }
            
            // Apply styling
            ApplyRuneScapeStyling();
        }
        
        private void ApplyRuneScapeStyling()
        {
            Color goldColor = new Color(1f, 0.84f, 0f);
            Color brownColor = new Color(0.4f, 0.2f, 0.1f);
            
            if (serverNameText != null)
                serverNameText.color = goldColor;
            
            if (joinButton != null)
            {
                ColorBlock colors = joinButton.colors;
                colors.normalColor = brownColor;
                colors.highlightedColor = goldColor;
                joinButton.colors = colors;
            }
        }
    }
}