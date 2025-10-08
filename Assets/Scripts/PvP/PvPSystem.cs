using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using System;
using System.Linq;

namespace MMORPG.PvP
{
    [System.Serializable]
    public class PvPPlayer
    {
        public int playerId;
        public string playerName;
        public string guildName;
        public int level;
        public int pvpRank;
        public int pvpPoints;
        public int kills;
        public int deaths;
        public int assists;
        public DateTime lastPvPActivity;
        public PvPStatus status;
        public Vector3 lastDeathPosition;
        public List<int> recentKills = new List<int>(); // Recent victim IDs for anti-farming
        public float karmaPoints = 0f; // Negative for killing innocents
        
        public float KDRatio => deaths > 0 ? (float)kills / deaths : kills;
        public bool IsRookie => pvpRank == 0;
        public bool IsCriminal => karmaPoints < -100f;
    }
    
    [System.Serializable]
    public class PvPZone
    {
        public int zoneId;
        public string zoneName;
        public Bounds zoneBounds;
        public PvPZoneType zoneType;
        public int minLevel;
        public int maxLevel;
        public bool allowGuildWars = true;
        public bool allowLooting = true;
        public float experiencePenalty = 0.1f; // 10% XP loss on death
        public List<PvPRule> specialRules = new List<PvPRule>();
        public Color zoneColor = Color.red;
        
        public bool IsPlayerEligible(Player.PlayerController player)
        {
            int level = player.stats.level;
            return level >= minLevel && (maxLevel == 0 || level <= maxLevel);
        }
    }
    
    [System.Serializable]
    public class PvPRule
    {
        public string ruleName;
        public string description;
        public PvPRuleType ruleType;
        public bool isActive = true;
        public Dictionary<string, object> parameters = new Dictionary<string, object>();
    }
    
    [System.Serializable]
    public class PvPMatch
    {
        public int matchId;
        public string matchName;
        public PvPMatchType matchType;
        public List<PvPTeam> teams = new List<PvPTeam>();
        public DateTime startTime;
        public DateTime endTime;
        public int maxDuration = 600; // 10 minutes
        public PvPMatchStatus status;
        public Vector3 arenaCenter;
        public float arenaRadius = 50f;
        public PvPWinCondition winCondition;
        public int targetScore = 10; // For kill-based matches
        public PvPTeam winningTeam;
        
        public bool IsActive => status == PvPMatchStatus.InProgress;
        public int TotalPlayers => teams.Sum(t => t.members.Count);
    }
    
    [System.Serializable]
    public class PvPTeam
    {
        public int teamId;
        public string teamName;
        public Color teamColor;
        public List<int> members = new List<int>();
        public int score = 0;
        public Vector3 spawnPoint;
        public int maxMembers = 5;
        
        public bool IsFull => members.Count >= maxMembers;
    }
    
    [System.Serializable]
    public class PvPKill
    {
        public int killId;
        public int killerId;
        public string killerName;
        public int victimId;
        public string victimName;
        public Vector3 killPosition;
        public DateTime killTime;
        public string killMethod; // Ability or weapon used
        public int experienceGained;
        public int pvpPointsGained;
        public bool wasHonorable; // Fair fight vs ganking
        public List<int> assistPlayerIds = new List<int>();
    }
    
    public enum PvPStatus
    {
        Peaceful,
        Flagged,
        Criminal,
        InCombat,
        Dead
    }
    
    public enum PvPZoneType
    {
        OpenPvP,        // Always PvP enabled
        Battleground,   // Structured PvP matches
        Arena,          // Small-scale duels
        GuildWar,       // Guild vs Guild zones
        FreeForAll,     // Every player for themselves
        TeamBased,      // Team vs Team
        SafeZone        // No PvP allowed
    }
    
    public enum PvPRuleType
    {
        LevelRestriction,
        NoHealing,
        NoMounting,
        NoSummons, 
        TimeLimited,
        KillLimit,
        GuildOnly,
        CustomRule
    }
    
    public enum PvPMatchType
    {
        Duel,           // 1v1
        SmallGroup,     // 2v2, 3v3
        Battleground,   // 5v5, 10v10
        GuildWar,       // Guild vs Guild
        FreeForAll,     // Everyone vs Everyone
        CapturePoint,   // Control objectives
        TeamDeathmatch, // Kill-based team combat
        LastManStanding // Survival mode
    }
    
