using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using System;

namespace MMORPG.Quests
{
    [System.Serializable]
    public class Quest
    {
        public int questId;
        public string title;
        public string description;
        public QuestType questType;
        public int requiredLevel;
        public List<QuestObjective> objectives = new List<QuestObjective>();
        public List<QuestReward> rewards = new List<QuestReward>();
        public int experienceReward;
        public int goldReward;
        public bool isRepeatable;
        public float timeLimit; // 0 = no time limit
        public List<int> prerequisiteQuests = new List<int>();
        public QuestStatus status = QuestStatus.NotStarted;
        public DateTime acceptedTime;
        public DateTime completedTime;
        
        public bool IsComplete => objectives.TrueForAll(obj => obj.isCompleted);
        public bool IsExpired => timeLimit > 0 && (DateTime.Now - acceptedTime).TotalSeconds > timeLimit;
    }
    
    [System.Serializable]
    public class QuestObjective
    {
        public int objectiveId;
        public string description;
        public ObjectiveType type;
        public string targetName; // Monster name, item name, NPC name, etc.
        public int targetId;
        public int requiredAmount;
        public int currentAmount;
        public Vector3 targetLocation;
        public float locationRadius;
        public bool isCompleted => currentAmount >= requiredAmount;
    }
    
    [System.Serializable]
    public class QuestReward
    {
        public RewardType type;
        public int itemId;
        public int amount;
        public string itemName;
    }
    
    public enum QuestType
    {
        Main,           // Main story quests
        Side,           // Side quests
        Daily,          // Daily repeatable quests
        Weekly,         // Weekly repeatable quests
        Guild,          // Guild-specific quests
        PvP,            // PvP-related quests
        Dungeon,        // Dungeon/raid quests
        Exploration,    // World exploration quests
        Crafting,       // Crafting-related quests
        Social          // Social interaction quests
    }
    
    public enum QuestStatus
    {
        NotStarted,
        Available,
        Active,
        Completed,
        Failed,
        TurnedIn
    }
    
    public enum ObjectiveType
    {
        KillMonster,    // Kill X monsters
        CollectItem,    // Collect X items
        TalkToNPC,      // Talk to specific NPC
        ReachLocation,  // Reach specific location
        UseItem,        // Use specific item
        Craft,          // Craft X items
        Explore,        // Explore X areas
        Deliver,        // Deliver item to NPC
        Escort,         // Escort NPC to location
        Survive,        // Survive for X time
        GainLevel,      // Reach specific level
        CompleteQuest,  // Complete another quest
        PvPKill,        // Kill X players in PvP
        GuildAction     // Perform guild-related action
    }
    
    public enum RewardType
    {
        Item,
        Gold,
        Experience,
        Skill,
        Title,
        Achievement
    }
    
    public class QuestSystem : NetworkBehaviour
    {
        [Header("Quest Configuration")]
        public List<Quest> availableQuests = new List<Quest>();
        public List<Quest> activeQuests = new List<Quest>();
        public List<Quest> completedQuests = new List<Quest>();
        public int maxActiveQuests = 10;
        
        [Header("Quest Database")]
        public QuestDatabase questDatabase;
        
        [Header("Events")]
        public static event Action<Quest> OnQuestAccepted;
        public static event Action<Quest> OnQuestCompleted;
        public static event Action<Quest> OnQuestFailed;
        public static event Action<Quest> OnQuestTurnedIn;
        public static event Action<QuestObjective> OnObjectiveCompleted;
        public static event Action<Quest> OnQuestProgressUpdated;
        
        private Player.PlayerController playerController;
        
        void Start()
        {
            playerController = GetComponent<Player.PlayerController>();
            
            if (isServer)
            {
                LoadPlayerQuests();
                UpdateAvailableQuests();
            }
        }
        
