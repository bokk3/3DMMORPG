using UnityEngine;
using System.Collections.Generic;

namespace MMORPG.GameManagement
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        
        [Header("Game Settings")]
        public string gameVersion = "0.1.0";
        public int maxPlayers = 100;
        public float tickRate = 20f;
        
        [Header("World Settings")]
        public Vector3 worldSpawnPoint = Vector3.zero;
        public float worldSize = 1000f;
        
        private Dictionary<int, GameObject> players = new Dictionary<int, GameObject>();
        private bool isGameInitialized = false;
        private bool isNetworkActive = false;
        private int connectedPlayers = 0;
        private float gameTimer = 0f;
        
        private void Awake()
        {
            // Singleton pattern
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeGame();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Update()
        {
            // Update game systems
            UpdateGameTimer();
            
            // Check network status
            if (Networking.MMORPGNetworkManager.Instance != null)
            {
                isNetworkActive = Networking.MMORPGNetworkManager.Instance.IsConnected();
                
                if (isNetworkActive)
                {
                    connectedPlayers = Networking.MMORPGNetworkManager.Instance.GetConnectedPlayerCount();
                }
            }
            
            // Handle input
            HandleInput();
        }
        
        private void InitializeGame()
        {
            Debug.Log($"Initializing 3D MMORPG - Version {gameVersion}");
            
            // Initialize game systems
            InitializeNetworking();
            InitializeDatabase();
            InitializeWorld();
            
            isGameInitialized = true;
            Debug.Log("Game initialization complete!");
        }
        
        private void InitializeNetworking()
        {
            // Initialize networking system
            Debug.Log("Initializing networking system...");
        }
        
        private void InitializeDatabase()
        {
            // Initialize database connection
            Debug.Log("Initializing database system...");
        }
        
        private void InitializeWorld()
        {
            // Initialize world systems
            Debug.Log("Initializing world systems...");
        }
        
        public void RegisterPlayer(int playerId, GameObject playerObject)
        {
            if (!players.ContainsKey(playerId))
            {
                players.Add(playerId, playerObject);
                Debug.Log($"Player {playerId} registered successfully");
            }
        }
        
        public void UnregisterPlayer(int playerId)
        {
            if (players.ContainsKey(playerId))
            {
                players.Remove(playerId);
                Debug.Log($"Player {playerId} unregistered");
            }
        }
        
        public GameObject GetPlayer(int playerId)
        {
            return players.ContainsKey(playerId) ? players[playerId] : null;
        }
        
        public Dictionary<int, GameObject> GetAllPlayers()
        {
            return new Dictionary<int, GameObject>(players);
        }
        
        public bool IsGameReady()
        {
            return isGameInitialized;
        }
        
        private void UpdateGameTimer()
        {
            gameTimer += Time.deltaTime;
        }
        
        private void HandleInput()
        {
            // Handle global game input (pause, quit, etc.)
            if (Input.GetKeyDown(KeyCode.F1))
            {
                ToggleDebugInfo();
            }
        }
        
        private void ToggleDebugInfo()
        {
            Debug.Log($"=== DEBUG INFO ===");
            Debug.Log($"Game Version: {gameVersion}");
            Debug.Log($"Game Time: {gameTimer:F2}s");
            Debug.Log($"Network Active: {isNetworkActive}");
            Debug.Log($"Connected Players: {connectedPlayers}");
            Debug.Log($"Registered Players: {players.Count}");
        }
        
        // Called by Mirror NetworkManager when server starts
        public void OnServerStarted()
        {
            Debug.Log("Server started - Game Manager notified");
            isNetworkActive = true;
        }
        
        // Called by Mirror NetworkManager when client connects
        public void OnClientConnected()
        {
            Debug.Log("Client connected - Game Manager notified");
            isNetworkActive = true;
        }
        
        // Network status accessors
        public bool IsNetworkActive()
        {
            return isNetworkActive;
        }
        
        public int GetConnectedPlayerCount()
        {
            return connectedPlayers;
        }
    }
}