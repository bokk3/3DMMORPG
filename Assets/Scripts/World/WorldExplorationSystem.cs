using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using System;

namespace MMORPG.World
{
    [System.Serializable]
    public class WorldZone
    {
        public int zoneId;
        public string zoneName;
        public string description;
        public ZoneType zoneType;
        public int recommendedLevel;
        public int maxLevel; // 0 = no limit
        public Bounds zoneBounds;
        public Vector3 spawnPoint;
        public List<int> connectedZones = new List<int>();
        public List<DiscoveryPoint> discoveryPoints = new List<DiscoveryPoint>();
        public List<ResourceNode> resourceNodes = new List<ResourceNode>();
        public bool isPvPZone;
        public bool isDiscovered;
        public DateTime discoveredTime;
        public int experienceReward = 100;
        public Color zoneColor = Color.white;
    }
    
    [System.Serializable]
    public class DiscoveryPoint
    {
        public int discoveryId;
        public string pointName;
        public string description;
        public Vector3 position;
        public float discoveryRadius = 5f;
        public int experienceReward = 50;
        public bool isDiscovered;
        public DiscoveryType discoveryType;
        public GameObject visualPrefab;
    }
    
    [System.Serializable]
    public class ResourceNode
    {
        public int nodeId;
        public string nodeName;
        public ResourceType resourceType;
        public Vector3 position;
        public int remainingResources;
        public int maxResources;
        public float respawnTime;
        public DateTime lastHarvestTime;
        public int requiredLevel;
        public List<ResourceDrop> possibleDrops = new List<ResourceDrop>();
    }
    
    [System.Serializable]
    public class ResourceDrop
    {
        public int itemId;
        public string itemName;
        public float dropChance;
        public int minAmount;
        public int maxAmount;
    }
    
    [System.Serializable]
    public class Waypoint
    {
        public int waypointId;
        public string waypointName;
        public Vector3 position;
        public int zoneId;
        public bool isDiscovered;
        public bool isActive = true;
        public int unlockLevel;
        public int travelCost = 10; // Gold cost
    }
    
    public enum ZoneType
    {
        StartingArea,
        Forest,
        Mountains,
        Desert,
        Swamp,
        Dungeon,
        City,
        PvPArena,
        Raid,
        Special
    }
    
    public enum DiscoveryType
    {
        Landmark,
        Ruins,
        Cave,
        Tower,
        Shrine,
        Treasure,
        ViewPoint,
        Portal,
        Camp,
        Mystery
    }
    
    public enum ResourceType
    {
        Herb,
        Ore,
        Wood,
        Crystal,
        Water,
        Food,
        Treasure,
        Magical
    }
    
    public class WorldExplorationSystem : NetworkBehaviour
    {
        [Header("World Configuration")]
        public List<WorldZone> worldZones = new List<WorldZone>();
        public List<Waypoint> waypoints = new List<Waypoint>();
        public WorldZone currentZone;
        
        [Header("Discovery Settings")]
        public float discoveryCheckInterval = 1f;
        public float waypointDiscoveryRadius = 8f;
        public GameObject discoveryEffectPrefab;
        public AudioClip discoverySound;
        
        [Header("Minimap")]
        public RenderTexture minimapTexture;
        public Camera minimapCamera;
        public float minimapZoom = 50f;
        public LayerMask minimapLayers = -1;
        
        [Header("Fast Travel")]
        public bool fastTravelEnabled = true;
        public float fastTravelCooldown = 300f; // 5 minutes
        public GameObject fastTravelEffect;
        
        // Events
        public static event Action<WorldZone> OnZoneEntered;
        public static event Action<WorldZone> OnZoneExited;
        public static event Action<DiscoveryPoint> OnDiscoveryMade;
        public static event Action<Waypoint> OnWaypointDiscovered;
        public static event Action<ResourceNode> OnResourceHarvested;
        public static event Action<Player.PlayerController, Vector3> OnFastTravel;
        
        private Player.PlayerController playerController;
        private List<DiscoveryPoint> discoveredPoints = new List<DiscoveryPoint>();
        private List<Waypoint> discoveredWaypoints = new List<Waypoint>();
        private float lastFastTravelTime;
        private Coroutine discoveryCoroutine;
        