    public enum PvPMatchStatus
    {
        Waiting,
        Starting,
        InProgress,
        Ending,
        Completed,
        Cancelled
    }
    
    public enum PvPWinCondition
    {
        Kills,
        Time,
        Objectives,
        LastAlive,
        Points
    }
    
    public class PvPSystem : NetworkBehaviour
    {
        [Header("PvP Configuration")]
        public List<PvPZone> pvpZones = new List<PvPZone>();
        public List<PvPMatch> activeMatches = new List<PvPMatch>();
        public float pvpFlagDuration = 300f; // 5 minutes
        public float criminalFlagDuration = 1800f; // 30 minutes
        public int maxRecentKills = 5; // Anti-farming protection
        public float antiGankingTime = 60f; // Time window for ganking detection
        
        [Header("Ranking System")]
        public int baseRankPoints = 1000;
        public int maxRankPoints = 3000;
        public int[] rankThresholds = { 1000, 1200, 1400, 1600, 1800, 2000, 2200, 2400, 2600, 2800 };
        public string[] rankNames = { "Rookie", "Fighter", "Warrior", "Veteran", "Expert", "Master", "Grandmaster", "Legend", "Champion", "Overlord" };
        
        [Header("Rewards")]
        public int baseKillReward = 10;
        public int baseAssistReward = 5;
        public float levelDifferenceMultiplier = 0.1f;
        public int criminalKillBonus = 5;
        
        // Events
        public static event Action<PvPPlayer, PvPPlayer, PvPKill> OnPlayerKilled;
        public static event Action<PvPPlayer, PvPZone> OnEnteredPvPZone;
        public static event Action<PvPPlayer, PvPZone> OnExitedPvPZone;
        public static event Action<PvPMatch> OnMatchStarted;
        public static event Action<PvPMatch, PvPTeam> OnMatchEnded;
        public static event Action<PvPPlayer, int, int> OnRankChanged; // Player, old rank, new rank
        
        // Player data
        private Player.PlayerController playerController;
        private Combat.CombatSystem combatSystem;
        private PvPPlayer pvpData;
        private PvPZone currentPvPZone;
        private PvPMatch currentMatch;
        private List<int> recentAttackers = new List<int>();
        private float lastPvPAction;
        private bool isPvPFlagged;
        private Coroutine pvpFlagCoroutine;
        
        // Server data
        [SyncVar] public Dictionary<int, PvPPlayer> allPvPPlayers = new Dictionary<int, PvPPlayer>();
        private Dictionary<int, PvPKill> recentKills = new Dictionary<int, PvPKill>();
        private int nextKillId = 1;
        private int nextMatchId = 1;
        
        void Start()
        {
            playerController = GetComponent<Player.PlayerController>();
            combatSystem = GetComponent<Combat.CombatSystem>();
            
            if (isServer)
            {
                LoadPvPData();
                InitializePvPZones();
                StartCoroutine(PvPUpdateRoutine());
            }
            
            if (isLocalPlayer)
            {
                LoadPlayerPvPData();
                StartCoroutine(PvPZoneCheckRoutine());
            }
            
            // Subscribe to combat events
            Combat.CombatSystem.OnPlayerDeath += OnPlayerDeath;
            Combat.CombatSystem.OnDamageDealt += OnDamageDealt;
        }
        
        [Server]
        void LoadPvPData()
        {
            if (Database.DatabaseManager.Instance != null)
            {
                var pvpDatabase = Database.DatabaseManager.Instance.LoadPvPData();
                if (pvpDatabase != null)
                {
                    allPvPPlayers = pvpDatabase.allPvPPlayers ?? new Dictionary<int, PvPPlayer>();
                }
            }
        }
        
        void LoadPlayerPvPData()
        {
            if (playerController == null) return;
            
            CmdGetPlayerPvPData(playerController.playerId);
        }
        
