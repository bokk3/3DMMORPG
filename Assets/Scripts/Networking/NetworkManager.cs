using UnityEngine;
using Mirror;
using System.Collections.Generic;

namespace MMORPG.Networking
{
    public enum PacketType
    {
        Connect = 1,
        Disconnect = 2,
        PlayerMovement = 3,
        PlayerAction = 4,
        ChatMessage = 5,
        WorldUpdate = 6
    }
    
    [System.Serializable]
    public struct NetworkPacket : NetworkMessage
    {
        public PacketType packetType;
        public uint playerId;
        public string data;
        public float timestamp;
        
        public NetworkPacket(PacketType type, uint id, string packetData)
        {
            packetType = type;
            playerId = id;
            data = packetData;
            timestamp = Time.time;
        }
    }
    
    public class MMORPGNetworkManager : NetworkManager
    {
        public static MMORPGNetworkManager Instance { get; private set; }
        
        [Header("MMORPG Settings")]
        public GameObject playerPrefab;
        public Transform[] spawnPoints;
        public bool autoStart = true;
        
        [Header("Game Settings")]
        public int maxPlayersPerServer = 100;
        public float respawnTime = 5f;
        
        // Connected players tracking
        private Dictionary<uint, GameObject> connectedPlayers = new Dictionary<uint, GameObject>();
        private Queue<NetworkPacket> messageQueue = new Queue<NetworkPacket>();
        
        // Events
        public System.Action<uint> OnPlayerConnected;
        public System.Action<uint> OnPlayerDisconnected;
        public System.Action<NetworkPacket> OnPacketReceived;
        
        public override void Awake()
        {
            base.Awake();
            
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }
            
            // Register network message handlers
            NetworkServer.RegisterHandler<NetworkPacket>(OnServerReceivePacket);
            NetworkClient.RegisterHandler<NetworkPacket>(OnClientReceivePacket);
        }
        
        public override void Start()
        {
            base.Start();
            
            if (autoStart)
            {
                // Auto-start will be handled by Mirror's NetworkManager
                Debug.Log("MMORPG Network Manager initialized");
            }
        }
        
        private void Update()
        {
            ProcessMessageQueue();
        }
        
        #region Mirror Network Manager Overrides
        
        public override void OnStartServer()
        {
            base.OnStartServer();
            Debug.Log("MMORPG Server started successfully!");
            
            // Initialize server-side systems
            if (GameManagement.GameManager.Instance != null)
            {
                GameManagement.GameManager.Instance.OnServerStarted();
            }
        }
        
        public override void OnStopServer()
        {
            base.OnStopServer();
            Debug.Log("MMORPG Server stopped");
            
            connectedPlayers.Clear();
        }
        
        public override void OnStartClient()
        {
            base.OnStartClient();
            Debug.Log("MMORPG Client started");
        }
        
        public override void OnStopClient()
        {
            base.OnStopClient();
            Debug.Log("MMORPG Client stopped");
        }
        
        public override void OnServerConnect(NetworkConnectionToClient conn)
        {
            base.OnServerConnect(conn);
            
            Debug.Log($"Player {conn.connectionId} connected to server");
            OnPlayerConnected?.Invoke(conn.connectionId);
            
            // Send welcome message
            NetworkPacket welcomePacket = new NetworkPacket(PacketType.Connect, conn.connectionId, "Welcome to the MMORPG!");
            conn.Send(welcomePacket);
        }
        
        public override void OnServerDisconnect(NetworkConnectionToClient conn)
        {
            // Remove player from tracking
            if (connectedPlayers.ContainsKey(conn.connectionId))
            {
                GameObject playerObj = connectedPlayers[conn.connectionId];
                connectedPlayers.Remove(conn.connectionId);
                
                // Notify other systems
                OnPlayerDisconnected?.Invoke(conn.connectionId);
            }
            
            Debug.Log($"Player {conn.connectionId} disconnected from server");
            base.OnServerDisconnect(conn);
        }
        
