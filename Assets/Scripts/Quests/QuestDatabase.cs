using System.Collections.Generic;
using UnityEngine;

namespace MMORPG.Quests
{
    [CreateAssetMenu(fileName = "QuestDatabase", menuName = "MMORPG/Quest Database")]
    public class QuestDatabase : ScriptableObject
    {
        [Header("Quest Collections")]
        public List<Quest> allQuests = new List<Quest>();
        public List<Quest> mainQuests = new List<Quest>();
        public List<Quest> sideQuests = new List<Quest>();
        public List<Quest> dailyQuests = new List<Quest>();
        public List<Quest> weeklyQuests = new List<Quest>();
        
        [Header("Default Quests")]
        [SerializeField] private bool generateDefaultQuests = true;
        
        void OnEnable()
        {
            if (generateDefaultQuests && allQuests.Count == 0)
            {
                GenerateDefaultQuests();
                generateDefaultQuests = false;
            }
        }
        
        void GenerateDefaultQuests()
        {
            // Starter Quests
            CreateStarterQuests();
            
            // Combat Quests
            CreateCombatQuests();
            
            // Exploration Quests
            CreateExplorationQuests();
            
            // Daily Quests
            CreateDailyQuests();
            
            // Class-specific Quests
            CreateClassQuests();
            
            Debug.Log($"Generated {allQuests.Count} default quests");
        }
        
        void CreateStarterQuests()
        {
            // Welcome Quest
            Quest welcomeQuest = new Quest
            {
                questId = 1,
                title = "Welcome to the World",
                description = "Learn the basics of gameplay by talking to the Tutorial Master.",
                questType = QuestType.Main,
                requiredLevel = 1,
                experienceReward = 50,
                goldReward = 10,
                isRepeatable = false
            };
            
            welcomeQuest.objectives.Add(new QuestObjective
            {
                objectiveId = 1,
                description = "Talk to Tutorial Master",
                type = ObjectiveType.TalkToNPC,
                targetName = "Tutorial Master",
                targetId = 1001,
                requiredAmount = 1,
                currentAmount = 0
            });
            
            allQuests.Add(welcomeQuest);
            mainQuests.Add(welcomeQuest);
            
            // First Combat Quest
            Quest firstCombat = new Quest
            {
                questId = 2,
                title = "Your First Battle",
                description = "Defeat 5 Training Dummies to learn combat basics.",
                questType = QuestType.Main,
                requiredLevel = 1,
                experienceReward = 100,
                goldReward = 25,
                isRepeatable = false,
                prerequisiteQuests = new List<int> { 1 }
            };
            
            firstCombat.objectives.Add(new QuestObjective
            {
                objectiveId = 1,
                description = "Defeat Training Dummies",
                type = ObjectiveType.KillMonster,
                targetName = "Training Dummy",
                targetId = 2001,
                requiredAmount = 5,
                currentAmount = 0
            });
            
            allQuests.Add(firstCombat);
            mainQuests.Add(firstCombat);
        }
        
        void CreateCombatQuests()
        {
            // Goblin Threat
            Quest goblinQuest = new Quest
            {
                questId = 10,
                title = "Goblin Menace",
                description = "The goblins have been raiding our supply lines. Eliminate 10 goblins to restore peace.",
                questType = QuestType.Side,
                requiredLevel = 3,
                experienceReward = 200,
                goldReward = 50,
                isRepeatable = false
            };
            
            goblinQuest.objectives.Add(new QuestObjective
            {
                objectiveId = 1,
                description = "Kill Goblins",
                type = ObjectiveType.KillMonster,
                targetName = "Goblin",
                targetId = 3001,
                requiredAmount = 10,
                currentAmount = 0
            });
            
            goblinQuest.rewards.Add(new QuestReward
            {
                type = RewardType.Item,
                itemId = 1001,
                itemName = "Iron Sword",
                amount = 1
            });
            
            allQuests.Add(goblinQuest);
            sideQuests.Add(goblinQuest);
            
            // Wolf Pack
            Quest wolfQuest = new Quest
            {
                questId = 11,
                title = "Wolf Pack Problem",
                description = "A dangerous wolf pack threatens travelers. Defeat the Alpha Wolf and 8 wolves.",
                questType = QuestType.Side,
                requiredLevel = 5,
                experienceReward = 350,
                goldReward = 75,
                isRepeatable = false
            };
            
            wolfQuest.objectives.Add(new QuestObjective
            {
                objectiveId = 1,
                description = "Kill Wolves",
                type = ObjectiveType.KillMonster,
                targetName = "Wolf",
                targetId = 3002,
                requiredAmount = 8,
                currentAmount = 0
            });
            
            wolfQuest.objectives.Add(new QuestObjective
            {
                objectiveId = 2,
                description = "Defeat Alpha Wolf",
                type = ObjectiveType.KillMonster,
                targetName = "Alpha Wolf",
                targetId = 3003,
                requiredAmount = 1,
                currentAmount = 0
            });
            
            allQuests.Add(wolfQuest);
            sideQuests.Add(wolfQuest);
        }
        