        [Command]
        void CmdGetPlayerPvPData(int playerId)
        {
            if (allPvPPlayers.ContainsKey(playerId))
            {
                RpcSetPlayerPvPData(allPvPPlayers[playerId]);
            }
            else
            {
                // Create new PvP data
                PvPPlayer newPvPData = new PvPPlayer
                {
                    playerId = playerId,
                    playerName = playerController.playerName,
                    level = playerController.stats.level,
                    pvpRank = 0,
                    pvpPoints = baseRankPoints,
                    status = PvPStatus.Peaceful,
                    lastPvPActivity = DateTime.Now
                };
                
                allPvPPlayers[playerId] = newPvPData;
                RpcSetPlayerPvPData(newPvPData);
                SavePvPData();
            }
        }
        
        [ClientRpc]
        void RpcSetPlayerPvPData(PvPPlayer pvpPlayerData)
        {
            if (isLocalPlayer)
            {
                pvpData = pvpPlayerData;
                Debug.Log($"Loaded PvP data: Rank {pvpData.pvpRank}, Points {pvpData.pvpPoints}, K/D {pvpData.kills}/{pvpData.deaths}");
            }
        }
        
        void InitializePvPZones()
        {
            if (pvpZones.Count == 0)
            {
                CreateDefaultPvPZones();
            }
        }
        
        void CreateDefaultPvPZones()
        {
            // Battlegrounds Arena
            PvPZone battlegrounds = new PvPZone
            {
                zoneId = 1,
                zoneName = "Battlegrounds Arena",
                zoneBounds = new Bounds(new Vector3(-100, 0, 0), new Vector3(60, 20, 60)),
                zoneType = PvPZoneType.Battleground,
                minLevel = 15,
                maxLevel = 0,
                allowGuildWars = true,
                allowLooting = false,
                experiencePenalty = 0.05f,
                zoneColor = Color.red
            };
            
            battlegrounds.specialRules.Add(new PvPRule
            {
                ruleName = "Balanced Stats",
                description = "All players have normalized stats",
                ruleType = PvPRuleType.CustomRule,
                isActive = true
            });
            
            pvpZones.Add(battlegrounds);
            
            // Free PvP Zone
            PvPZone openPvP = new PvPZone
            {
                zoneId = 2,
                zoneName = "Lawless Wasteland",
                zoneBounds = new Bounds(new Vector3(200, 0, 200), new Vector3(100, 30, 100)),
                zoneType = PvPZoneType.OpenPvP,
                minLevel = 10,
                maxLevel = 0,
                allowGuildWars = true,
                allowLooting = true,
                experiencePenalty = 0.15f,
                zoneColor = Color.red
            };
            
            pvpZones.Add(openPvP);
            
            // Duel Arena
            PvPZone duelArena = new PvPZone
            {
                zoneId = 3,
                zoneName = "Honor Dueling Grounds",
                zoneBounds = new Bounds(new Vector3(0, 0, -200), new Vector3(40, 20, 40)),
                zoneType = PvPZoneType.Arena,
                minLevel = 5,
                maxLevel = 0,
                allowGuildWars = false,
                allowLooting = false,
                experiencePenalty = 0f,
                zoneColor = Color.yellow
            };
            
            duelArena.specialRules.Add(new PvPRule
            {
                ruleName = "Honor Duels Only",
                description = "Only consensual 1v1 duels allowed",
                ruleType = PvPRuleType.CustomRule,
                isActive = true
            });
            
            pvpZones.Add(duelArena);
        }
        
        IEnumerator PvPUpdateRoutine()
        {
            while (true)
            {
                UpdateActiveMatches();
                UpdatePlayerStatuses();
                yield return new WaitForSeconds(1f);
            }
        }
        
        IEnumerator PvPZoneCheckRoutine()
        {
            while (true)
            {
                CheckPvPZoneTransitions();
                yield return new WaitForSeconds(0.5f);
            }
        }
        
        void CheckPvPZoneTransitions()
        {
            Vector3 playerPos = transform.position;
            PvPZone newZone = GetCurrentPvPZone(playerPos);
            
            if (newZone != currentPvPZone)
            {
                if (currentPvPZone != null)
                {
                    OnExitPvPZone(currentPvPZone);
                }
                
                if (newZone != null)
                {
                    OnEnterPvPZone(newZone);
                }
                
                currentPvPZone = newZone;
            }
        }
        