        public override void OnClientConnect()
        {
            base.OnClientConnect();
            Debug.Log("Successfully connected to server!");
            
            // Notify UI
            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.OnConnectedToServer();
            }
        }
        
        public override void OnClientDisconnect()
        {
            base.OnClientDisconnect();
            Debug.Log("Disconnected from server");
            
            // Notify UI
            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.OnDisconnectedFromServer();
            }
        }
        
        public override void OnServerAddPlayer(NetworkConnectionToClient conn)
        {
            // Check if player has selected character data
            string characterName = PlayerPrefs.GetString("SelectedCharacterName", $"Player_{conn.connectionId}");
            string characterClass = PlayerPrefs.GetString("SelectedCharacterClass", "Warrior");
            int characterLevel = PlayerPrefs.GetInt("SelectedCharacterLevel", 1);
            
            // Get spawn position
            Transform spawnPoint = GetSpawnPoint();
            Vector3 spawnPosition = spawnPoint != null ? spawnPoint.position : Vector3.zero;
            Quaternion spawnRotation = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;
            
            // Instantiate player
            GameObject player = Instantiate(playerPrefab, spawnPosition, spawnRotation);
            
            // Configure player with character data
            var playerController = player.GetComponent<Player.PlayerController>();
            if (playerController != null)
            {
                playerController.playerId = (int)conn.connectionId;
                playerController.playerName = characterName;
                
                // Load character stats from database if available
                if (Database.DatabaseManager.Instance != null)
                {
                    var playerData = Database.DatabaseManager.Instance.LoadPlayerData(characterName);
                    if (playerData != null)
                    {
                        Database.DatabaseManager.Instance.ApplyPlayerData(playerController, playerData);
                    }
                    else
                    {
                        // Set initial stats based on character class
                        SetInitialClassStats(playerController, characterClass);
                    }
                }
                
                // Initialize combat system
                InitializeCombatSystem(player, characterClass, characterLevel);
            }
            
            // Add player to tracking
            connectedPlayers[conn.connectionId] = player;
            
            // Spawn player on network
            NetworkServer.AddPlayerForConnection(conn, player);
            
            Debug.Log($"Character {characterName} (Class: {characterClass}) spawned for connection {conn.connectionId}");
        }
        
        private void SetInitialClassStats(Player.PlayerController player, string characterClass)
        {
            // Set stats based on character class
            switch (characterClass.ToLower())
            {
                case "warrior":
                    player.stats.strength = 15;
                    player.stats.intelligence = 8;
                    player.stats.agility = 10;
                    player.stats.vitality = 17;
                    player.stats.maxHealth = 120;
                    player.stats.health = 120;
                    break;
                case "mage":
                    player.stats.strength = 7;
                    player.stats.intelligence = 17;
                    player.stats.agility = 9;
                    player.stats.vitality = 12;
                    player.stats.maxMana = 80;
                    player.stats.mana = 80;
                    break;
                case "archer":
                    player.stats.strength = 11;
                    player.stats.intelligence = 10;
                    player.stats.agility = 16;
                    player.stats.vitality = 13;
                    player.stats.maxHealth = 110;
                    player.stats.health = 110;
                    break;
                case "rogue":
                    player.stats.strength = 12;
                    player.stats.intelligence = 11;
                    player.stats.agility = 15;
                    player.stats.vitality = 12;
                    player.stats.maxHealth = 105;
                    player.stats.health = 105;
                    break;
                default:
                    // Default balanced stats
                    break;
            }
        }
        
        private Transform GetSpawnPoint()
        {
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                return spawnPoints[Random.Range(0, spawnPoints.Length)];
            }
            return null;
        }
        
        #endregion
        
        #region Message Handling
        
        private void OnServerReceivePacket(NetworkConnectionToClient conn, NetworkPacket packet)
        {
            // Process packet on server
            Debug.Log($"Server received packet from {conn.connectionId}: {packet.packetType}");
            
            switch (packet.packetType)
            {
                case PacketType.ChatMessage:
                    // Broadcast chat message to all clients
                    BroadcastPacket(packet);
                    break;
                case PacketType.PlayerAction:
                    // Handle player action
                    HandlePlayerAction(conn, packet);
                    break;
                default:
                    // Queue for processing
                    lock (messageQueue)
                    {
                        messageQueue.Enqueue(packet);
                    }
                    break;
            }
        }
        
        private void OnClientReceivePacket(NetworkPacket packet)
        {
            Debug.Log($"Client received packet: {packet.packetType}");
            
            // Queue for main thread processing
            lock (messageQueue)
            {
                messageQueue.Enqueue(packet);
            }
        }
        
        private void ProcessMessageQueue()
        {
            lock (messageQueue)
            {
                while (messageQueue.Count > 0)
                {
                    NetworkPacket packet = messageQueue.Dequeue();
                    OnPacketReceived?.Invoke(packet);
                    
                    // Handle specific packet types
                    HandlePacket(packet);
                }
            }
        }
        
        private void HandlePacket(NetworkPacket packet)
        {
            switch (packet.packetType)
            {
                case PacketType.ChatMessage:
                    if (UI.UIManager.Instance != null)
                    {
                        UI.UIManager.Instance.AddChatMessage(packet.data);
                    }
                    break;
                case PacketType.PlayerMovement:
                    // Handle player movement sync
                    break;
                case PacketType.WorldUpdate:
                    // Handle world state updates
                    break;
            }
        }
        
        private void HandlePlayerAction(NetworkConnectionToClient conn, NetworkPacket packet)
        {
            // Validate and process player action
            if (connectedPlayers.ContainsKey(conn.connectionId))
            {
                GameObject playerObj = connectedPlayers[conn.connectionId];
                var playerController = playerObj.GetComponent<Player.PlayerController>();
                
                if (playerController != null)
                {
                    // Process the action (attack, use item, etc.)
                    playerController.ProcessNetworkAction(packet.data);
                }
            }
        }
        
        
        private void InitializeCombatSystem(GameObject player, string characterClass, int characterLevel)
        {
            // Add CombatSystem component if it doesn't exist
            Combat.CombatSystem combatSystem = player.GetComponent<Combat.CombatSystem>();
            if (combatSystem == null)
            {
                combatSystem = player.AddComponent<Combat.CombatSystem>();
            }
            
            // Initialize PlayerController combat stats
            var playerController = player.GetComponent<Player.PlayerController>();
            if (playerController != null)
            {
                playerController.InitializeCombatStats();
            }
            
            Debug.Log($"Combat system initialized for {characterClass} level {characterLevel}");
        }
        
        #endregion
        
        #region Public Methods
        
        public void SendPacketToServer(NetworkPacket packet)
        {
            if (NetworkClient.isConnected)
            {
                NetworkClient.Send(packet);
            }
        }
        
        public void BroadcastPacket(NetworkPacket packet)
        {
            if (NetworkServer.active)
            {
                NetworkServer.SendToAll(packet);
            }
        }
        
        public void SendPacketToClient(uint connectionId, NetworkPacket packet)
        {
            if (NetworkServer.active && NetworkServer.connections.ContainsKey((int)connectionId))
            {
                NetworkServer.connections[(int)connectionId].Send(packet);
            }
        }
        
        public bool IsServer()
        {
            return NetworkServer.active;
        }
        
        public bool IsClient()
        {
            return NetworkClient.isConnected;
        }
        
        public bool IsConnected()
        {
            return NetworkServer.active || NetworkClient.isConnected;
        }
        
        public int GetConnectedPlayerCount()
        {
            return NetworkServer.active ? NetworkServer.connections.Count : 0;
        }
        
        public GameObject GetPlayerObject(uint connectionId)
        {
            return connectedPlayers.ContainsKey(connectionId) ? connectedPlayers[connectionId] : null;
        }
        
        #endregion
        
        #region Chat System Integration
        
        public void SendChatMessage(string message)
        {
            string playerName = "Unknown";
            
            // Get local player name
            if (NetworkClient.localPlayer != null)
            {
                var playerController = NetworkClient.localPlayer.GetComponent<Player.PlayerController>();
                if (playerController != null)
                {
                    playerName = playerController.playerName;
                }
            }
            
            string chatMessage = $"{playerName}: {message}";
            NetworkPacket packet = new NetworkPacket(PacketType.ChatMessage, 0, chatMessage);
            
            if (IsServer())
            {
                // Server broadcasts directly
                BroadcastPacket(packet);
            }
            else
            {
                // Client sends to server
                SendPacketToServer(packet);
            }
        }
        
        #endregion
    }
}