        void CreateExplorationQuests()
        {
            // Discover Locations
            Quest exploreQuest = new Quest
            {
                questId = 20,
                title = "Explorer's Journey",
                description = "Discover the ancient ruins hidden in the forest.",
                questType = QuestType.Exploration,
                requiredLevel = 4,
                experienceReward = 150,
                goldReward = 30,
                isRepeatable = false
            };
            
            exploreQuest.objectives.Add(new QuestObjective
            {
                objectiveId = 1,
                description = "Discover Ancient Ruins",
                type = ObjectiveType.ReachLocation,
                targetName = "Ancient Ruins",
                targetLocation = new Vector3(100, 0, 150),
                locationRadius = 10f,
                requiredAmount = 1,
                currentAmount = 0
            });
            
            allQuests.Add(exploreQuest);
            sideQuests.Add(exploreQuest);
            
            // Collect Resources
            Quest gatherQuest = new Quest
            {
                questId = 21,
                title = "Herb Gathering",
                description = "The local healer needs medicinal herbs. Gather 15 healing herbs from the forest.",
                questType = QuestType.Side,
                requiredLevel = 2,
                experienceReward = 75,
                goldReward = 20,
                isRepeatable = true
            };
            
            gatherQuest.objectives.Add(new QuestObjective
            {
                objectiveId = 1,
                description = "Collect Healing Herbs",
                type = ObjectiveType.CollectItem,
                targetName = "Healing Herb",
                targetId = 4001,
                requiredAmount = 15,
                currentAmount = 0
            });
            
            allQuests.Add(gatherQuest);
            sideQuests.Add(gatherQuest);
        }
        
        void CreateDailyQuests()
        {
            // Daily Monster Slaying
            Quest dailySlaying = new Quest
            {
                questId = 100,
                title = "Daily Monster Hunt",
                description = "Help keep the roads safe by eliminating monsters. Kill 20 monsters of any type.",
                questType = QuestType.Daily,
                requiredLevel = 5,
                experienceReward = 300,
                goldReward = 100,
                isRepeatable = true,
                timeLimit = 86400 // 24 hours
            };
            
            dailySlaying.objectives.Add(new QuestObjective
            {
                objectiveId = 1,
                description = "Kill Any Monsters",
                type = ObjectiveType.KillMonster,
                targetName = "Any",
                targetId = -1,
                requiredAmount = 20,
                currentAmount = 0
            });
            
            allQuests.Add(dailySlaying);
            dailyQuests.Add(dailySlaying);
            
            // Daily Resource Collection
            Quest dailyGathering = new Quest
            {
                questId = 101,
                title = "Daily Resource Collection",
                description = "Gather various resources to supply the town. Collect 30 items total.",
                questType = QuestType.Daily,
                requiredLevel = 3,
                experienceReward = 200,
                goldReward = 75,
                isRepeatable = true,
                timeLimit = 86400
            };
            
            dailyGathering.objectives.Add(new QuestObjective
            {
                objectiveId = 1,
                description = "Collect Any Resources",
                type = ObjectiveType.CollectItem,
                targetName = "Any",
                targetId = -1,
                requiredAmount = 30,
                currentAmount = 0
            });
            
            allQuests.Add(dailyGathering);
            dailyQuests.Add(dailyGathering);
        }
        