        PvPZone GetCurrentPvPZone(Vector3 position)
        {
            foreach (var zone in pvpZones)
            {
                if (zone.zoneBounds.Contains(position))
                {
                    return zone;
                }
            }
            return null;
        }
        
        void OnEnterPvPZone(PvPZone zone)
        {
            if (!zone.IsPlayerEligible(playerController))
            {
                UI.UIManager.Instance?.ShowMessage($"You don't meet the level requirements for {zone.zoneName}", Color.red);
                return;
            }
            
            // Warn player about PvP zone
            string warningText = zone.zoneType switch
            {
                PvPZoneType.OpenPvP => "Warning: You have entered a PvP zone! Players can attack you here.",
                PvPZoneType.Battleground => "Welcome to the Battlegrounds! Prepare for structured PvP combat.",
                PvPZoneType.Arena => "You have entered the dueling arena. Challenge other players to honorable duels.",
                PvPZoneType.GuildWar => "Guild war zone entered. Enemy guild members can attack you!",
                _ => "PvP zone entered."
            };
            
            UI.UIManager.Instance?.ShowMessage(warningText, zone.zoneColor);
            
            // Apply zone-specific effects
            ApplyZoneEffects(zone, true);
            
            OnEnteredPvPZone?.Invoke(pvpData, zone);
            CmdReportZoneEntry(zone.zoneId);
            
            Debug.Log($"Player entered PvP zone: {zone.zoneName}");
        }
        
        void OnExitPvPZone(PvPZone zone)
        {
            UI.UIManager.Instance?.ShowMessage($"You have left {zone.zoneName}", Color.green);
            
            // Remove zone-specific effects
            ApplyZoneEffects(zone, false);
            
            OnExitedPvPZone?.Invoke(pvpData, zone);
            CmdReportZoneExit(zone.zoneId);
            
            Debug.Log($"Player exited PvP zone: {zone.zoneName}");
        }
        
        void ApplyZoneEffects(PvPZone zone, bool entering)
        {
            foreach (var rule in zone.specialRules)
            {
                if (!rule.isActive) continue;
                
                switch (rule.ruleType)
                {
                    case PvPRuleType.NoHealing:
                        // Disable healing abilities
                        break;
                    case PvPRuleType.LevelRestriction:
                        // Apply level-based restrictions
                        break;
                    case PvPRuleType.TimeLimited:
                        // Start zone timer
                        break;
                }
            }
        }
        
        [Command]
        void CmdReportZoneEntry(int zoneId)
        {
            PvPZone zone = pvpZones.Find(z => z.zoneId == zoneId);
            if (zone != null && allPvPPlayers.ContainsKey(playerController.playerId))
            {
                allPvPPlayers[playerController.playerId].lastPvPActivity = DateTime.Now;
            }
        }
        
        [Command]
        void CmdReportZoneExit(int zoneId)
        {
            // Handle any cleanup when leaving PvP zone
        }
        
        void OnPlayerDeath(NetworkIdentity deadPlayer)
        {
            if (!isServer) return;
            
            Player.PlayerController deadPlayerController = deadPlayer.GetComponent<Player.PlayerController>();
            if (deadPlayerController == null) return;
            
            // Check if this was a PvP kill
            Combat.CombatSystem deadCombat = deadPlayer.GetComponent<Combat.CombatSystem>();
            if (deadCombat?.currentTarget != null)
            {
                NetworkIdentity killer = deadCombat.currentTarget;
                Player.PlayerController killerController = killer.GetComponent<Player.PlayerController>();
                
                if (killerController != null && IsValidPvPKill(killerController, deadPlayerController))
                {
                    ProcessPvPKill(killerController, deadPlayerController);
                }
            }
        }
        
        void OnDamageDealt(Combat.DamageInfo damageInfo)
        {
            if (!isServer || damageInfo.attacker == null || damageInfo.target == null) return;
            
            Player.PlayerController attacker = damageInfo.attacker.GetComponent<Player.PlayerController>();
            Player.PlayerController target = damageInfo.target.GetComponent<Player.PlayerController>();
            
            if (attacker != null && target != null && attacker != target)
            {
                HandlePvPDamage(attacker, target, damageInfo);
            }
        }
        
