using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using System;
using System.Linq;

namespace MMORPG.Guilds
{
    [System.Serializable]
    public class Guild
    {
        public int guildId;
        public string guildName;
        public string guildTag; // 3-4 character tag
        public string description;
        public string motd; // Message of the day
        public DateTime creationDate;
        public int leaderId;
        public string leaderName;
        public List<GuildMember> members = new List<GuildMember>();
        public int maxMembers = 50;
        public GuildSettings settings = new GuildSettings();
        public GuildResources resources = new GuildResources();
        public List<GuildAlliance> alliances = new List<GuildAlliance>();
        public List<int> enemyGuilds = new List<int>();
        public GuildHall guildHall;
        public int level = 1;
        public int experience = 0;
        public int experienceToNextLevel = 1000;
        public Color guildColor = Color.white;
        public string guildBanner;
        
        public int MemberCount => members.Count;
        public bool IsFull => members.Count >= maxMembers;
        public GuildMember Leader => members.Find(m => m.playerId == leaderId);
    }
    
    [System.Serializable]
    public class GuildMember
    {
        public int playerId;
        public string playerName;
        public string characterClass;
        public int level;
        public GuildRank rank;
        public DateTime joinDate;
        public DateTime lastOnline;
        public int contributedGold;
        public int contributedExperience;
        public string note;
        public bool isOnline;
        public Vector3 lastPosition;
    }
    
    [System.Serializable]
    public class GuildSettings
    {
        public bool allowJoinRequests = true;
        public bool requireInviteToJoin = false;
        public int minimumLevelToJoin = 1;
        public bool allowMemberInvites = false;
        public bool publicGuildHall = false;
        public bool enableTaxes = false;
        public float taxRate = 0.05f; // 5% tax on earnings
        public List<string> bannedWords = new List<string>();
    }
    
    [System.Serializable]
    public class GuildResources
    {
        public int gold = 0;
        public int wood = 0;
        public int stone = 0;
        public int iron = 0;
        public int food = 0;
        public Dictionary<int, int> items = new Dictionary<int, int>();
        
        public void AddResource(ResourceType type, int amount)
        {
            switch (type)
            {
                case ResourceType.Gold: gold += amount; break;
                case ResourceType.Wood: wood += amount; break;
                case ResourceType.Stone: stone += amount; break;
                case ResourceType.Iron: iron += amount; break;
                case ResourceType.Food: food += amount; break;
            }
        }
        
        public bool HasResource(ResourceType type, int amount)
        {
            switch (type)
            {
                case ResourceType.Gold: return gold >= amount;
                case ResourceType.Wood: return wood >= amount;
                case ResourceType.Stone: return stone >= amount;
                case ResourceType.Iron: return iron >= amount;
                case ResourceType.Food: return food >= amount;
                default: return false;
            }
        }
        
        public void ConsumeResource(ResourceType type, int amount)
        {
            switch (type)
            {
                case ResourceType.Gold: gold = Mathf.Max(0, gold - amount); break;
                case ResourceType.Wood: wood = Mathf.Max(0, wood - amount); break;
                case ResourceType.Stone: stone = Mathf.Max(0, stone - amount); break;
                case ResourceType.Iron: iron = Mathf.Max(0, iron - amount); break;
                case ResourceType.Food: food = Mathf.Max(0, food - amount); break;
            }
        }
    }
    
    [System.Serializable]
    public class GuildAlliance
    {
        public int guildId;
        public string guildName;
        public DateTime allianceDate;
        public AllianceType allianceType;
    }
    
    [System.Serializable]
    public class GuildHall
    {
        public int hallId;
        public string hallName;
        public Vector3 position;
        public int level = 1;
        public List<GuildBuilding> buildings = new List<GuildBuilding>();
        public List<GuildUpgrade> upgrades = new List<GuildUpgrade>();
        public int maxBuildings = 10;
        public bool isPublic = false;
    }
    
    [System.Serializable]
    public class GuildBuilding
    {
        public int buildingId;
        public string buildingName;
        public BuildingType buildingType;
        public Vector3 position;
        public int level = 1;
        public DateTime constructionDate;
        public bool isActive = true;
        public Dictionary<ResourceType, int> maintenanceCost = new Dictionary<ResourceType, int>();
    }
    
