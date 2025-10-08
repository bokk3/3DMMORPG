using UnityEngine;
using Mirror;
using System.Collections.Generic;
using System.Linq;

namespace MMORPG.NPCs
{
    public enum NPCType
    {
        QuestGiver,
        Merchant,
        Trainer,
        Guard,
        Citizen,
        Enemy
    }
    
    [System.Serializable]
    public class NPCData
    {
        public int npcId;
        public string npcName;
        public NPCType npcType;
        public List<string> dialogues = new List<string>();
        public List<int> availableQuests = new List<int>();
        public List<int> questsToTurnIn = new List<int>();
        public bool isInteractable = true;
        public float interactionRange = 3f;
    }
    
    public class NPCController : NetworkBehaviour
    {
        [Header("NPC Configuration")]
        public NPCData npcData;
        public GameObject questMarkerPrefab;
        public GameObject interactionPromptPrefab;
        
        [Header("Visual Components")]
        public Canvas worldCanvas;
        public Transform markerPosition;
        public Animator animator;
        
        [Header("Quest Markers")]
        public Color availableQuestColor = Color.yellow;
        public Color completedQuestColor = Color.blue;
        public Color turnInQuestColor = Color.green;
        
        private GameObject currentQuestMarker;
        private GameObject interactionPrompt;
        private List<Player.PlayerController> nearbyPlayers = new List<Player.PlayerController>();
        private Quests.QuestDatabase questDatabase;
        
        void Start()
        {
            if (worldCanvas == null)
            {
                CreateWorldCanvas();
            }
            
            if (markerPosition == null)
            {
                markerPosition = transform;
            }
            
            // Find quest database
            var questSystem = FindObjectOfType<Quests.QuestSystem>();
            if (questSystem != null)
            {
                questDatabase = questSystem.questDatabase;
            }
            
            // Initialize NPC
            InitializeNPC();
            
            if (isServer)
            {
                StartCoroutine(UpdateQuestMarkersRoutine());
            }
        }
        
        void CreateWorldCanvas()
        {
            GameObject canvasObj = new GameObject("NPCCanvas");
            canvasObj.transform.SetParent(transform);
            canvasObj.transform.localPosition = Vector3.zero;
            
            worldCanvas = canvasObj.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.worldCamera = Camera.main;
            
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10f;
            
            RectTransform rect = canvasObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(200, 100);
        }
        
        void InitializeNPC()
        {
            gameObject.name = $"NPC_{npcData.npcName}_{npcData.npcId}";
            
            // Add collider for interaction detection
            if (GetComponent<Collider>() == null)
            {
                SphereCollider interactionCollider = gameObject.AddComponent<SphereCollider>();
                interactionCollider.radius = npcData.interactionRange;
                interactionCollider.isTrigger = true;
            }
        }
        
        System.Collections.IEnumerator UpdateQuestMarkersRoutine()
        {
            while (true)
            {
                UpdateQuestMarkers();
                yield return new WaitForSeconds(1f); // Update every second
            }
        }
        
        void UpdateQuestMarkers()
        {
            if (nearbyPlayers.Count == 0)
            {
                if (currentQuestMarker != null)
                {
                    currentQuestMarker.SetActive(false);
                }
                return;
            }
            
            // Check quest status for nearby players
            Player.PlayerController closestPlayer = GetClosestPlayer();
            if (closestPlayer == null) return;
            
            Quests.QuestSystem playerQuestSystem = closestPlayer.GetComponent<Quests.QuestSystem>();
            if (playerQuestSystem == null) return;
            
            QuestMarkerType markerType = GetQuestMarkerType(playerQuestSystem);
            UpdateQuestMarker(markerType);
        }
        
        QuestMarkerType GetQuestMarkerType(Quests.QuestSystem questSystem)
        {
            // Check for completed quests to turn in
            foreach (int questId in npcData.questsToTurnIn)
            {
                var activeQuest = questSystem.GetActiveQuests().Find(q => q.questId == questId && q.IsComplete);
                if (activeQuest != null)
                {
                    return QuestMarkerType.TurnIn;
                }
            }
            
            // Check for available quests
            foreach (int questId in npcData.availableQuests)
            {
                if (questDatabase != null)
                {
                    var quest = questDatabase.GetQuestById(questId);
                    if (quest != null && !questSystem.HasCompletedQuest(questId) && !questSystem.HasActiveQuest(questId))
                    {
                        // Check if player meets requirements
                        if (questSystem.GetComponent<Player.PlayerController>().stats.level >= quest.requiredLevel)
                        {
                            return QuestMarkerType.Available;
                        }
                    }
                }
            }
            
            return QuestMarkerType.None;
        }
        