        void HandlePvPDamage(Player.PlayerController attacker, Player.PlayerController target, Combat.DamageInfo damageInfo)
        {
            // Check if this is in a PvP zone
            PvPZone attackerZone = GetCurrentPvPZone(attacker.transform.position);
            PvPZone targetZone = GetCurrentPvPZone(target.transform.position);
            
            if (attackerZone == null || targetZone == null || attackerZone.zoneType == PvPZoneType.SafeZone)
                return;
            
            // Flag players for PvP
            FlagPlayerForPvP(attacker.playerId);
            FlagPlayerForPvP(target.playerId);
            
            // Track recent attackers for assist calculation
            PvPSystem targetPvP = target.GetComponent<PvPSystem>();
            if (targetPvP != null && !targetPvP.recentAttackers.Contains(attacker.playerId))
            {
                targetPvP.recentAttackers.Add(attacker.playerId);
                
                // Clean old attackers
                if (targetPvP.recentAttackers.Count > 5)
                {
                    targetPvP.recentAttackers.RemoveAt(0);
                }
            }
        }
        
        bool IsValidPvPKill(Player.PlayerController killer, Player.PlayerController victim)
        {
            // Check if both players are in PvP zones
            PvPZone killerZone = GetCurrentPvPZone(killer.transform.position);
            PvPZone victimZone = GetCurrentPvPZone(victim.transform.position);
            
            if (killerZone == null || victimZone == null) return false;
            if (killerZone.zoneType == PvPZoneType.SafeZone) return false;
            
            // Check level restrictions
            if (!killerZone.IsPlayerEligible(killer) || !victimZone.IsPlayerEligible(victim)) return false;
            
            // Anti-farming check
            PvPPlayer killerPvP = allPvPPlayers.ContainsKey(killer.playerId) ? allPvPPlayers[killer.playerId] : null;
            if (killerPvP != null && killerPvP.recentKills.Contains(victim.playerId))
            {
                var recentKill = recentKills.Values.FirstOrDefault(k => k.killerId == killer.playerId && k.victimId == victim.playerId);
                if (recentKill != null && (DateTime.Now - recentKill.killTime).TotalMinutes < 5)
                {
                    return false; // Anti-farming protection
                }
            }
            
            return true;
        }
        
        [Server]
        void ProcessPvPKill(Player.PlayerController killer, Player.PlayerController victim)
        {
            PvPPlayer killerPvP = allPvPPlayers.ContainsKey(killer.playerId) ? allPvPPlayers[killer.playerId] : CreatePvPPlayer(killer);
            PvPPlayer victimPvP = allPvPPlayers.ContainsKey(victim.playerId) ? allPvPPlayers[victim.playerId] : CreatePvPPlayer(victim);
            
            // Create kill record
            PvPKill kill = new PvPKill
            {
                killId = nextKillId++,
                killerId = killer.playerId,
                killerName = killer.playerName,
                victimId = victim.playerId,
                victimName = victim.playerName,
                killPosition = victim.transform.position,
                killTime = DateTime.Now,
                killMethod = "Combat", // Could be more specific
                wasHonorable = IsHonorableKill(killer, victim)
            };
            
            // Calculate rewards
            int baseReward = CalculateKillReward(killerPvP, victimPvP);
            kill.experienceGained = baseReward;
            kill.pvpPointsGained = CalculatePvPPoints(killerPvP, victimPvP);
            
            // Process assists
            PvPSystem victimPvPSystem = victim.GetComponent<PvPSystem>();
            if (victimPvPSystem != null)
            {
                foreach (int assistId in victimPvPSystem.recentAttackers)
                {
                    if (assistId != killer.playerId && assistId != victim.playerId)
                    {
                        kill.assistPlayerIds.Add(assistId);
                        ProcessPvPAssist(assistId, kill);
                    }
                }
                victimPvPSystem.recentAttackers.Clear();
            }
            
            // Update killer stats
            killerPvP.kills++;
            killerPvP.pvpPoints += kill.pvpPointsGained;
            killerPvP.lastPvPActivity = DateTime.Now;
            
            // Add to recent kills for anti-farming
            killerPvP.recentKills.Add(victim.playerId);
            if (killerPvP.recentKills.Count > maxRecentKills)
            {
                killerPvP.recentKills.RemoveAt(0);
            }
            
            // Update victim stats
            victimPvP.deaths++;
            victimPvP.lastDeathPosition = victim.transform.position;
            victimPvP.pvpPoints = Mathf.Max(baseRankPoints, victimPvP.pvpPoints - (kill.pvpPointsGained / 2));
            
            // Update karma for dishonorable kills
            if (!kill.wasHonorable)
            {
                killerPvP.karmaPoints -= 10f;
            }
            else
            {
                killerPvP.karmaPoints = Mathf.Min(0, killerPvP.karmaPoints + 1f);
            }
            
            // Check for rank changes
            CheckRankChanges(killerPvP);
            CheckRankChanges(victimPvP);
            
            // Store kill record
            recentKills[kill.killId] = kill;
            
            // Clean old kill records (keep last 100)
            if (recentKills.Count > 100)
            {
                var oldestKill = recentKills.Values.OrderBy(k => k.killTime).First();
                recentKills.Remove(oldestKill.killId);
            }
            
            // Save data
            SavePvPData();
            
            // Notify clients
            OnPlayerKilled?.Invoke(killerPvP, victimPvP, kill);
            RpcOnPvPKill(kill);
            
            Debug.Log($"PvP Kill: {kill.killerName} killed {kill.victimName} (+{kill.pvpPointsGained} points)");
        }
        