        void LoadPlayerQuests()
        {
            if (playerController == null) return;
            
            // Load quest progress from database
            if (Database.DatabaseManager.Instance != null)
            {
                var questData = Database.DatabaseManager.Instance.LoadPlayerQuests(playerController.playerName);
                if (questData != null)
                {
                    activeQuests = questData.activeQuests ?? new List<Quest>();
                    completedQuests = questData.completedQuests ?? new List<Quest>();
                }
            }
        }
        
        void UpdateAvailableQuests()
        {
            availableQuests.Clear();
            
            if (questDatabase == null) return;
            
            foreach (Quest quest in questDatabase.allQuests)
            {
                if (CanAcceptQuest(quest))
                {
                    availableQuests.Add(quest);
                }
            }
        }
        
        bool CanAcceptQuest(Quest quest)
        {
            // Check if already completed and not repeatable
            if (completedQuests.Exists(q => q.questId == quest.questId) && !quest.isRepeatable)
                return false;
            
            // Check if already active
            if (activeQuests.Exists(q => q.questId == quest.questId))
                return false;
            
            // Check level requirement
            if (playerController.stats.level < quest.requiredLevel)
                return false;
            
            // Check prerequisites
            foreach (int prereqId in quest.prerequisiteQuests)
            {
                if (!completedQuests.Exists(q => q.questId == prereqId))
                    return false;
            }
            
            // Check if player has room for more quests
            if (activeQuests.Count >= maxActiveQuests)
                return false;
            
            return true;
        }
        
        [Command]
        public void CmdAcceptQuest(int questId)
        {
            Quest questToAccept = availableQuests.Find(q => q.questId == questId);
            if (questToAccept == null || !CanAcceptQuest(questToAccept))
                return;
            
            // Create a copy of the quest for the player
            Quest playerQuest = JsonUtility.FromJson<Quest>(JsonUtility.ToJson(questToAccept));
            playerQuest.status = QuestStatus.Active;
            playerQuest.acceptedTime = DateTime.Now;
            
            // Add to active quests
            activeQuests.Add(playerQuest);
            
            // Remove from available quests
            availableQuests.RemoveAll(q => q.questId == questId);
            
            // Save to database
            SavePlayerQuests();
            
            // Notify clients
            RpcOnQuestAccepted(playerQuest);
            OnQuestAccepted?.Invoke(playerQuest);
            
            Debug.Log($"Player {playerController.playerName} accepted quest: {playerQuest.title}");
        }
        
        [Command]
        public void CmdAbandonQuest(int questId)
        {
            Quest questToAbandon = activeQuests.Find(q => q.questId == questId);
            if (questToAbandon == null) return;
            
            // Remove from active quests
            activeQuests.RemoveAll(q => q.questId == questId);
            
            // Add back to available quests if still eligible
            UpdateAvailableQuests();
            
            // Save to database
            SavePlayerQuests();
            
            RpcOnQuestAbandoned(questId);
            Debug.Log($"Player {playerController.playerName} abandoned quest: {questToAbandon.title}");
        }
        
