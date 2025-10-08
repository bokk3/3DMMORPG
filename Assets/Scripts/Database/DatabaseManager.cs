using UnityEngine;
using System.Collections.Generic;
using System.IO;
using MMORPG.Player;

namespace MMORPG.Database
{
    [System.Serializable]
    public class PlayerData
    {
        public int playerId;
        public string playerName;
        public PlayerStats stats;
        public Vector3 lastPosition;
        public Vector3 lastRotation;
        public string lastSceneName;
        public System.DateTime lastLoginTime;
        public float totalPlayTime;
        
        public PlayerData()
        {
            stats = new PlayerStats();
            lastPosition = Vector3.zero;
            lastRotation = Vector3.zero;
            lastSceneName = "MainWorld";
            lastLoginTime = System.DateTime.Now;
            totalPlayTime = 0f;
        }
    }
    
    [System.Serializable]
    public class WorldData
    {
        public List<PlayerData> players;
        public System.DateTime lastSaveTime;
        
        public WorldData()
        {
            players = new List<PlayerData>();
            lastSaveTime = System.DateTime.Now;
        }
    }
    
    public class DatabaseManager : MonoBehaviour
    {
        public static DatabaseManager Instance { get; private set; }
        
        [Header("Database Settings")]
        public string databasePath = "GameData";
        public string playerDataFile = "players.json";
        public string worldDataFile = "world.json";
        public float autoSaveInterval = 300f; // 5 minutes
        
        private WorldData worldData;
        private Dictionary<int, PlayerData> playerCache = new Dictionary<int, PlayerData>();
        private string fullDatabasePath;
        private float lastSaveTime;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeDatabase();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Update()
        {
            // Auto-save periodically
            if (Time.time - lastSaveTime >= autoSaveInterval)
            {
                SaveAllData();
                lastSaveTime = Time.time;
            }
        }
        
        private void InitializeDatabase()
        {
            // Set up database path
            fullDatabasePath = Path.Combine(Application.persistentDataPath, databasePath);
            
            // Create directory if it doesn't exist
            if (!Directory.Exists(fullDatabasePath))
            {
                Directory.CreateDirectory(fullDatabasePath);
                Debug.Log($"Created database directory: {fullDatabasePath}");
            }
            
            // Load existing data
            LoadWorldData();
            
            Debug.Log("Database initialized successfully");
        }
        
        #region Data Loading
        
        private void LoadWorldData()
        {
            string worldFilePath = Path.Combine(fullDatabasePath, worldDataFile);
            
            if (File.Exists(worldFilePath))
            {
                try
                {
                    string jsonData = File.ReadAllText(worldFilePath);
                    worldData = JsonUtility.FromJson<WorldData>(jsonData);
                    
                    // Populate player cache
                    playerCache.Clear();
                    foreach (PlayerData player in worldData.players)
                    {
                        playerCache[player.playerId] = player;
                    }
                    
                    Debug.Log($"Loaded world data with {worldData.players.Count} players");
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"Failed to load world data: {e.Message}");
                    worldData = new WorldData();
                }
            }
            else
            {
                // Create new world data if file doesn't exist
                worldData = new WorldData();
                Debug.Log("Created new world data");
            }
        }
        
        public PlayerData LoadPlayerData(int playerId)
        {
            if (playerCache.ContainsKey(playerId))
            {
                return playerCache[playerId];
            }
            
            // Player not found in cache, return null
            return null;
        }
        
        public PlayerData LoadPlayerData(string playerName)
        {
            foreach (PlayerData player in worldData.players)
            {
                if (player.playerName == playerName)
                {
                    return player;
                }
            }
            
            return null;
        }
        
        #endregion
        
        #region Data Saving
        
        public void SavePlayerData(PlayerData playerData)
        {
            if (playerData == null) return;
            
            // Update cache
            playerCache[playerData.playerId] = playerData;
            
            // Update world data
            bool playerExists = false;
            for (int i = 0; i < worldData.players.Count; i++)
            {
                if (worldData.players[i].playerId == playerData.playerId)
                {
                    worldData.players[i] = playerData;
                    playerExists = true;
                    break;
                }
            }
            
            if (!playerExists)
            {
                worldData.players.Add(playerData);
            }
            
            Debug.Log($"Player data saved for {playerData.playerName} (ID: {playerData.playerId})");
        }
        