        PvPPlayer CreatePvPPlayer(Player.PlayerController player)
        {
            PvPPlayer newPvPData = new PvPPlayer
            {
                playerId = player.playerId,
                playerName = player.playerName,
                level = player.stats.level,
                pvpRank = 0,
                pvpPoints = baseRankPoints,
                status = PvPStatus.Peaceful,
                lastPvPActivity = DateTime.Now
            };
            
            allPvPPlayers[player.playerId] = newPvPData;
            return newPvPData;
        }
        
        bool IsHonorableKill(Player.PlayerController killer, Player.PlayerController victim)
        {
            // Check level difference (more than 10 levels is dishonorable)
            int levelDiff = Mathf.Abs(killer.stats.level - victim.stats.level);
            if (levelDiff > 10) return false;
            
            // Check if victim was recently killed by same player
            PvPPlayer killerPvP = allPvPPlayers[killer.playerId];
            if (killerPvP.recentKills.Contains(victim.playerId)) return false;
            
            // Check if victim had a chance to fight back (was not stunned/disabled)
            Combat.CombatSystem victimCombat = victim.GetComponent<Combat.CombatSystem>();
            if (victimCombat != null && victimCombat.currentState == Combat.CombatState.Stunned) return false;
            
            return true;
        }
        
        int CalculateKillReward(PvPPlayer killer, PvPPlayer victim)
        {
            int baseXP = baseKillReward;
            
            // Level difference modifier
            int levelDiff = victim.level - killer.level;
            float levelMultiplier = 1f + (levelDiff * levelDifferenceMultiplier);
            levelMultiplier = Mathf.Clamp(levelMultiplier, 0.1f, 2f);
            
            // Criminal bonus
            if (victim.IsCriminal)
            {
                baseXP += criminalKillBonus;
            }
            
            // Honor modifier
            if (killer.IsCriminal)
            {
                levelMultiplier *= 0.5f; // Criminals get less reward
            }
            
            return Mathf.RoundToInt(baseXP * levelMultiplier);
        }
        
        int CalculatePvPPoints(PvPPlayer killer, PvPPlayer victim)
        {
            int basePvPPoints = 25;
            
            // Rank difference modifier
            int rankDiff = victim.pvpRank - killer.pvpRank;
            float rankMultiplier = 1f + (rankDiff * 0.2f);
            rankMultiplier = Mathf.Clamp(rankMultiplier, 0.5f, 2f);
            
            // Point difference modifier
            int pointDiff = victim.pvpPoints - killer.pvpPoints;
            float pointMultiplier = 1f + (pointDiff * 0.0005f);
            pointMultiplier = Mathf.Clamp(pointMultiplier, 0.5f, 1.5f);
            
            return Mathf.RoundToInt(basePvPPoints * rankMultiplier * pointMultiplier);
        }
        