        // Zone tracking
        private WorldZone previousZone;
        private Dictionary<int, float> zoneTimeSpent = new Dictionary<int, float>();
        private float currentZoneEntryTime;
        
        void Start()
        {
            playerController = GetComponent<Player.PlayerController>();
            
            if (isLocalPlayer)
            {
                LoadPlayerExplorationData();
                InitializeMinimap();
                discoveryCoroutine = StartCoroutine(DiscoveryUpdateLoop());
            }
            
            if (isServer)
            {
                InitializeWorldZones();
                InitializeResourceNodes();
            }
        }
        
        void LoadPlayerExplorationData()
        {
            if (Database.DatabaseManager.Instance != null && playerController != null)
            {
                var explorationData = Database.DatabaseManager.Instance.LoadPlayerExploration(playerController.playerName);
                if (explorationData != null)
                {
                    discoveredPoints = explorationData.discoveredPoints ?? new List<DiscoveryPoint>();
                    discoveredWaypoints = explorationData.discoveredWaypoints ?? new List<Waypoint>();
                    
                    // Mark discovered zones
                    foreach (var point in discoveredPoints)
                    {
                        var zone = worldZones.Find(z => z.zoneBounds.Contains(point.position));
                        if (zone != null)
                        {
                            zone.isDiscovered = true;
                        }
                    }
                }
            }
        }
        
        void InitializeMinimap()
        {
            if (minimapCamera == null)
            {
                // Create minimap camera
                GameObject minimapCameraObj = new GameObject("MinimapCamera");
                minimapCameraObj.transform.SetParent(transform);
                
                minimapCamera = minimapCameraObj.AddComponent<Camera>();
                minimapCamera.orthographic = true;
                minimapCamera.orthographicSize = minimapZoom;
                minimapCamera.cullingMask = minimapLayers;
                minimapCamera.clearFlags = CameraClearFlags.SolidColor;
                minimapCamera.backgroundColor = Color.black;
                minimapCamera.targetTexture = minimapTexture;
                minimapCamera.enabled = true;
            }
            
            // Position camera above player
            UpdateMinimapPosition();
        }
        
        void UpdateMinimapPosition()
        {
            if (minimapCamera != null)
            {
                Vector3 playerPos = transform.position;
                minimapCamera.transform.position = new Vector3(playerPos.x, playerPos.y + 100f, playerPos.z);
                minimapCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }
        }
        
        void InitializeWorldZones()
        {
            if (worldZones.Count == 0)
            {
                CreateDefaultWorldZones();
            }
            
            // Initialize zone bounds if not set
            foreach (var zone in worldZones)
            {
                if (zone.zoneBounds.size == Vector3.zero)
                {
                    zone.zoneBounds = new Bounds(zone.spawnPoint, new Vector3(100, 50, 100));
                }
            }
        }
        