        void CreateClassQuests()
        {
            // Warrior Quest
            Quest warriorQuest = new Quest
            {
                questId = 200,
                title = "Warrior's Trial",
                description = "Prove your strength by defeating powerful enemies in single combat.",
                questType = QuestType.Main,
                requiredLevel = 10,
                experienceReward = 500,
                goldReward = 200,
                isRepeatable = false
            };
            
            warriorQuest.objectives.Add(new QuestObjective
            {
                objectiveId = 1,
                description = "Defeat Elite Orcs",
                type = ObjectiveType.KillMonster,
                targetName = "Elite Orc",
                targetId = 5001,
                requiredAmount = 3,
                currentAmount = 0
            });
            
            warriorQuest.rewards.Add(new QuestReward
            {
                type = RewardType.Item,
                itemId = 2001,
                itemName = "Warrior's Blade",
                amount = 1
            });
            
            allQuests.Add(warriorQuest);
            mainQuests.Add(warriorQuest);
            
            // Mage Quest
            Quest mageQuest = new Quest
            {
                questId = 201,
                title = "Arcane Mastery",
                description = "Study ancient magic by collecting rare magical crystals.",
                questType = QuestType.Main,
                requiredLevel = 10,
                experienceReward = 500,
                goldReward = 200,
                isRepeatable = false
            };
            
            mageQuest.objectives.Add(new QuestObjective
            {
                objectiveId = 1,
                description = "Collect Magic Crystals",
                type = ObjectiveType.CollectItem,
                targetName = "Magic Crystal",
                targetId = 6001,
                requiredAmount = 5,
                currentAmount = 0
            });
            
            mageQuest.rewards.Add(new QuestReward
            {
                type = RewardType.Item,
                itemId = 2002,
                itemName = "Arcane Staff",
                amount = 1
            });
            
            allQuests.Add(mageQuest);
            mainQuests.Add(mageQuest);
            
            // Archer Quest
            Quest archerQuest = new Quest
            {
                questId = 202,
                title = "Master Marksman",
                description = "Demonstrate your precision by hunting specific creatures with ranged attacks only.",
                questType = QuestType.Main,
                requiredLevel = 10,
                experienceReward = 500,
                goldReward = 200,
                isRepeatable = false
            };
            
            archerQuest.objectives.Add(new QuestObjective
            {
                objectiveId = 1,
                description = "Hunt Shadow Bears",
                type = ObjectiveType.KillMonster,
                targetName = "Shadow Bear",
                targetId = 5002,
                requiredAmount = 5,
                currentAmount = 0
            });
            
            archerQuest.rewards.Add(new QuestReward
            {
                type = RewardType.Item,
                itemId = 2003,
                itemName = "Eagle Eye Bow",
                amount = 1
            });
            
            allQuests.Add(archerQuest);
            mainQuests.Add(archerQuest);
            
            // Rogue Quest
            Quest rogueQuest = new Quest
            {
                questId = 203,
                title = "Shadow Walker",
                description = "Infiltrate enemy camps and retrieve stolen intelligence without being detected.",
                questType = QuestType.Main,
                requiredLevel = 10,
                experienceReward = 500,
                goldReward = 200,
                isRepeatable = false
            };
            
            rogueQuest.objectives.Add(new QuestObjective
            {
                objectiveId = 1,
                description = "Retrieve Intelligence",
                type = ObjectiveType.CollectItem,
                targetName = "Secret Documents",
                targetId = 7001,
                requiredAmount = 3,
                currentAmount = 0
            });
            
            rogueQuest.rewards.Add(new QuestReward
            {
                type = RewardType.Item,
                itemId = 2004,
                itemName = "Shadow Daggers",
                amount = 1
            });
            
            allQuests.Add(rogueQuest);
            mainQuests.Add(rogueQuest);
        }
        
        public Quest GetQuestById(int questId)
        {
            return allQuests.Find(q => q.questId == questId);
        }
        
        public List<Quest> GetQuestsByLevel(int playerLevel)
        {
            return allQuests.FindAll(q => q.requiredLevel <= playerLevel);
        }
        
        public List<Quest> GetQuestsByType(QuestType type)
        {
            return allQuests.FindAll(q => q.questType == type);
        }
        
        public List<Quest> GetAvailableQuests(int playerLevel, List<int> completedQuestIds)
        {
            List<Quest> availableQuests = new List<Quest>();
            
            foreach (Quest quest in allQuests)
            {
                // Check level requirement
                if (playerLevel < quest.requiredLevel) continue;
                
                // Check if already completed and not repeatable
                if (completedQuestIds.Contains(quest.questId) && !quest.isRepeatable) continue;
                
                // Check prerequisites
                bool hasPrerequisites = true;
                foreach (int prereqId in quest.prerequisiteQuests)
                {
                    if (!completedQuestIds.Contains(prereqId))
                    {
                        hasPrerequisites = false;
                        break;
                    }
                }
                
                if (hasPrerequisites)
                {
                    availableQuests.Add(quest);
                }
            }
            
            return availableQuests;
        }
    }
}