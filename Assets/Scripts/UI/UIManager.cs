using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MMORPG.Player;

namespace MMORPG.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }
        
        [Header("HUD Elements")]
        public GameObject hudPanel;
        public Slider healthBar;
        public Slider manaBar;
        public Slider experienceBar;
        public TextMeshProUGUI levelText;
        public TextMeshProUGUI healthText;
        public TextMeshProUGUI manaText;
        
        [Header("Chat System")]
        public GameObject chatPanel;
        public ScrollRect chatScrollRect;
        public TextMeshProUGUI chatText;
        public TMP_InputField chatInputField;
        public Button sendButton;
        
        [Header("Menu Panels")]
        public GameObject mainMenuPanel;
        public GameObject inventoryPanel;
        public GameObject characterPanel;
        public GameObject settingsPanel;
        
        [Header("Connection UI")]
        public GameObject connectionPanel;
        public TMP_InputField serverIPField;
        public TMP_InputField playerNameField;
        public Button connectButton;
        public Button hostButton;
        public TextMeshProUGUI connectionStatusText;
        
        private PlayerController localPlayer;
        private bool chatEnabled = false;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeUI();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            // Show connection panel initially
            ShowConnectionPanel();
        }
        
        private void Update()
        {
            HandleInput();
            UpdateHUD();
        }
        
        private void InitializeUI()
        {
            // Initialize button events
            if (sendButton != null)
            {
                sendButton.onClick.AddListener(SendChatMessage);
            }
            
            if (connectButton != null)
            {
                connectButton.onClick.AddListener(ConnectToServer);
            }
            
            if (hostButton != null)
            {
                hostButton.onClick.AddListener(HostServer);
            }
            
            // Initialize input field events
            if (chatInputField != null)
            {
                chatInputField.onEndEdit.AddListener(OnChatInputEndEdit);
            }
            
            // Hide all panels initially
            HideAllPanels();
        }
        
        private void HandleInput()
        {
            // Toggle chat
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                ToggleChat();
            }
            
            // Toggle inventory
            if (Input.GetKeyDown(KeyCode.I))
            {
                ToggleInventory();
            }
            
            // Toggle character panel
            if (Input.GetKeyDown(KeyCode.C))
            {
                ToggleCharacterPanel();
            }
            
            // Toggle settings
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ToggleSettings();
            }
        }
        
        private void UpdateHUD()
        {
            if (localPlayer == null)
            {
                // Try to find local player
                GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
                foreach (GameObject player in players)
                {
                    PlayerController pc = player.GetComponent<PlayerController>();
                    if (pc != null && pc.isLocalPlayer)
                    {
                        localPlayer = pc;
                        break;
                    }
                }
            }
            
            if (localPlayer != null && hudPanel != null && hudPanel.activeSelf)
            {
                // Update health bar
                if (healthBar != null)
                {
                    healthBar.value = localPlayer.GetHealthPercentage();
                }
                
                if (healthText != null)
                {
                    healthText.text = $"{localPlayer.stats.health}/{localPlayer.stats.maxHealth}";
                }
                
                // Update mana bar
                if (manaBar != null)
                {
                    manaBar.value = localPlayer.GetManaPercentage();
                }
                
                if (manaText != null)
                {
                    manaText.text = $"{localPlayer.stats.mana}/{localPlayer.stats.maxMana}";
                }
                
                // Update experience bar
                if (experienceBar != null)
                {
                    experienceBar.value = localPlayer.GetExperiencePercentage();
                }
                
                // Update level text
                if (levelText != null)
                {
                    levelText.text = $"Level {localPlayer.stats.level}";
                }
            }
        }
        
        #region Connection UI
        
        public void ShowConnectionPanel()
        {
            HideAllPanels();
            if (connectionPanel != null)
            {
                connectionPanel.SetActive(true);
            }
            
            // Enable cursor
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        
        public void HideConnectionPanel()
        {
            if (connectionPanel != null)
            {
                connectionPanel.SetActive(false);
            }
            
            ShowHUD();
        }
        
        private void ConnectToServer()
        {
            string serverIP = serverIPField != null ? serverIPField.text : "127.0.0.1";
            string playerName = playerNameField != null ? playerNameField.text : "Player";
            
            if (string.IsNullOrEmpty(playerName))
            {
                UpdateConnectionStatus("Please enter a player name");
                return;
            }
            
            UpdateConnectionStatus("Connecting to server...");
            
            // Set network manager to client mode using Mirror
            if (Networking.MMORPGNetworkManager.Instance != null)
            {
                var networkManager = Networking.MMORPGNetworkManager.Instance;
                networkManager.networkAddress = serverIP;
                networkManager.StartClient();
            }
        }
        
        private void HostServer()
        {
            string playerName = playerNameField != null ? playerNameField.text : "Host";
            
            if (string.IsNullOrEmpty(playerName))
            {
                UpdateConnectionStatus("Please enter a player name");
                return;
            }
            
            UpdateConnectionStatus("Starting server...");
            
            // Start server using Mirror
            if (Networking.MMORPGNetworkManager.Instance != null)
            {
                var networkManager = Networking.MMORPGNetworkManager.Instance;
                networkManager.StartHost(); // StartHost for local host with client
            }
        }
        
        private void UpdateConnectionStatus(string status)
        {
            if (connectionStatusText != null)
            {
                connectionStatusText.text = status;
            }
            Debug.Log($"Connection Status: {status}");
        }
        
        #endregion
        
        #region Chat System
        
        private void ToggleChat()
        {
            chatEnabled = !chatEnabled;
            
            if (chatPanel != null)
            {
                chatPanel.SetActive(chatEnabled);
            }
            
            if (chatEnabled)
            {
                if (chatInputField != null)
                {
                    chatInputField.ActivateInputField();
                }
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
        
        private void OnChatInputEndEdit(string message)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                SendChatMessage();
            }
        }
        
        private void SendChatMessage()
        {
            if (chatInputField != null && !string.IsNullOrEmpty(chatInputField.text))
            {
                string message = chatInputField.text;
                chatInputField.text = "";
                
                // Send message through Mirror network
                if (Networking.MMORPGNetworkManager.Instance != null)
                {
                    Networking.MMORPGNetworkManager.Instance.SendChatMessage(message);
                }
                
                // Deactivate input field
                chatInputField.DeactivateInputField();
            }
        }
        
        public void AddChatMessage(string message)
        {
            if (chatText != null)
            {
                chatText.text += $"\n{message}";
                
                // Scroll to bottom
                if (chatScrollRect != null)
                {
                    Canvas.ForceUpdateCanvases();
                    chatScrollRect.verticalNormalizedPosition = 0f;
                }
            }
        }
        
        #endregion
        
        #region Panel Management
        
        private void HideAllPanels()
        {
            if (hudPanel != null) hudPanel.SetActive(false);
            if (chatPanel != null) chatPanel.SetActive(false);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
            if (inventoryPanel != null) inventoryPanel.SetActive(false);
            if (characterPanel != null) characterPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (connectionPanel != null) connectionPanel.SetActive(false);
        }
        
        public void ShowHUD()
        {
            if (hudPanel != null)
            {
                hudPanel.SetActive(true);
            }
            
            // Lock cursor for gameplay
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        
        private void ToggleInventory()
        {
            if (inventoryPanel != null)
            {
                bool isActive = inventoryPanel.activeSelf;
                inventoryPanel.SetActive(!isActive);
                
                if (!isActive)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                else
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }
        
        private void ToggleCharacterPanel()
        {
            if (characterPanel != null)
            {
                bool isActive = characterPanel.activeSelf;
                characterPanel.SetActive(!isActive);
                
                if (!isActive)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                else
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }
        
        private void ToggleSettings()
        {
            if (settingsPanel != null)
            {
                bool isActive = settingsPanel.activeSelf;
                settingsPanel.SetActive(!isActive);
                
                if (!isActive)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                else
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }
        
        #endregion
        
        // Public methods for other systems to update UI
        public void ShowNotification(string message, float duration = 3f)
        {
            Debug.Log($"Notification: {message}");
            // TODO: Implement notification system
        }
        
        public void UpdatePlayerStats(PlayerController player)
        {
            if (player == localPlayer)
            {
                // Stats are updated automatically in UpdateHUD
                return;
            }
        }
        
        // Mirror Network Event Handlers
        public void OnConnectedToServer()
        {
            UpdateConnectionStatus("Connected to server!");
            HideConnectionPanel();
            Debug.Log("UI: Connected to server");
        }
        
        public void OnDisconnectedFromServer()
        {
            UpdateConnectionStatus("Disconnected from server");
            ShowConnectionPanel();
            Debug.Log("UI: Disconnected from server");
        }
        
        public void OnServerStarted()
        {
            UpdateConnectionStatus("Server started successfully!");
            HideConnectionPanel();
            Debug.Log("UI: Server started");
        }
        
        public void OnPlayerJoined(string playerName)
        {
            AddChatMessage($"<color=green>{playerName} joined the game</color>");
        }
        
        public void OnPlayerLeft(string playerName)
        {
            AddChatMessage($"<color=red>{playerName} left the game</color>");
        }
    }
}