        void CreateDefaultWorldZones()
        {
            // Starting Village
            WorldZone startingVillage = new WorldZone
            {
                zoneId = 1,
                zoneName = "Newbie Village",
                description = "A peaceful village where new adventurers begin their journey.",
                zoneType = ZoneType.StartingArea,
                recommendedLevel = 1,
                maxLevel = 10,
                spawnPoint = Vector3.zero,
                zoneBounds = new Bounds(Vector3.zero, new Vector3(50, 20, 50)),
                isPvPZone = false,
                experienceReward = 100,
                zoneColor = Color.green
            };
            
            // Add discovery points
            startingVillage.discoveryPoints.Add(new DiscoveryPoint
            {
                discoveryId = 101,
                pointName = "Village Center",
                description = "The heart of the newbie village",
                position = new Vector3(0, 0, 0),
                discoveryRadius = 10f,
                experienceReward = 25,
                discoveryType = DiscoveryType.Landmark
            });
            
            worldZones.Add(startingVillage);
            
            // Dark Forest
            WorldZone darkForest = new WorldZone
            {
                zoneId = 2,
                zoneName = "Dark Forest",
                description = "A mysterious forest filled with dangerous creatures.",
                zoneType = ZoneType.Forest,
                recommendedLevel = 5,
                maxLevel = 15,
                spawnPoint = new Vector3(60, 0, 0),
                zoneBounds = new Bounds(new Vector3(60, 0, 0), new Vector3(80, 30, 80)),
                isPvPZone = false,
                experienceReward = 200,
                zoneColor = Color.green
            };
            
            darkForest.discoveryPoints.Add(new DiscoveryPoint
            {
                discoveryId = 201,
                pointName = "Ancient Oak",
                description = "A massive oak tree that has stood for centuries",
                position = new Vector3(60, 0, 20),
                discoveryRadius = 8f,
                experienceReward = 75,
                discoveryType = DiscoveryType.Landmark
            });
            
            darkForest.discoveryPoints.Add(new DiscoveryPoint
            {
                discoveryId = 202,
                pointName = "Witch's Hut",
                description = "An abandoned hut deep in the forest",
                position = new Vector3(80, 0, -10),
                discoveryRadius = 5f,
                experienceReward = 100,
                discoveryType = DiscoveryType.Mystery
            });
            
            worldZones.Add(darkForest);
            
            // Mountain Pass
            WorldZone mountainPass = new WorldZone
            {
                zoneId = 3,
                zoneName = "Mountain Pass",
                description = "Treacherous mountain paths with breathtaking views.",
                zoneType = ZoneType.Mountains,
                recommendedLevel = 10,
                maxLevel = 20,
                spawnPoint = new Vector3(0, 20, 100),
                zoneBounds = new Bounds(new Vector3(0, 20, 100), new Vector3(100, 50, 60)),
                isPvPZone = false,
                experienceReward = 300,
                zoneColor = Color.gray
            };
            
            mountainPass.discoveryPoints.Add(new DiscoveryPoint
            {
                discoveryId = 301,
                pointName = "Eagle's Peak",
                description = "The highest point in the mountain range",
                position = new Vector3(0, 40, 120),
                discoveryRadius = 15f,
                experienceReward = 150,
                discoveryType = DiscoveryType.ViewPoint
            });
            
            worldZones.Add(mountainPass);
            
            // PvP Arena
            WorldZone pvpArena = new WorldZone
            {
                zoneId = 4,
                zoneName = "Battlegrounds",
                description = "A dangerous area where players fight for glory and rewards.",
                zoneType = ZoneType.PvPArena,
                recommendedLevel = 15,
                maxLevel = 0,
                spawnPoint = new Vector3(-100, 0, 0),
                zoneBounds = new Bounds(new Vector3(-100, 0, 0), new Vector3(60, 20, 60)),
                isPvPZone = true,
                experienceReward = 500,
                zoneColor = Color.red
            };
            
            worldZones.Add(pvpArena);
            
            // Create waypoints
            CreateDefaultWaypoints();
        }
        
        void CreateDefaultWaypoints()
        {
            waypoints.Add(new Waypoint
            {
                waypointId = 1,
                waypointName = "Village Center",
                position = Vector3.zero,
                zoneId = 1,
                unlockLevel = 1,
                travelCost = 0
            });
            
            waypoints.Add(new Waypoint
            {
                waypointId = 2,
                waypointName = "Forest Entrance",
                position = new Vector3(60, 0, 0),
                zoneId = 2,
                unlockLevel = 5,
                travelCost = 25
            });
            
            waypoints.Add(new Waypoint
            {
                waypointId = 3,
                waypointName = "Mountain Base",
                position = new Vector3(0, 0, 100),
                zoneId = 3,
                unlockLevel = 10,
                travelCost = 50
            });
            
            waypoints.Add(new Waypoint
            {
                waypointId = 4,
                waypointName = "Arena Gates",
                position = new Vector3(-100, 0, 0),
                zoneId = 4,
                unlockLevel = 15,
                travelCost = 100
            });
        }
        
        void InitializeResourceNodes()
        {
            foreach (var zone in worldZones)
            {
                GenerateResourceNodes(zone);
            }
        }
        