    [System.Serializable]
    public class GuildUpgrade
    {
        public int upgradeId;
        public string upgradeName;
        public string description;
        public UpgradeType upgradeType;
        public int level = 1;
        public int maxLevel = 5;
        public Dictionary<ResourceType, int> upgradeCost = new Dictionary<ResourceType, int>();
        public bool isActive = true;
    }
    
    public enum GuildRank
    {
        Member = 0,
        Officer = 1,
        ViceLeader = 2,
        Leader = 3
    }
    
    public enum AllianceType
    {
        Trade,
        Military,
        NonAggression,
        Full
    }
    
    public enum ResourceType
    {
        Gold,
        Wood,
        Stone,
        Iron,
        Food
    }
    
    public enum BuildingType
    {
        Barracks,
        Treasury,
        Workshop,
        Garden,
        Library,
        Armory,
        Infirmary,
        Stable,
        Watchtower,
        Shrine
    }
    
    public enum UpgradeType
    {
        MemberCapacity,
        ResourceStorage,
        ExperienceBonus,
        CombatBonus,
        CraftingBonus,
        HealingRate,
        ManaRegeneration,
        TravelSpeed
    }
    
    public class GuildSystem : NetworkBehaviour
    {
        [Header("Guild Configuration")]
        public int maxGuilds = 100;
        public int guildCreationCost = 1000;
        public int guildCreationLevel = 10;
        public float guildTaxInterval = 3600f; // 1 hour
        
        [Header("Guild Events")]
        public static event Action<Guild> OnGuildCreated;
        public static event Action<Guild> OnGuildDisbanded;
        public static event Action<Guild, GuildMember> OnMemberJoined;
        public static event Action<Guild, GuildMember> OnMemberLeft;
        public static event Action<Guild, GuildMember, GuildRank> OnMemberPromoted;
        public static event Action<Guild, string> OnGuildMessage;
        public static event Action<Guild, Guild, AllianceType> OnAllianceFormed;
        public static event Action<Guild, Guild> OnWarDeclared;
        
        // Server-side guild data
        [SyncVar] public List<Guild> allGuilds = new List<Guild>();
        private Dictionary<int, Guild> guildCache = new Dictionary<int, Guild>();
        private Dictionary<int, int> playerGuildMap = new Dictionary<int, int>(); // playerId -> guildId
        
        // Player-specific data
        private Player.PlayerController playerController;
        private Guild currentGuild;
        private List<int> guildInvitations = new List<int>();
        
        void Start()
        {
            playerController = GetComponent<Player.PlayerController>();
            
            if (isServer)
            {
                LoadGuildData();
                StartCoroutine(GuildMaintenanceRoutine());
            }
            
            if (isLocalPlayer)
            {
                LoadPlayerGuildData();
            }
        }
        
        [Server]
        void LoadGuildData()
        {
            if (Database.DatabaseManager.Instance != null)
            {
                var guildData = Database.DatabaseManager.Instance.LoadAllGuilds();
                if (guildData != null)
                {
                    allGuilds = guildData.allGuilds ?? new List<Guild>();
                    
                    // Rebuild cache
                    guildCache.Clear();
                    playerGuildMap.Clear();
                    
                    foreach (var guild in allGuilds)
                    {
                        guildCache[guild.guildId] = guild;
                        foreach (var member in guild.members)
                        {
                            playerGuildMap[member.playerId] = guild.guildId;
                        }
                    }
                }
            }
        }
        
        void LoadPlayerGuildData()
        {
            if (playerController == null) return;
            
            // Find player's guild
            CmdGetPlayerGuild(playerController.playerId);
        }
        
        [Command]
        void CmdGetPlayerGuild(int playerId)
        {
            if (playerGuildMap.ContainsKey(playerId))
            {
                int guildId = playerGuildMap[playerId];
                if (guildCache.ContainsKey(guildId))
                {
                    Guild guild = guildCache[guildId];
                    RpcSetPlayerGuild(guild);
                }
            }
        }
        