        void UpdateQuestMarker(QuestMarkerType markerType)
        {
            if (currentQuestMarker != null)
            {
                Destroy(currentQuestMarker);
                currentQuestMarker = null;
            }
            
            if (markerType == QuestMarkerType.None) return;
            
            if (questMarkerPrefab != null)
            {
                currentQuestMarker = Instantiate(questMarkerPrefab, markerPosition.position + Vector3.up * 3f, Quaternion.identity);
                currentQuestMarker.transform.SetParent(worldCanvas.transform);
                
                // Set marker color based on type
                Renderer markerRenderer = currentQuestMarker.GetComponent<Renderer>();
                if (markerRenderer != null)
                {
                    switch (markerType)
                    {
                        case QuestMarkerType.Available:
                            markerRenderer.material.color = availableQuestColor;
                            break;
                        case QuestMarkerType.TurnIn:
                            markerRenderer.material.color = turnInQuestColor;
                            break;
                        case QuestMarkerType.Completed:
                            markerRenderer.material.color = completedQuestColor;
                            break;
                    }
                }
            }
        }
        
        Player.PlayerController GetClosestPlayer()
        {
            if (nearbyPlayers.Count == 0) return null;
            
            Player.PlayerController closest = null;
            float closestDistance = float.MaxValue;
            
            foreach (var player in nearbyPlayers)
            {
                if (player == null) continue;
                
                float distance = Vector3.Distance(transform.position, player.transform.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = player;
                }
            }
            
            return closest;
        }
        
        void OnTriggerEnter(Collider other)
        {
            Player.PlayerController player = other.GetComponent<Player.PlayerController>();
            if (player != null && player.isLocalPlayer)
            {
                nearbyPlayers.Add(player);
                ShowInteractionPrompt(true);
            }
        }
        
        void OnTriggerExit(Collider other)
        {
            Player.PlayerController player = other.GetComponent<Player.PlayerController>();
            if (player != null)
            {
                nearbyPlayers.Remove(player);
                if (nearbyPlayers.Count == 0)
                {
                    ShowInteractionPrompt(false);
                }
            }
        }
        
        void ShowInteractionPrompt(bool show)
        {
            if (show && interactionPrompt == null && interactionPromptPrefab != null)
            {
                interactionPrompt = Instantiate(interactionPromptPrefab, markerPosition.position + Vector3.up * 2f, Quaternion.identity);
                interactionPrompt.transform.SetParent(worldCanvas.transform);
            }
            else if (!show && interactionPrompt != null)
            {
                Destroy(interactionPrompt);
                interactionPrompt = null;
            }
        }
        
        void Update()
        {
            // Handle interaction input
            if (nearbyPlayers.Count > 0 && Input.GetKeyDown(KeyCode.E))
            {
                Player.PlayerController closestPlayer = GetClosestPlayer();
                if (closestPlayer != null && closestPlayer.isLocalPlayer)
                {
                    CmdInteractWithNPC(closestPlayer.netIdentity);
                }
            }
            
            // Make markers face camera
            if (currentQuestMarker != null && Camera.main != null)
            {
                currentQuestMarker.transform.LookAt(Camera.main.transform);
                currentQuestMarker.transform.Rotate(0, 180, 0);
            }
            
            if (interactionPrompt != null && Camera.main != null)
            {
                interactionPrompt.transform.LookAt(Camera.main.transform);
                interactionPrompt.transform.Rotate(0, 180, 0);
            }
        }
        
        [Command(requiresAuthority = false)]
        void CmdInteractWithNPC(NetworkIdentity playerIdentity)
        {
            Player.PlayerController player = playerIdentity.GetComponent<Player.PlayerController>();
            if (player == null) return;
            
            Quests.QuestSystem questSystem = player.GetComponent<Quests.QuestSystem>();
            
            // Check distance
            float distance = Vector3.Distance(transform.position, player.transform.position);
            if (distance > npcData.interactionRange) return;
            
            // Handle interaction based on NPC type
            switch (npcData.npcType)
            {
                case NPCType.QuestGiver:
                    HandleQuestInteraction(questSystem, player);
                    break;
                case NPCType.Merchant:
                    HandleMerchantInteraction(player);
                    break;
                case NPCType.Trainer:
                    HandleTrainerInteraction(player);
                    break;
                default:
                    HandleGeneralInteraction(player);
                    break;
            }
        }
        