        void GenerateResourceNodes(WorldZone zone)
        {
            zone.resourceNodes.Clear();
            
            int nodeCount = UnityEngine.Random.Range(3, 8);
            
            for (int i = 0; i < nodeCount; i++)
            {
                Vector3 randomPos = zone.spawnPoint + new Vector3(
                    UnityEngine.Random.Range(-zone.zoneBounds.size.x / 2, zone.zoneBounds.size.x / 2),
                    0,
                    UnityEngine.Random.Range(-zone.zoneBounds.size.z / 2, zone.zoneBounds.size.z / 2)
                );
                
                ResourceType resourceType = GetResourceTypeForZone(zone.zoneType);
                
                ResourceNode node = new ResourceNode
                {
                    nodeId = zone.zoneId * 100 + i,
                    nodeName = GetResourceNodeName(resourceType),
                    resourceType = resourceType,
                    position = randomPos,
                    maxResources = UnityEngine.Random.Range(3, 8),
                    respawnTime = UnityEngine.Random.Range(300, 600), // 5-10 minutes
                    requiredLevel = zone.recommendedLevel
                };
                
                node.remainingResources = node.maxResources;
                node.possibleDrops = GetResourceDrops(resourceType);
                
                zone.resourceNodes.Add(node);
            }
        }
        
        ResourceType GetResourceTypeForZone(ZoneType zoneType)
        {
            switch (zoneType)
            {
                case ZoneType.Forest: return ResourceType.Wood;
                case ZoneType.Mountains: return ResourceType.Ore;
                case ZoneType.Desert: return ResourceType.Crystal;
                case ZoneType.Swamp: return ResourceType.Herb;
                default: return ResourceType.Herb;
            }
        }
        
        string GetResourceNodeName(ResourceType resourceType)
        {
            switch (resourceType)
            {
                case ResourceType.Wood: return "Oak Tree";
                case ResourceType.Ore: return "Iron Vein";
                case ResourceType.Herb: return "Healing Herbs";
                case ResourceType.Crystal: return "Mana Crystal";
                default: return "Resource Node";
            }
        }
        
        List<ResourceDrop> GetResourceDrops(ResourceType resourceType)
        {
            List<ResourceDrop> drops = new List<ResourceDrop>();
            
            switch (resourceType)
            {
                case ResourceType.Wood:
                    drops.Add(new ResourceDrop { itemId = 5001, itemName = "Oak Wood", dropChance = 0.8f, minAmount = 1, maxAmount = 3 });
                    drops.Add(new ResourceDrop { itemId = 5002, itemName = "Tree Sap", dropChance = 0.3f, minAmount = 1, maxAmount = 1 });
                    break;
                case ResourceType.Ore:
                    drops.Add(new ResourceDrop { itemId = 5011, itemName = "Iron Ore", dropChance = 0.7f, minAmount = 1, maxAmount = 2 });
                    drops.Add(new ResourceDrop { itemId = 5012, itemName = "Coal", dropChance = 0.5f, minAmount = 1, maxAmount = 2 });
                    break;
                case ResourceType.Herb:
                    drops.Add(new ResourceDrop { itemId = 5021, itemName = "Healing Herb", dropChance = 0.9f, minAmount = 1, maxAmount = 2 });
                    drops.Add(new ResourceDrop { itemId = 5022, itemName = "Mana Herb", dropChance = 0.4f, minAmount = 1, maxAmount = 1 });
                    break;
                case ResourceType.Crystal:
                    drops.Add(new ResourceDrop { itemId = 5031, itemName = "Mana Crystal", dropChance = 0.6f, minAmount = 1, maxAmount = 1 });
                    break;
            }
            
            return drops;
        }
        
        IEnumerator DiscoveryUpdateLoop()
        {
            while (true)
            {
                if (isLocalPlayer)
                {
                    CheckZoneTransitions();
                    CheckDiscoveryPoints();
                    CheckWaypointDiscovery();
                    UpdateMinimapPosition();
                }
                
                yield return new WaitForSeconds(discoveryCheckInterval);
            }
        }
        
        void CheckZoneTransitions()
        {
            WorldZone newZone = GetCurrentZone();
            
            if (newZone != currentZone)
            {
                if (currentZone != null)
                {
                    OnZoneExit(currentZone);
                }
                
                if (newZone != null)
                {
                    OnZoneEnter(newZone);
                }
                
                previousZone = currentZone;
                currentZone = newZone;
            }
        }
        
        WorldZone GetCurrentZone()
        {
            Vector3 playerPos = transform.position;
            
            foreach (var zone in worldZones)
            {
                if (zone.zoneBounds.Contains(playerPos))
                {
                    return zone;
                }
            }
            
            return null;
        }
        