        [ClientRpc]
        void RpcSetPlayerGuild(Guild guild)
        {
            if (isLocalPlayer)
            {
                currentGuild = guild;
                Debug.Log($"Player is member of guild: {guild.guildName}");
            }
        }
        
        [Command]
        public void CmdCreateGuild(string guildName, string guildTag, string description)
        {
            // Validation
            if (string.IsNullOrEmpty(guildName) || guildName.Length < 3 || guildName.Length > 20)
            {
                RpcShowError("Guild name must be 3-20 characters long");
                return;
            }
            
            if (string.IsNullOrEmpty(guildTag) || guildTag.Length < 2 || guildTag.Length > 4)
            {
                RpcShowError("Guild tag must be 2-4 characters long");
                return;
            }
            
            // Check if player already in guild
            if (playerGuildMap.ContainsKey(playerController.playerId))
            {
                RpcShowError("You are already in a guild");
                return;
            }
            
            // Check level requirement
            if (playerController.stats.level < guildCreationLevel)
            {
                RpcShowError($"You need to be level {guildCreationLevel} to create a guild");
                return;
            }
            
            // Check if name/tag already exists
            if (allGuilds.Any(g => g.guildName.Equals(guildName, StringComparison.OrdinalIgnoreCase)))
            {
                RpcShowError("Guild name already exists");
                return;
            }
            
            if (allGuilds.Any(g => g.guildTag.Equals(guildTag, StringComparison.OrdinalIgnoreCase)))
            {
                RpcShowError("Guild tag already exists");
                return;
            }
            
            // Check gold (would need currency system)
            // if (playerGold < guildCreationCost) return;
            
            // Create guild
            Guild newGuild = new Guild
            {
                guildId = GetNextGuildId(),
                guildName = guildName,
                guildTag = guildTag.ToUpper(),
                description = description,
                creationDate = DateTime.Now,
                leaderId = playerController.playerId,
                leaderName = playerController.playerName
            };
            
            // Add creator as leader
            GuildMember leader = new GuildMember
            {
                playerId = playerController.playerId,
                playerName = playerController.playerName,
                characterClass = playerController.characterData.characterClass,
                level = playerController.stats.level,
                rank = GuildRank.Leader,
                joinDate = DateTime.Now,
                lastOnline = DateTime.Now,
                isOnline = true
            };
            
            newGuild.members.Add(leader);
            
            // Add to collections
            allGuilds.Add(newGuild);
            guildCache[newGuild.guildId] = newGuild;
            playerGuildMap[playerController.playerId] = newGuild.guildId;
            
            // Save to database
            SaveGuildData();
            
            // Notify clients
            OnGuildCreated?.Invoke(newGuild);
            RpcOnGuildCreated(newGuild);
            RpcSetPlayerGuild(newGuild);
            
            Debug.Log($"Guild '{guildName}' created by {playerController.playerName}");
        }
        
        int GetNextGuildId()
        {
            return allGuilds.Count > 0 ? allGuilds.Max(g => g.guildId) + 1 : 1;
        }
        
        [Command]
        public void CmdInviteToGuild(string playerName)
        {
            if (currentGuild == null)
            {
                RpcShowError("You are not in a guild");
                return;
            }
            
            GuildMember inviter = currentGuild.members.Find(m => m.playerId == playerController.playerId);
            if (inviter == null || (inviter.rank < GuildRank.Officer && !currentGuild.settings.allowMemberInvites))
            {
                RpcShowError("You don't have permission to invite members");
                return;
            }
            
            if (currentGuild.IsFull)
            {
                RpcShowError("Guild is full");
                return;
            }
            
            // Find target player
            var targetPlayer = FindPlayerByName(playerName);
            if (targetPlayer == null)
            {
                RpcShowError("Player not found");
                return;
            }
            
            if (playerGuildMap.ContainsKey(targetPlayer.playerId))
            {
                RpcShowError("Player is already in a guild");
                return;
            }
            
            // Send invitation
            RpcReceiveGuildInvitation(targetPlayer.netIdentity, currentGuild.guildId, currentGuild.guildName, playerController.playerName);
            RpcShowMessage($"Invitation sent to {playerName}");
            
            Debug.Log($"{playerController.playerName} invited {playerName} to guild {currentGuild.guildName}");
        }
        