        [Server]
        public void UpdateQuestProgress(ObjectiveType type, string targetName, int targetId, int amount = 1, Vector3 location = default)
        {
            bool anyProgressMade = false;
            
            foreach (Quest quest in activeQuests)
            {
                if (quest.IsExpired)
                {
                    FailQuest(quest);
                    continue;
                }
                
                foreach (QuestObjective objective in quest.objectives)
                {
                    if (objective.isCompleted) continue;
                    
                    bool objectiveMatches = false;
                    
                    // Check if this update matches the objective
                    switch (type)
                    {
                        case ObjectiveType.KillMonster:
                            objectiveMatches = objective.type == ObjectiveType.KillMonster && 
                                             (objective.targetName == targetName || objective.targetId == targetId);
                            break;
                        case ObjectiveType.CollectItem:
                            objectiveMatches = objective.type == ObjectiveType.CollectItem && 
                                             (objective.targetName == targetName || objective.targetId == targetId);
                            break;
                        case ObjectiveType.TalkToNPC:
                            objectiveMatches = objective.type == ObjectiveType.TalkToNPC && 
                                             (objective.targetName == targetName || objective.targetId == targetId);
                            break;
                        case ObjectiveType.ReachLocation:
                            objectiveMatches = objective.type == ObjectiveType.ReachLocation && 
                                             Vector3.Distance(location, objective.targetLocation) <= objective.locationRadius;
                            break;
                        case ObjectiveType.UseItem:
                            objectiveMatches = objective.type == ObjectiveType.UseItem && 
                                             (objective.targetName == targetName || objective.targetId == targetId);
                            break;
                        case ObjectiveType.Craft:
                            objectiveMatches = objective.type == ObjectiveType.Craft && 
                                             (objective.targetName == targetName || objective.targetId == targetId);
                            break;
                    }
                    
                    if (objectiveMatches)
                    {
                        objective.currentAmount = Mathf.Min(objective.currentAmount + amount, objective.requiredAmount);
                        anyProgressMade = true;
                        
                        if (objective.isCompleted)
                        {
                            OnObjectiveCompleted?.Invoke(objective);
                            RpcOnObjectiveCompleted(quest.questId, objective.objectiveId);
                        }
                    }
                }
                
                // Check if quest is complete
                if (quest.IsComplete && quest.status == QuestStatus.Active)
                {
                    CompleteQuest(quest);
                }
                
                if (anyProgressMade)
                {
                    OnQuestProgressUpdated?.Invoke(quest);
                    RpcOnQuestProgressUpdated(quest);
                }
            }
            
            if (anyProgressMade)
            {
                SavePlayerQuests();
            }
        }
        
        [Server]
        void CompleteQuest(Quest quest)
        {
            quest.status = QuestStatus.Completed;
            quest.completedTime = DateTime.Now;
            
            OnQuestCompleted?.Invoke(quest);
            RpcOnQuestCompleted(quest);
            
            Debug.Log($"Player {playerController.playerName} completed quest: {quest.title}");
        }
        
        [Server]
        void FailQuest(Quest quest)
        {
            quest.status = QuestStatus.Failed;
            activeQuests.Remove(quest);
            
            // Add back to available if repeatable
            if (quest.isRepeatable)
            {
                UpdateAvailableQuests();
            }
            
            OnQuestFailed?.Invoke(quest);
            RpcOnQuestFailed(quest.questId);
            
            SavePlayerQuests();
            Debug.Log($"Player {playerController.playerName} failed quest: {quest.title}");
        }
        
        [Command]
        public void CmdTurnInQuest(int questId, int npcId = -1)
        {
            Quest questToTurnIn = activeQuests.Find(q => q.questId == questId && q.status == QuestStatus.Completed);
            if (questToTurnIn == null) return;
            
            // Give rewards
            GiveQuestRewards(questToTurnIn);
            
            // Move quest to completed
            activeQuests.Remove(questToTurnIn);
            questToTurnIn.status = QuestStatus.TurnedIn;
            
            if (!questToTurnIn.isRepeatable)
            {
                completedQuests.Add(questToTurnIn);
            }
            
            // Update available quests (might unlock new ones)
            UpdateAvailableQuests();
            
            // Save to database
            SavePlayerQuests();
            
            OnQuestTurnedIn?.Invoke(questToTurnIn);
            RpcOnQuestTurnedIn(questId);
            
            Debug.Log($"Player {playerController.playerName} turned in quest: {questToTurnIn.title}");
        }
        
        void GiveQuestRewards(Quest quest)
        {
            // Give experience
            if (quest.experienceReward > 0)
            {
                playerController.stats.experience += quest.experienceReward;
                // Check for level up
                CheckLevelUp();
            }
            
            // Give gold
            if (quest.goldReward > 0)
            {
                // Add gold to player inventory (would need inventory system)
                Debug.Log($"Player received {quest.goldReward} gold");
            }
            
            // Give item rewards
            foreach (QuestReward reward in quest.rewards)
            {
                switch (reward.type)
                {
                    case RewardType.Item:
                        // Add item to inventory (would need inventory system)
                        Debug.Log($"Player received {reward.amount}x {reward.itemName}");
                        break;
                    case RewardType.Experience:
                        playerController.stats.experience += reward.amount;
                        break;
                }
            }
        }
        