        void OnZoneEnter(WorldZone zone)
        {
            currentZoneEntryTime = Time.time;
            
            // Check level restrictions
            if (zone.maxLevel > 0 && playerController.stats.level > zone.maxLevel)
            {
                UI.UIManager.Instance?.ShowMessage($"You are too high level for {zone.zoneName}!", Color.yellow);
            }
            else if (playerController.stats.level < zone.recommendedLevel)
            {
                UI.UIManager.Instance?.ShowMessage($"Warning: {zone.zoneName} is recommended for level {zone.recommendedLevel}+", Color.orange);
            }
            
            // Discovery bonus
            if (!zone.isDiscovered)
            {
                zone.isDiscovered = true;
                zone.discoveredTime = DateTime.Now;
                CmdReportZoneDiscovery(zone.zoneId);
                
                playerController.stats.experience += zone.experienceReward;
                UI.UIManager.Instance?.ShowMessage($"Discovered: {zone.zoneName} (+{zone.experienceReward} XP)", Color.cyan);
                
                if (discoveryEffectPrefab != null)
                {
                    Instantiate(discoveryEffectPrefab, transform.position, Quaternion.identity);
                }
            }
            
            UI.UIManager.Instance?.ShowMessage($"Entered: {zone.zoneName}", zone.zoneColor);
            OnZoneEntered?.Invoke(zone);
            
            Debug.Log($"Player entered zone: {zone.zoneName}");
        }
        
        void OnZoneExit(WorldZone zone)
        {
            // Track time spent in zone
            float timeSpent = Time.time - currentZoneEntryTime;
            if (zoneTimeSpent.ContainsKey(zone.zoneId))
            {
                zoneTimeSpent[zone.zoneId] += timeSpent;
            }
            else
            {
                zoneTimeSpent[zone.zoneId] = timeSpent;
            }
            
            OnZoneExited?.Invoke(zone);
            Debug.Log($"Player exited zone: {zone.zoneName} (spent {timeSpent:F1}s)");
        }
        
        void CheckDiscoveryPoints()
        {
            if (currentZone == null) return;
            
            Vector3 playerPos = transform.position;
            
            foreach (var discoveryPoint in currentZone.discoveryPoints)
            {
                if (discoveryPoint.isDiscovered) continue;
                
                float distance = Vector3.Distance(playerPos, discoveryPoint.position);
                if (distance <= discoveryPoint.discoveryRadius)
                {
                    DiscoverPoint(discoveryPoint);
                }
            }
        }
        
        void DiscoverPoint(DiscoveryPoint point)
        {
            point.isDiscovered = true;
            discoveredPoints.Add(point);
            
            // Give rewards
            playerController.stats.experience += point.experienceReward;
            
            // Visual and audio feedback
            if (discoveryEffectPrefab != null)
            {
                Instantiate(discoveryEffectPrefab, point.position, Quaternion.identity);
            }
            
            if (discoverySound != null && GetComponent<AudioSource>())
            {
                GetComponent<AudioSource>().PlayOneShot(discoverySound);
            }
            
            UI.UIManager.Instance?.ShowMessage($"Discovered: {point.pointName} (+{point.experienceReward} XP)", Color.gold);
            
            OnDiscoveryMade?.Invoke(point);
            CmdReportDiscovery(point.discoveryId, currentZone.zoneId);
            
            SavePlayerExplorationData();
        }
        
        void CheckWaypointDiscovery()
        {
            Vector3 playerPos = transform.position;
            
            foreach (var waypoint in waypoints)
            {
                if (waypoint.isDiscovered || playerController.stats.level < waypoint.unlockLevel) continue;
                
                float distance = Vector3.Distance(playerPos, waypoint.position);
                if (distance <= waypointDiscoveryRadius)
                {
                    DiscoverWaypoint(waypoint);
                }
            }
        }
        
        void DiscoverWaypoint(Waypoint waypoint)
        {
            waypoint.isDiscovered = true;
            discoveredWaypoints.Add(waypoint);
            
            UI.UIManager.Instance?.ShowMessage($"Waypoint Discovered: {waypoint.waypointName}", Color.blue);
            OnWaypointDiscovered?.Invoke(waypoint);
            
            SavePlayerExplorationData();
        }
        