        Player.PlayerController FindPlayerByName(string playerName)
        {
            // This would need to be implemented to find online players
            // For now, return null as placeholder
            return null;
        }
        
        [ClientRpc]
        void RpcReceiveGuildInvitation(NetworkIdentity targetPlayer, int guildId, string guildName, string inviterName)
        {
            if (targetPlayer.isLocalPlayer)
            {
                guildInvitations.Add(guildId);
                UI.UIManager.Instance?.ShowMessage($"Guild invitation from {guildName} (invited by {inviterName})", Color.cyan);
                // Show invitation UI
            }
        }
        
        [Command]
        public void CmdRespondToGuildInvitation(int guildId, bool accept)
        {
            if (!guildInvitations.Contains(guildId))
            {
                RpcShowError("Invalid invitation");
                return;
            }
            
            guildInvitations.Remove(guildId);
            
            if (!accept)
            {
                RpcShowMessage("Guild invitation declined");
                return;
            }
            
            // Accept invitation
            if (playerGuildMap.ContainsKey(playerController.playerId))
            {
                RpcShowError("You are already in a guild");
                return;
            }
            
            if (!guildCache.ContainsKey(guildId))
            {
                RpcShowError("Guild no longer exists");
                return;
            }
            
            Guild guild = guildCache[guildId];
            if (guild.IsFull)
            {
                RpcShowError("Guild is now full");
                return;
            }
            
            // Add player to guild
            GuildMember newMember = new GuildMember
            {
                playerId = playerController.playerId,
                playerName = playerController.playerName,
                characterClass = playerController.characterData.characterClass,
                level = playerController.stats.level,
                rank = GuildRank.Member,
                joinDate = DateTime.Now,
                lastOnline = DateTime.Now,
                isOnline = true
            };
            
            guild.members.Add(newMember);
            playerGuildMap[playerController.playerId] = guildId;
            
            // Save to database
            SaveGuildData();
            
            // Notify all guild members
            OnMemberJoined?.Invoke(guild, newMember);
            RpcOnMemberJoined(guildId, newMember);
            RpcSetPlayerGuild(guild);
            
            Debug.Log($"{playerController.playerName} joined guild {guild.guildName}");
        }
        
        [Command]
        public void CmdLeaveGuild()
        {
            if (currentGuild == null)
            {
                RpcShowError("You are not in a guild");
                return;
            }
            
            GuildMember member = currentGuild.members.Find(m => m.playerId == playerController.playerId);
            if (member == null) return;
            
            // Check if leader
            if (member.rank == GuildRank.Leader)
            {
                if (currentGuild.members.Count > 1)
                {
                    RpcShowError("You must transfer leadership or disband the guild first");
                    return;
                }
                else
                {
                    // Disband guild if leader leaves and no other members
                    CmdDisbandGuild();
                    return;
                }
            }
            
            // Remove member
            currentGuild.members.Remove(member);
            playerGuildMap.Remove(playerController.playerId);
            
            // Save to database
            SaveGuildData();
            
            // Notify
            OnMemberLeft?.Invoke(currentGuild, member);
            RpcOnMemberLeft(currentGuild.guildId, member.playerId);
            
            currentGuild = null;
            RpcSetPlayerGuild(null);
            
            Debug.Log($"{playerController.playerName} left guild");
        }
        
        [Command]
        public void CmdDisbandGuild()
        {
            if (currentGuild == null)
            {
                RpcShowError("You are not in a guild");
                return;
            }
            
            GuildMember member = currentGuild.members.Find(m => m.playerId == playerController.playerId);
            if (member == null || member.rank != GuildRank.Leader)
            {
                RpcShowError("Only the guild leader can disband the guild");
                return;
            }
            
            // Remove all members from guild map
            foreach (var guildMember in currentGuild.members)
            {
                playerGuildMap.Remove(guildMember.playerId);
            }
            
            // Remove guild
            allGuilds.Remove(currentGuild);
            guildCache.Remove(currentGuild.guildId);
            
            // Save to database
            SaveGuildData();
            
            // Notify
            OnGuildDisbanded?.Invoke(currentGuild);
            RpcOnGuildDisbanded(currentGuild.guildId, currentGuild.guildName);
            
            Debug.Log($"Guild {currentGuild.guildName} disbanded by {playerController.playerName}");
            
            currentGuild = null;
            RpcSetPlayerGuild(null);
        }
        