        void ProcessPvPAssist(int assistPlayerId, PvPKill kill)
        {
            if (allPvPPlayers.ContainsKey(assistPlayerId))
            {
                PvPPlayer assistPlayer = allPvPPlayers[assistPlayerId];
                assistPlayer.assists++;
                assistPlayer.pvpPoints += baseAssistReward;
                assistPlayer.lastPvPActivity = DateTime.Now;
                
                // Notify assist
                RpcOnPvPAssist(assistPlayerId, kill.victimName, baseAssistReward);
            }
        }
        
        void CheckRankChanges(PvPPlayer player)
        {
            int oldRank = player.pvpRank;
            int newRank = CalculateRank(player.pvpPoints);
            
            if (newRank != oldRank)
            {
                player.pvpRank = newRank;
                OnRankChanged?.Invoke(player, oldRank, newRank);
                RpcOnRankChanged(player.playerId, oldRank, newRank);
            }
        }
        
        int CalculateRank(int pvpPoints)
        {
            for (int i = rankThresholds.Length - 1; i >= 0; i--)
            {
                if (pvpPoints >= rankThresholds[i])
                {
                    return i + 1;
                }
            }
            return 0;
        }
        
        [Server]
        void FlagPlayerForPvP(int playerId)
        {
            if (allPvPPlayers.ContainsKey(playerId))
            {
                PvPPlayer player = allPvPPlayers[playerId];
                if (player.status == PvPStatus.Peaceful)
                {
                    player.status = PvPStatus.Flagged;
                    player.lastPvPActivity = DateTime.Now;
                    
                    // Start unflag timer
                    StartCoroutine(UnflagPlayerAfterDelay(playerId, pvpFlagDuration));
                }
            }
        }
        
        IEnumerator UnflagPlayerAfterDelay(int playerId, float delay)
        {
            yield return new WaitForSeconds(delay);
            
            if (allPvPPlayers.ContainsKey(playerId))
            {
                PvPPlayer player = allPvPPlayers[playerId];
                if (player.status == PvPStatus.Flagged && (DateTime.Now - player.lastPvPActivity).TotalSeconds > delay)
                {
                    player.status = PvPStatus.Peaceful;
                }
            }
        }
        
        void UpdateActiveMatches()
        {
            for (int i = activeMatches.Count - 1; i >= 0; i--)
            {
                PvPMatch match = activeMatches[i];
                
                if (match.status == PvPMatchStatus.InProgress)
                {
                    // Check win conditions
                    CheckMatchWinConditions(match);
                    
                    // Check time limit
                    if ((DateTime.Now - match.startTime).TotalSeconds > match.maxDuration)
                    {
                        EndMatch(match, null); // Timeout
                    }
                }
                else if (match.status == PvPMatchStatus.Completed)
                {
                    // Clean up completed matches after some time
                    activeMatches.RemoveAt(i);
                }
            }
        }
        
        void CheckMatchWinConditions(PvPMatch match)
        {
            switch (match.winCondition)
            {
                case PvPWinCondition.Kills:
                    foreach (var team in match.teams)
                    {
                        if (team.score >= match.targetScore)
                        {
                            EndMatch(match, team);
                            return;
                        }
                    }
                    break;
                    
                case PvPWinCondition.LastAlive:
                    var aliveTeams = match.teams.Where(t => t.members.Count > 0).ToList();
                    if (aliveTeams.Count == 1)
                    {
                        EndMatch(match, aliveTeams[0]);
                    }
                    break;
            }
        }
        
        void EndMatch(PvPMatch match, PvPTeam winningTeam)
        {
            match.status = PvPMatchStatus.Completed;
            match.endTime = DateTime.Now;
            match.winningTeam = winningTeam;
            
            // Distribute rewards
            DistributeMatchRewards(match);
            
            OnMatchEnded?.Invoke(match, winningTeam);
            RpcOnMatchEnded(match.matchId, winningTeam?.teamId ?? -1);
            
            Debug.Log($"PvP Match {match.matchName} ended. Winner: {winningTeam?.teamName ?? "Draw"}");
        }
        