        public void SaveAllData()
        {
            SaveWorldData();
        }
        
        private void SaveWorldData()
        {
            try
            {
                worldData.lastSaveTime = System.DateTime.Now;
                
                string jsonData = JsonUtility.ToJson(worldData, true);
                string worldFilePath = Path.Combine(fullDatabasePath, worldDataFile);
                
                File.WriteAllText(worldFilePath, jsonData);
                
                Debug.Log($"World data saved with {worldData.players.Count} players");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save world data: {e.Message}");
            }
        }
        
        #endregion
        
        #region Player Management
        
        public PlayerData CreateNewPlayer(string playerName)
        {
            // Generate new player ID
            int newPlayerId = GetNextPlayerId();
            
            PlayerData newPlayer = new PlayerData
            {
                playerId = newPlayerId,
                playerName = playerName,
                lastLoginTime = System.DateTime.Now
            };
            
            // Save the new player
            SavePlayerData(newPlayer);
            
            Debug.Log($"Created new player: {playerName} with ID: {newPlayerId}");
            return newPlayer;
        }
        
        public void UpdatePlayerData(PlayerController player)
        {
            if (player == null) return;
            
            PlayerData playerData = LoadPlayerData(player.playerId);
            if (playerData == null)
            {
                // Create new player data if it doesn't exist
                playerData = CreateNewPlayer(player.playerName);
            }
            
            // Update player data from PlayerController
            playerData.playerName = player.playerName;
            playerData.stats = player.stats;
            playerData.lastPosition = player.transform.position;
            playerData.lastRotation = player.transform.eulerAngles;
            playerData.lastSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            playerData.lastLoginTime = System.DateTime.Now;
            
            // Save updated data
            SavePlayerData(playerData);
        }
        
        public void ApplyPlayerData(PlayerController player, PlayerData playerData)
        {
            if (player == null || playerData == null) return;
            
            // Apply stats
            player.stats = playerData.stats;
            
            // Apply position (you might want to do this more carefully in a real game)
            player.transform.position = playerData.lastPosition;
            player.transform.eulerAngles = playerData.lastRotation;
            
            Debug.Log($"Applied player data to {player.playerName}");
        }
        
        private int GetNextPlayerId()
        {
            int maxId = 0;
            foreach (PlayerData player in worldData.players)
            {
                if (player.playerId > maxId)
                {
                    maxId = player.playerId;
                }
            }
            return maxId + 1;
        }
        
        public bool PlayerExists(string playerName)
        {
            return LoadPlayerData(playerName) != null;
        }
        
        public bool PlayerExists(int playerId)
        {
            return playerCache.ContainsKey(playerId);
        }
        
        #endregion
        
        #region Statistics
        
        public int GetTotalPlayerCount()
        {
            return worldData.players.Count;
        }
        
        public List<PlayerData> GetTopPlayersByLevel(int count = 10)
        {
            List<PlayerData> sortedPlayers = new List<PlayerData>(worldData.players);
            sortedPlayers.Sort((a, b) => b.stats.level.CompareTo(a.stats.level));
            
            if (sortedPlayers.Count > count)
            {
                sortedPlayers = sortedPlayers.GetRange(0, count);
            }
            
            return sortedPlayers;
        }
        
        public PlayerData GetPlayerRank(int playerId)
        {
            List<PlayerData> sortedPlayers = GetTopPlayersByLevel(worldData.players.Count);
            
            for (int i = 0; i < sortedPlayers.Count; i++)
            {
                if (sortedPlayers[i].playerId == playerId)
                {
                    return sortedPlayers[i];
                }
            }
            
            return null;
        }
        
        #endregion
        
        #region Quest Data Management
        
        public void SavePlayerQuests(Quests.PlayerQuestData questData)
        {
            try
            {
                string questsPath = Path.Combine(fullDatabasePath, "Quests");
                if (!Directory.Exists(questsPath))
                {
                    Directory.CreateDirectory(questsPath);
                }
                
                string questFilePath = Path.Combine(questsPath, $"{questData.playerName}_quests.json");
                string questJson = JsonUtility.ToJson(questData, true);
                File.WriteAllText(questFilePath, questJson);
                
                Debug.Log($"Saved quest data for player: {questData.playerName}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save quest data for {questData.playerName}: {e.Message}");
            }
        }
        