        [Command]
        public void CmdPromoteMember(int targetPlayerId, GuildRank newRank)
        {
            if (currentGuild == null) return;
            
            GuildMember promoter = currentGuild.members.Find(m => m.playerId == playerController.playerId);
            GuildMember target = currentGuild.members.Find(m => m.playerId == targetPlayerId);
            
            if (promoter == null || target == null) return;
            
            // Check permissions
            if (promoter.rank <= newRank || promoter.rank < GuildRank.ViceLeader)
            {
                RpcShowError("Insufficient permissions");
                return;
            }
            
            GuildRank oldRank = target.rank;
            target.rank = newRank;
            
            // Save to database
            SaveGuildData();
            
            // Notify
            OnMemberPromoted?.Invoke(currentGuild, target, newRank);
            RpcOnMemberPromoted(currentGuild.guildId, targetPlayerId, oldRank, newRank);
            
            Debug.Log($"{target.playerName} promoted from {oldRank} to {newRank} by {promoter.playerName}");
        }
        
        [Command]
        public void CmdSendGuildMessage(string message)
        {
            if (currentGuild == null || string.IsNullOrEmpty(message)) return;
            
            GuildMember sender = currentGuild.members.Find(m => m.playerId == playerController.playerId);
            if (sender == null) return;
            
            string fullMessage = $"[Guild] {sender.playerName}: {message}";
            
            // Broadcast to all guild members
            OnGuildMessage?.Invoke(currentGuild, fullMessage);
            RpcGuildMessage(currentGuild.guildId, fullMessage);
            
            Debug.Log($"Guild message: {fullMessage}");
        }
        
        [Command]
        public void CmdContributeResources(ResourceType resourceType, int amount)
        {
            if (currentGuild == null || amount <= 0) return;
            
            GuildMember member = currentGuild.members.Find(m => m.playerId == playerController.playerId);
            if (member == null) return;
            
            // Check if player has resources (would need inventory system)
            // For now, just add to guild resources
            
            currentGuild.resources.AddResource(resourceType, amount);
            
            if (resourceType == ResourceType.Gold)
            {
                member.contributedGold += amount;
            }
            
            // Save to database
            SaveGuildData();
            
            RpcOnResourceContributed(currentGuild.guildId, member.playerName, resourceType, amount);
            
            Debug.Log($"{member.playerName} contributed {amount} {resourceType} to guild");
        }
        
        IEnumerator GuildMaintenanceRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(guildTaxInterval);
                
                foreach (var guild in allGuilds)
                {
                    ProcessGuildMaintenance(guild);
                }
                