        void CheckLevelUp()
        {
            while (playerController.stats.experience >= playerController.stats.experienceToNextLevel)
            {
                playerController.stats.experience -= playerController.stats.experienceToNextLevel;
                playerController.stats.level++;
                playerController.stats.experienceToNextLevel = CalculateExperienceToNextLevel(playerController.stats.level);
                
                // Level up bonuses
                playerController.stats.maxHealth += 10;
                playerController.stats.maxMana += 5;
                playerController.stats.health = playerController.stats.maxHealth;
                playerController.stats.mana = playerController.stats.maxMana;
                
                Debug.Log($"Player {playerController.playerName} leveled up to {playerController.stats.level}!");
                RpcOnLevelUp(playerController.stats.level);
            }
        }
        
        int CalculateExperienceToNextLevel(int level)
        {
            return 100 + (level * 50); // Simple formula: 100, 150, 200, 250, etc.
        }
        
        void SavePlayerQuests()
        {
            if (Database.DatabaseManager.Instance != null && playerController != null)
            {
                var questData = new PlayerQuestData
                {
                    playerName = playerController.playerName,
                    activeQuests = activeQuests,
                    completedQuests = completedQuests
                };
                Database.DatabaseManager.Instance.SavePlayerQuests(questData);
            }
        }
        
        // Client RPCs
        [ClientRpc]
        void RpcOnQuestAccepted(Quest quest)
        {
            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowMessage($"Quest Accepted: {quest.title}", Color.green);
            }
        }
        
        [ClientRpc]
        void RpcOnQuestCompleted(Quest quest)
        {
            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowMessage($"Quest Completed: {quest.title}", Color.yellow);
            }
        }
        
        [ClientRpc]
        void RpcOnQuestFailed(int questId)
        {
            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowMessage("Quest Failed!", Color.red);
            }
        }
        
        [ClientRpc]
        void RpcOnQuestTurnedIn(int questId)
        {
            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowMessage("Quest Turned In!", Color.cyan);
            }
        }
        
        [ClientRpc]
        void RpcOnObjectiveCompleted(int questId, int objectiveId)
        {
            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowMessage("Objective Complete!", Color.white);
            }
        }
        
        [ClientRpc]
        void RpcOnQuestProgressUpdated(Quest quest)
        {
            // Update quest UI
        }
        
        [ClientRpc]
        void RpcOnQuestAbandoned(int questId)
        {
            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowMessage("Quest Abandoned", Color.gray);
            }
        }
        
        [ClientRpc]
        void RpcOnLevelUp(int newLevel)
        {
            if (UI.UIManager.Instance != null)
            {
                UI.UIManager.Instance.ShowMessage($"Level Up! Now level {newLevel}", Color.gold);
            }
        }
        
        // Public methods for external systems
        public List<Quest> GetAvailableQuests() => availableQuests;
        public List<Quest> GetActiveQuests() => activeQuests;
        public List<Quest> GetCompletedQuests() => completedQuests;
        
        public Quest GetQuestById(int questId)
        {
            return activeQuests.Find(q => q.questId == questId) ?? 
                   completedQuests.Find(q => q.questId == questId) ?? 
                   availableQuests.Find(q => q.questId == questId);
        }
        
        public bool HasCompletedQuest(int questId)
        {
            return completedQuests.Exists(q => q.questId == questId);
        }
        
        public bool HasActiveQuest(int questId)
        {
            return activeQuests.Exists(q => q.questId == questId);
        }
    }
    
    [System.Serializable]
    public class PlayerQuestData
    {
        public string playerName;
        public List<Quest> activeQuests;
        public List<Quest> completedQuests;
    }
}