        void HandleQuestInteraction(Quests.QuestSystem questSystem, Player.PlayerController player)
        {
            if (questSystem == null) return;
            
            // Check for quests to turn in first
            foreach (int questId in npcData.questsToTurnIn)
            {
                var completedQuest = questSystem.GetActiveQuests().Find(q => q.questId == questId && q.IsComplete);
                if (completedQuest != null)
                {
                    // Show turn-in dialog
                    RpcShowQuestTurnInDialog(player.netIdentity, questId);
                    return;
                }
            }
            
            // Check for available quests
            List<int> availableQuestIds = new List<int>();
            foreach (int questId in npcData.availableQuests)
            {
                if (questDatabase != null)
                {
                    var quest = questDatabase.GetQuestById(questId);
                    if (quest != null && !questSystem.HasCompletedQuest(questId) && !questSystem.HasActiveQuest(questId))
                    {
                        if (player.stats.level >= quest.requiredLevel)
                        {
                            availableQuestIds.Add(questId);
                        }
                    }
                }
            }
            
            if (availableQuestIds.Count > 0)
            {
                RpcShowQuestDialog(player.netIdentity, availableQuestIds.ToArray());
            }
            else
            {
                RpcShowGeneralDialog(player.netIdentity);
            }
        }
        
        void HandleMerchantInteraction(Player.PlayerController player)
        {
            RpcShowMerchantDialog(player.netIdentity);
        }
        
        void HandleTrainerInteraction(Player.PlayerController player)
        {
            RpcShowTrainerDialog(player.netIdentity);
        }
        
        void HandleGeneralInteraction(Player.PlayerController player)
        {
            RpcShowGeneralDialog(player.netIdentity);
        }
        
        [ClientRpc]
        void RpcShowQuestDialog(NetworkIdentity playerIdentity, int[] availableQuestIds)
        {
            if (playerIdentity.isLocalPlayer && UI.UIManager.Instance != null)
            {
                // Show quest selection UI
                Debug.Log($"Showing quest dialog with {availableQuestIds.Length} available quests");
                // UI.UIManager.Instance.ShowQuestDialog(npcData, availableQuestIds);
            }
        }
        
        [ClientRpc]
        void RpcShowQuestTurnInDialog(NetworkIdentity playerIdentity, int questId)
        {
            if (playerIdentity.isLocalPlayer && UI.UIManager.Instance != null)
            {
                Debug.Log($"Showing quest turn-in dialog for quest {questId}");
                // UI.UIManager.Instance.ShowQuestTurnInDialog(npcData, questId);
            }
        }
        
        [ClientRpc]
        void RpcShowMerchantDialog(NetworkIdentity playerIdentity)
        {
            if (playerIdentity.isLocalPlayer && UI.UIManager.Instance != null)
            {
                Debug.Log("Showing merchant dialog");
                // UI.UIManager.Instance.ShowMerchantDialog(npcData);
            }
        }
        
        [ClientRpc]
        void RpcShowTrainerDialog(NetworkIdentity playerIdentity)
        {
            if (playerIdentity.isLocalPlayer && UI.UIManager.Instance != null)
            {
                Debug.Log("Showing trainer dialog");
                // UI.UIManager.Instance.ShowTrainerDialog(npcData);
            }
        }
        
        [ClientRpc]
        void RpcShowGeneralDialog(NetworkIdentity playerIdentity)
        {
            if (playerIdentity.isLocalPlayer && UI.UIManager.Instance != null)
            {
                string dialogue = npcData.dialogues.Count > 0 ? 
                    npcData.dialogues[Random.Range(0, npcData.dialogues.Count)] : 
                    "Hello, traveler!";
                    
                Debug.Log($"{npcData.npcName} says: {dialogue}");
                UI.UIManager.Instance.ShowMessage($"{npcData.npcName}: {dialogue}", Color.white);
            }
        }
        
        // Public methods for quest system integration
        public void AcceptQuest(int questId, Player.PlayerController player)
        {
            Quests.QuestSystem questSystem = player.GetComponent<Quests.QuestSystem>();
            if (questSystem != null)
            {
                questSystem.CmdAcceptQuest(questId);
            }
        }
        
        public void TurnInQuest(int questId, Player.PlayerController player)
        {
            Quests.QuestSystem questSystem = player.GetComponent<Quests.QuestSystem>();
            if (questSystem != null)
            {
                questSystem.CmdTurnInQuest(questId, npcData.npcId);
            }
        }
    }
    
    public enum QuestMarkerType
    {
        None,
        Available,
        TurnIn,
        Completed
    }
}