        public Quests.PlayerQuestData LoadPlayerQuests(string playerName)
        {
            try
            {
                string questsPath = Path.Combine(fullDatabasePath, "Quests");
                string questFilePath = Path.Combine(questsPath, $"{playerName}_quests.json");
                
                if (File.Exists(questFilePath))
                {
                    string questJson = File.ReadAllText(questFilePath);
                    Quests.PlayerQuestData questData = JsonUtility.FromJson<Quests.PlayerQuestData>(questJson);
                    
                    Debug.Log($"Loaded quest data for player: {playerName} - Active: {questData.activeQuests?.Count ?? 0}, Completed: {questData.completedQuests?.Count ?? 0}");
                    return questData;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to load quest data for {playerName}: {e.Message}");
            }
            
            return null;
        }
        
        public void DeletePlayerQuests(string playerName)
        {
            try
            {
                string questsPath = Path.Combine(fullDatabasePath, "Quests");
                string questFilePath = Path.Combine(questsPath, $"{playerName}_quests.json");
                
                if (File.Exists(questFilePath))
                {
                    File.Delete(questFilePath);
                    Debug.Log($"Deleted quest data for player: {playerName}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to delete quest data for {playerName}: {e.Message}");
            }
        }
        
        #endregion
        
        #region Exploration Data Management
        
        public void SavePlayerExploration(World.PlayerExplorationData explorationData)
        {
            try
            {
                string explorationPath = Path.Combine(fullDatabasePath, "Exploration");
                if (!Directory.Exists(explorationPath))
                {
                    Directory.CreateDirectory(explorationPath);
                }
                
                string explorationFilePath = Path.Combine(explorationPath, $"{explorationData.playerName}_exploration.json");
                string explorationJson = JsonUtility.ToJson(explorationData, true);
                File.WriteAllText(explorationFilePath, explorationJson);
                
                Debug.Log($"Saved exploration data for player: {explorationData.playerName}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save exploration data for {explorationData.playerName}: {e.Message}");
            }
        }
        
        public World.PlayerExplorationData LoadPlayerExploration(string playerName)
        {
            try
            {
                string explorationPath = Path.Combine(fullDatabasePath, "Exploration");
                string explorationFilePath = Path.Combine(explorationPath, $"{playerName}_exploration.json");
                
                if (File.Exists(explorationFilePath))
                {
                    string explorationJson = File.ReadAllText(explorationFilePath);
                    World.PlayerExplorationData explorationData = JsonUtility.FromJson<World.PlayerExplorationData>(explorationJson);
                    
                    Debug.Log($"Loaded exploration data for player: {playerName}");
                    return explorationData;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to load exploration data for {playerName}: {e.Message}");
            }
            
            return null;
        }
        
        public void DeletePlayerExploration(string playerName)
        {
            try
            {
                string explorationPath = Path.Combine(fullDatabasePath, "Exploration");
                string explorationFilePath = Path.Combine(explorationPath, $"{playerName}_exploration.json");
                
                if (File.Exists(explorationFilePath))
                {
                    File.Delete(explorationFilePath);
                    Debug.Log($"Deleted exploration data for player: {playerName}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to delete exploration data for {playerName}: {e.Message}");
            }
        }
        
        #endregion
        
        #region Guild Data Management
        
        public void SaveAllGuilds(Guilds.GuildDatabase guildDatabase)
        {
            try
            {
                string guildPath = Path.Combine(fullDatabasePath, "Guilds");
                if (!Directory.Exists(guildPath))
                {
                    Directory.CreateDirectory(guildPath);
                }
                
                string guildFilePath = Path.Combine(guildPath, "all_guilds.json");
                string guildJson = JsonUtility.ToJson(guildDatabase, true);
                File.WriteAllText(guildFilePath, guildJson);
                
                Debug.Log($"Saved {guildDatabase.allGuilds?.Count ?? 0} guilds to database");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save guild data: {e.Message}");
            }
        }
        
        public Guilds.GuildDatabase LoadAllGuilds()
        {
            try
            {
                string guildPath = Path.Combine(fullDatabasePath, "Guilds");
                string guildFilePath = Path.Combine(guildPath, "all_guilds.json");
                
                if (File.Exists(guildFilePath))
                {
                    string guildJson = File.ReadAllText(guildFilePath);
                    Guilds.GuildDatabase guildDatabase = JsonUtility.FromJson<Guilds.GuildDatabase>(guildJson);
                    
                    Debug.Log($"Loaded {guildDatabase.allGuilds?.Count ?? 0} guilds from database");
                    return guildDatabase;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to load guild data: {e.Message}");
            }
            
            return new Guilds.GuildDatabase { allGuilds = new List<Guilds.Guild>() };
        }
        
        public void DeleteGuild(int guildId)
        {
            try
            {
                var guildDatabase = LoadAllGuilds();
                if (guildDatabase?.allGuilds != null)
                {
                    guildDatabase.allGuilds.RemoveAll(g => g.guildId == guildId);
                    SaveAllGuilds(guildDatabase);
                    Debug.Log($"Deleted guild with ID: {guildId}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to delete guild {guildId}: {e.Message}");
            }
        }
        
        #endregion
        
        #region PvP Data Management
        
        public void SavePvPData(PvP.PvPDatabase pvpDatabase)
        {
            try
            {
                string pvpPath = Path.Combine(fullDatabasePath, "PvP");
                if (!Directory.Exists(pvpPath))
                {
                    Directory.CreateDirectory(pvpPath);
                }
                
                string pvpFilePath = Path.Combine(pvpPath, "pvp_data.json");
                string pvpJson = JsonUtility.ToJson(pvpDatabase, true);
                File.WriteAllText(pvpFilePath, pvpJson);
                
                Debug.Log($"Saved PvP data for {pvpDatabase.allPvPPlayers?.Count ?? 0} players");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save PvP data: {e.Message}");
            }
        }
        
        public PvP.PvPDatabase LoadPvPData()
        {
            try
            {
                string pvpPath = Path.Combine(fullDatabasePath, "PvP");
                string pvpFilePath = Path.Combine(pvpPath, "pvp_data.json");
                
                if (File.Exists(pvpFilePath))
                {
                    string pvpJson = File.ReadAllText(pvpFilePath);
                    PvP.PvPDatabase pvpDatabase = JsonUtility.FromJson<PvP.PvPDatabase>(pvpJson);
                    
                    Debug.Log($"Loaded PvP data for {pvpDatabase.allPvPPlayers?.Count ?? 0} players");
                    return pvpDatabase;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to load PvP data: {e.Message}");
            }
            
            return new PvP.PvPDatabase { allPvPPlayers = new Dictionary<int, PvP.PvPPlayer>() };
        }
        
        public void ClearPvPData()
        {
            try
            {
                string pvpPath = Path.Combine(fullDatabasePath, "PvP");
                string pvpFilePath = Path.Combine(pvpPath, "pvp_data.json");
                
                if (File.Exists(pvpFilePath))
                {
                    File.Delete(pvpFilePath);
                    Debug.Log("Cleared PvP data");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to clear PvP data: {e.Message}");
            }
        }
        
        #endregion
        
        #region Cleanup
        
        public void DeletePlayerData(int playerId)
        {
            if (playerCache.ContainsKey(playerId))
            {
                playerCache.Remove(playerId);
            }
            
            for (int i = worldData.players.Count - 1; i >= 0; i--)
            {
                if (worldData.players[i].playerId == playerId)
                {
                    worldData.players.RemoveAt(i);
                    break;
                }
            }
            
            Debug.Log($"Deleted player data for ID: {playerId}");
        }
        
        public void ClearAllData()
        {
            worldData = new WorldData();
            playerCache.Clear();
            
            string worldFilePath = Path.Combine(fullDatabasePath, worldDataFile);
            if (File.Exists(worldFilePath))
            {
                File.Delete(worldFilePath);
            }
            
            Debug.Log("All player data cleared");
        }
        
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveAllData();
            }
        }
        
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
            {
                SaveAllData();
            }
        }
        
        private void OnDestroy()
        {
            SaveAllData();
        }
        
        #endregion
    }
}