        void DistributeMatchRewards(PvPMatch match)
        {
            foreach (var team in match.teams)
            {
                bool isWinningTeam = team == match.winningTeam;
                int rewardMultiplier = isWinningTeam ? 2 : 1;
                
                foreach (int playerId in team.members)
                {
                    if (allPvPPlayers.ContainsKey(playerId))
                    {
                        PvPPlayer player = allPvPPlayers[playerId];
                        int pointReward = 50 * rewardMultiplier;
                        player.pvpPoints += pointReward;
                        
                        CheckRankChanges(player);
                    }
                }
            }
        }
        
        void UpdatePlayerStatuses()
        {
            foreach (var kvp in allPvPPlayers)
            {
                PvPPlayer player = kvp.Value;
                
                // Update criminal status based on karma
                if (player.karmaPoints < -100f && player.status != PvPStatus.Criminal)
                {
                    player.status = PvPStatus.Criminal;
                }
                else if (player.karmaPoints >= -50f && player.status == PvPStatus.Criminal)
                {
                    player.status = PvPStatus.Peaceful;
                }
                
                // Gradually restore karma for peaceful players
                if (player.status == PvPStatus.Peaceful && player.karmaPoints < 0)
                {
                    player.karmaPoints = Mathf.Min(0, player.karmaPoints + 0.1f);
                }
            }
        }
        
        void SavePvPData()
        {
            if (Database.DatabaseManager.Instance != null)
            {
                var pvpDatabase = new PvPDatabase
                {
                    allPvPPlayers = allPvPPlayers
                };
                Database.DatabaseManager.Instance.SavePvPData(pvpDatabase);
            }
        }
        
        // Client RPCs
        [ClientRpc]
        void RpcOnPvPKill(PvPKill kill)
        {
            if (isLocalPlayer)
            {
                if (kill.killerId == playerController.playerId)
                {
                    UI.UIManager.Instance?.ShowMessage($"You killed {kill.victimName}! (+{kill.pvpPointsGained} PvP points)", Color.red);
                }
                else if (kill.victimId == playerController.playerId)
                {
                    UI.UIManager.Instance?.ShowMessage($"You were killed by {kill.killerName}", Color.red);
                }
            }
        }
        
        [ClientRpc]
        void RpcOnPvPAssist(int assistPlayerId, string victimName, int pointsGained)
        {
            if (isLocalPlayer && assistPlayerId == playerController.playerId)
            {
                UI.UIManager.Instance?.ShowMessage($"Assist kill on {victimName}! (+{pointsGained} points)", Color.orange);
            }
        }
        
        [ClientRpc]
        void RpcOnRankChanged(int playerId, int oldRank, int newRank)
        {
            if (isLocalPlayer && playerId == playerController.playerId)
            {
                string oldRankName = oldRank < rankNames.Length ? rankNames[oldRank] : "Unknown";
                string newRankName = newRank < rankNames.Length ? rankNames[newRank] : "Unknown";
                
                Color messageColor = newRank > oldRank ? Color.green : Color.red;
                string message = newRank > oldRank ? 
                    $"Promoted to {newRankName}!" : 
                    $"Demoted to {newRankName}";
                    
                UI.UIManager.Instance?.ShowMessage(message, messageColor);
            }
        }
        
        [ClientRpc]
        void RpcOnMatchEnded(int matchId, int winningTeamId)
        {
            // Handle match end on client side
        }
        
        // Public methods
        public PvPPlayer GetPlayerPvPData() => pvpData;
        public bool IsInPvPZone() => currentPvPZone != null;
        public bool IsPvPFlagged() => pvpData?.status == PvPStatus.Flagged;
        public bool IsCriminal() => pvpData?.status == PvPStatus.Criminal;
        public string GetRankName() => pvpData != null && pvpData.pvpRank < rankNames.Length ? rankNames[pvpData.pvpRank] : "Unranked";
        
        public List<PvPZone> GetPvPZones() => pvpZones;
        public PvPZone GetCurrentPvPZone() => currentPvPZone;
        public List<PvPMatch> GetActiveMatches() => activeMatches;
        
        void OnDestroy()
        {
            Combat.CombatSystem.OnPlayerDeath -= OnPlayerDeath;
            Combat.CombatSystem.OnDamageDealt -= OnDamageDealt;
            
            if (isServer)
            {
                SavePvPData();
            }
        }
    }
    
    [System.Serializable]
    public class PvPDatabase
    {
        public Dictionary<int, PvPPlayer> allPvPPlayers;
    }
}