        [Command]
        void CmdReportZoneDiscovery(int zoneId)
        {
            Debug.Log($"Player {playerController.playerName} discovered zone {zoneId}");
            
            // Server-side zone discovery logic
            RpcOnZoneDiscovered(zoneId);
        }
        
        [Command]  
        void CmdReportDiscovery(int discoveryId, int zoneId)
        {
            Debug.Log($"Player {playerController.playerName} discovered point {discoveryId} in zone {zoneId}");
            
            // Server-side discovery logic
            RpcOnDiscoveryMade(discoveryId, zoneId);
        }
        
        [ClientRpc]
        void RpcOnZoneDiscovered(int zoneId)
        {
            // Handle zone discovery for all clients
        }
        
        [ClientRpc]
        void RpcOnDiscoveryMade(int discoveryId, int zoneId)
        {
            // Handle discovery for all clients
        }
        
        public bool CanFastTravel()
        {
            return fastTravelEnabled && 
                   (Time.time - lastFastTravelTime >= fastTravelCooldown) &&
                   (currentZone == null || !currentZone.isPvPZone);
        }
        
        public void FastTravelToWaypoint(int waypointId)
        {
            if (!CanFastTravel()) return;
            
            Waypoint targetWaypoint = discoveredWaypoints.Find(w => w.waypointId == waypointId);
            if (targetWaypoint == null) return;
            
            // Check gold cost (would need inventory/currency system)
            // if (playerGold < targetWaypoint.travelCost) return;
            
            CmdFastTravel(waypointId);
        }
        
        [Command]
        void CmdFastTravel(int waypointId)
        {
            Waypoint targetWaypoint = waypoints.Find(w => w.waypointId == waypointId);
            if (targetWaypoint == null || !targetWaypoint.isActive) return;
            
            // Move player
            transform.position = targetWaypoint.position;
            lastFastTravelTime = Time.time;
            
            // Effects
            if (fastTravelEffect != null)
            {
                Instantiate(fastTravelEffect, transform.position, Quaternion.identity);
            }
            
            OnFastTravel?.Invoke(playerController, targetWaypoint.position);
            RpcOnFastTravel(targetWaypoint.waypointName);
            
            Debug.Log($"Player {playerController.playerName} fast traveled to {targetWaypoint.waypointName}");
        }
        
        [ClientRpc]
        void RpcOnFastTravel(string waypointName)
        {
            if (isLocalPlayer && UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowMessage($"Fast traveled to {waypointName}", Color.cyan);
            }
        }
        
        void SavePlayerExplorationData()
        {
            if (Database.DatabaseManager.Instance != null && playerController != null)
            {
                var explorationData = new PlayerExplorationData
                {
                    playerName = playerController.playerName,
                    discoveredPoints = discoveredPoints,
                    discoveredWaypoints = discoveredWaypoints,
                    zoneTimeSpent = zoneTimeSpent
                };
                
                Database.DatabaseManager.Instance.SavePlayerExploration(explorationData);
            }
        }
        
        // Public methods
        public List<WorldZone> GetDiscoveredZones()
        {
            return worldZones.FindAll(z => z.isDiscovered);
        }
        
        public List<Waypoint> GetDiscoveredWaypoints()
        {
            return discoveredWaypoints;
        }
        
        public WorldZone GetZoneById(int zoneId)
        {
            return worldZones.Find(z => z.zoneId == zoneId);
        }
        
        public float GetTimeSpentInZone(int zoneId)
        {
            return zoneTimeSpent.ContainsKey(zoneId) ? zoneTimeSpent[zoneId] : 0f;
        }
        
        void OnDestroy()
        {
            if (discoveryCoroutine != null)
            {
                StopCoroutine(discoveryCoroutine);
            }
            
            if (isLocalPlayer)
            {
                SavePlayerExplorationData();
            }
        }
    }
    
    [System.Serializable]
    public class PlayerExplorationData
    {
        public string playerName;
        public List<DiscoveryPoint> discoveredPoints;
        public List<Waypoint> discoveredWaypoints;
        public Dictionary<int, float> zoneTimeSpent;
    }
}