                SaveGuildData();
            }
        }
        
        void ProcessGuildMaintenance(Guild guild)
        {
            // Update member online status
            foreach (var member in guild.members)
            {
                // This would need to check if player is actually online
                // For now, just update last online time for offline players
                if (!member.isOnline)
                {
                    member.lastOnline = DateTime.Now.AddHours(-UnityEngine.Random.Range(1, 24));
                }
            }
            
            // Process guild hall maintenance costs
            if (guild.guildHall != null)
            {
                foreach (var building in guild.guildHall.buildings)
                {
                    if (building.isActive)
                    {
                        foreach (var cost in building.maintenanceCost)
                        {
                            if (guild.resources.HasResource(cost.Key, cost.Value))
                            {
                                guild.resources.ConsumeResource(cost.Key, cost.Value);
                            }
                            else
                            {
                                building.isActive = false;
                                Debug.Log($"Building {building.buildingName} deactivated due to lack of resources");
                            }
                        }
                    }
                }
            }
            
            // Process taxes if enabled
            if (guild.settings.enableTaxes && guild.settings.taxRate > 0)
            {
                int totalTax = 0;
                foreach (var member in guild.members)
                {
                    if (member.isOnline)
                    {
                        // Calculate tax based on player's earnings (would need economic system)
                        int memberTax = Mathf.RoundToInt(100 * guild.settings.taxRate); // Placeholder
                        totalTax += memberTax;
                    }
                }
                
                guild.resources.AddResource(ResourceType.Gold, totalTax);
            }
        }
        
        void SaveGuildData()
        {
            if (Database.DatabaseManager.Instance != null)
            {
                var guildData = new GuildDatabase
                {
                    allGuilds = allGuilds
                };
                Database.DatabaseManager.Instance.SaveAllGuilds(guildData);
            }
        }
        
        // Client RPCs
        [ClientRpc]
        void RpcOnGuildCreated(Guild guild)
        {
            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowMessage($"Guild '{guild.guildName}' created!", Color.gold);
            }
        }
        
        [ClientRpc]
        void RpcOnGuildDisbanded(int guildId, string guildName)
        {
            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowMessage($"Guild '{guildName}' has been disbanded", Color.red);
            }
        }
        
        [ClientRpc]
        void RpcOnMemberJoined(int guildId, GuildMember member)
        {
            if (currentGuild != null && currentGuild.guildId == guildId)
            {
                if (UI.UIManager.Instance != null)
                {
                    UI.UIManager.Instance.ShowMessage($"{member.playerName} joined the guild", Color.green);
                }
            }
        }
        
        [ClientRpc]
        void RpcOnMemberLeft(int guildId, int playerId)
        {
            if (currentGuild != null && currentGuild.guildId == guildId)
            {
                var member = currentGuild.members.Find(m => m.playerId == playerId);
                if (member != null && UI.UIManager.Instance != null)
                {
                    UI.UIManager.Instance.ShowMessage($"{member.playerName} left the guild", Color.yellow);
                }
            }
        }
        
        [ClientRpc]
        void RpcOnMemberPromoted(int guildId, int playerId, GuildRank oldRank, GuildRank newRank)
        {
            if (currentGuild != null && currentGuild.guildId == guildId)
            {
                var member = currentGuild.members.Find(m => m.playerId == playerId);
                if (member != null && UI.UIManager.Instance != null)
                {
                    UI.UIManager.Instance.ShowMessage($"{member.playerName} promoted from {oldRank} to {newRank}", Color.cyan);
                }
            }
        }
        
        [ClientRpc]
        void RpcGuildMessage(int guildId, string message)
        {
            if (currentGuild != null && currentGuild.guildId == guildId && isLocalPlayer)
            {
                if (UI.UIManager.Instance != null)
                {
                    UI.UIManager.Instance.ShowMessage(message, Color.green);
                }
            }
        }
        
        [ClientRpc]
        void RpcOnResourceContributed(int guildId, string playerName, ResourceType resourceType, int amount)
        {
            if (currentGuild != null && currentGuild.guildId == guildId)
            {
                if (UI.UIManager.Instance != null)
                {
                    UI.UIManager.Instance.ShowMessage($"{playerName} contributed {amount} {resourceType}", Color.blue);
                }
            }
        }
        
        [ClientRpc]
        void RpcShowError(string error)
        {
            if (isLocalPlayer && UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowMessage(error, Color.red);
            }
        }
        
        [ClientRpc]
        void RpcShowMessage(string message)
        {
            if (isLocalPlayer && UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowMessage(message, Color.white);
            }
        }
        
        // Public methods
        public Guild GetCurrentGuild() => currentGuild;
        public bool IsInGuild() => currentGuild != null;
        public bool IsGuildLeader() => currentGuild != null && currentGuild.leaderId == playerController.playerId;
        public bool IsGuildOfficer() => currentGuild != null && GetPlayerRank() >= GuildRank.Officer;
        
        public GuildRank GetPlayerRank()
        {
            if (currentGuild == null) return GuildRank.Member;
            var member = currentGuild.members.Find(m => m.playerId == playerController.playerId);
            return member?.rank ?? GuildRank.Member;
        }
        
        public List<Guild> GetAllGuilds() => allGuilds;
        
        public Guild GetGuildById(int guildId)
        {
            return guildCache.ContainsKey(guildId) ? guildCache[guildId] : null;
        }
    }
    
    [System.Serializable]
    public class GuildDatabase
    {
        public List<Guild> allGuilds;
    }
}