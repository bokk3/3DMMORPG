using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using Mirror;

namespace MMORPG.Combat
{
    public class CombatUI : MonoBehaviour
    {
        [Header("Player Health & Mana")]
        public Slider healthBar;
        public Slider manaBar;
        public TextMeshProUGUI healthText;
        public TextMeshProUGUI manaText;
        public Image healthFill;
        public Image manaFill;
        
        [Header("Target Health")]
        public GameObject targetPanel;
        public Slider targetHealthBar;
        public TextMeshProUGUI targetNameText;
        public TextMeshProUGUI targetHealthText;
        public Image targetHealthFill;
        
        [Header("Ability Hotbar")]
        public Transform abilityHotbar;
        public GameObject abilitySlotPrefab;
        public int maxAbilitySlots = 8;
        
        [Header("Combat State")]
        public GameObject combatIndicator;
        public TextMeshProUGUI combatStateText;
        public Image combatStateBg;
        
        [Header("Colors")]
        public Color healthColor = Color.red;
        public Color manaColor = Color.blue;
        public Color lowHealthColor = Color.red;
        public Color lowManaColor = new Color(0.3f, 0.3f, 1f);
        public Color inCombatColor = Color.red;
        public Color outOfCombatColor = Color.green;
        
        [Header("Animation")]
        public float barAnimationSpeed = 2f;
        public AnimationCurve healthPulseCurve = AnimationCurve.EaseInOut(0, 1, 1, 0.7f);
        
        private CombatSystem playerCombat;
        private CombatSystem targetCombat;
        private List<AbilitySlot> abilitySlots = new List<AbilitySlot>();
        
        private float targetHealthValue;
        private float targetManaValue;
        private bool isInitialized = false;
        
        void Start()
        {
            InitializeCombatUI();
        }
        
        void InitializeCombatUI()
        {
            // Find player combat system
            if (NetworkClient.localPlayer != null)
            {
                playerCombat = NetworkClient.localPlayer.GetComponent<CombatSystem>();
            }
            
            if (playerCombat == null)
            {
                Debug.LogWarning("CombatUI: No player CombatSystem found!");
                return;
            }
            
            // Initialize health and mana bar colors
            healthFill.color = healthColor;
            manaFill.color = manaColor;
            targetHealthFill.color = healthColor;
            
            // Create ability slots
            CreateAbilitySlots();
            
            // Hide target panel initially
            if (targetPanel != null)
                targetPanel.SetActive(false);
            
            // Subscribe to combat events
            CombatSystem.OnCombatStart += OnCombatStart;
            CombatSystem.OnCombatEnd += OnCombatEnd;
            CombatSystem.OnDamageReceived += OnDamageReceived;
            
            isInitialized = true;
        }
        
        void CreateAbilitySlots()
        {
            if (abilityHotbar == null || abilitySlotPrefab == null) return;
            
            // Clear existing slots
            foreach (Transform child in abilityHotbar)
            {
                Destroy(child.gameObject);
            }
            abilitySlots.Clear();
            
            // Create new slots
            for (int i = 0; i < maxAbilitySlots; i++)
            {
                GameObject slotObj = Instantiate(abilitySlotPrefab, abilityHotbar);
                AbilitySlot slot = slotObj.GetComponent<AbilitySlot>();
                
                if (slot == null)
                {
                    slot = slotObj.AddComponent<AbilitySlot>();
                }
                
                slot.slotIndex = i;
                slot.combatUI = this;
                abilitySlots.Add(slot);
                
                // Set hotkey (1-8)
                if (i < 8)
                {
                    slot.hotkey = KeyCode.Alpha1 + i;
                }
            }
            
            // Assign abilities to slots
            if (playerCombat != null && playerCombat.availableAbilities.Count > 0)
            {
                for (int i = 0; i < Mathf.Min(playerCombat.availableAbilities.Count, abilitySlots.Count); i++)
                {
                    abilitySlots[i].SetAbility(playerCombat.availableAbilities[i]);
                }
            }
        }
        
        void Update()
        {
            if (!isInitialized || playerCombat == null) return;
            
            UpdatePlayerBars();
            UpdateTargetBar();
            UpdateCombatState();
            UpdateAbilitySlots();
            HandleInput();
        }
        
        void UpdatePlayerBars()
        {
            // Animate health bar
            targetHealthValue = (float)playerCombat.stats.currentHealth / playerCombat.stats.maxHealth;
            healthBar.value = Mathf.Lerp(healthBar.value, targetHealthValue, Time.deltaTime * barAnimationSpeed);
            
            // Animate mana bar
            targetManaValue = (float)playerCombat.stats.currentMana / playerCombat.stats.maxMana;
            manaBar.value = Mathf.Lerp(manaBar.value, targetManaValue, Time.deltaTime * barAnimationSpeed);
            
            // Update text
            healthText.text = $"{playerCombat.stats.currentHealth}/{playerCombat.stats.maxHealth}";
            manaText.text = $"{playerCombat.stats.currentMana}/{playerCombat.stats.maxMana}";
            
            // Change colors based on health/mana levels
            UpdateBarColors();
        }
        
        void UpdateBarColors()
        {
            // Health color based on percentage
            if (targetHealthValue < 0.25f)
            {
                healthFill.color = Color.Lerp(healthColor, lowHealthColor, 
                    healthPulseCurve.Evaluate(Mathf.PingPong(Time.time * 2f, 1f)));
            }
            else
            {
                healthFill.color = healthColor;
            }
            
            // Mana color based on percentage
            if (targetManaValue < 0.25f)
            {
                manaFill.color = lowManaColor;
            }
            else
            {
                manaFill.color = manaColor;
            }
        }
        
        void UpdateTargetBar()
        {
            NetworkIdentity currentTarget = playerCombat.currentTarget;
            
            if (currentTarget != null && currentTarget != playerCombat.netIdentity)
            {
                targetCombat = currentTarget.GetComponent<CombatSystem>();
                
                if (targetCombat != null)
                {
                    // Show target panel
                    if (targetPanel != null && !targetPanel.activeSelf)
                        targetPanel.SetActive(true);
                    
                    // Update target health bar
                    float targetHealth = (float)targetCombat.stats.currentHealth / targetCombat.stats.maxHealth;
                    targetHealthBar.value = Mathf.Lerp(targetHealthBar.value, targetHealth, Time.deltaTime * barAnimationSpeed);
                    
                    // Update target info
                    PlayerController targetPlayer = currentTarget.GetComponent<PlayerController>();
                    if (targetPlayer != null)
                    {
                        targetNameText.text = targetPlayer.characterData.characterName;
                    }
                    else
                    {
                        targetNameText.text = "Enemy";
                    }
                    
                    targetHealthText.text = $"{targetCombat.stats.currentHealth}/{targetCombat.stats.maxHealth}";
                }
            }
            else
            {
                // Hide target panel
                if (targetPanel != null && targetPanel.activeSelf)
                    targetPanel.SetActive(false);
                
                targetCombat = null;
            }
        }
        
        void UpdateCombatState()
        {
            if (combatIndicator == null) return;
            
            bool inCombat = playerCombat.currentState == CombatState.InCombat;
            combatIndicator.SetActive(inCombat);
            
            if (combatStateText != null)
            {
                switch (playerCombat.currentState)
                {
                    case CombatState.Idle:
                        combatStateText.text = "Peaceful";
                        combatStateBg.color = outOfCombatColor;
                        break;
                    case CombatState.InCombat:
                        combatStateText.text = "In Combat";
                        combatStateBg.color = inCombatColor;
                        break;
                    case CombatState.Casting:
                        combatStateText.text = "Casting";
                        combatStateBg.color = Color.yellow;
                        break;
                    case CombatState.Stunned:
                        combatStateText.text = "Stunned";
                        combatStateBg.color = Color.gray;
                        break;
                    case CombatState.Dead:
                        combatStateText.text = "Dead";
                        combatStateBg.color = Color.black;
                        break;
                }
            }
        }
        
        void UpdateAbilitySlots()
        {
            foreach (AbilitySlot slot in abilitySlots)
            {
                slot.UpdateSlot(playerCombat);
            }
        }
        
        void HandleInput()
        {
            // Handle ability hotkeys
            foreach (AbilitySlot slot in abilitySlots)
            {
                if (slot.hotkey != KeyCode.None && Input.GetKeyDown(slot.hotkey))
                {
                    slot.UseAbility();
                }
            }
            
            // Tab targeting
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                FindNearestTarget();
            }
        }
        
        void FindNearestTarget()
        {
            if (playerCombat == null) return;
            
            Collider[] colliders = Physics.OverlapSphere(playerCombat.transform.position, 15f);
            float nearestDistance = float.MaxValue;
            NetworkIdentity nearestTarget = null;
            
            foreach (Collider col in colliders)
            {
                NetworkIdentity identity = col.GetComponent<NetworkIdentity>();
                if (identity != null && identity != playerCombat.netIdentity)
                {
                    CombatSystem targetCombat = identity.GetComponent<CombatSystem>();
                    if (targetCombat != null && !targetCombat.stats.isDead)
                    {
                        float distance = Vector3.Distance(playerCombat.transform.position, identity.transform.position);
                        if (distance < nearestDistance)
                        {
                            nearestDistance = distance;
                            nearestTarget = identity;
                        }
                    }
                }
            }
            
            if (nearestTarget != null)
            {
                playerCombat.currentTarget = nearestTarget;
            }
        }
        
        void OnCombatStart(NetworkIdentity attacker, NetworkIdentity target)
        {
            if (attacker == playerCombat.netIdentity || target == playerCombat.netIdentity)
            {
                // Combat started involving player
                if (combatIndicator != null)
                    combatIndicator.SetActive(true);
            }
        }
        
        void OnCombatEnd(NetworkIdentity player)
        {
            if (player == playerCombat.netIdentity)
            {
                // Player left combat
                if (combatIndicator != null)
                    combatIndicator.SetActive(false);
            }
        }
        
        void OnDamageReceived(DamageInfo damageInfo)
        {
            if (damageInfo.target == playerCombat.netIdentity)
            {
                // Player took damage - maybe add screen flash or shake
                StartCoroutine(HealthBarFlash());
            }
        }
        
        System.Collections.IEnumerator HealthBarFlash()
        {
            Color originalColor = healthFill.color;
            healthFill.color = Color.white;
            yield return new WaitForSeconds(0.1f);
            healthFill.color = originalColor;
        }
        
        void OnDestroy()
        {
            // Unsubscribe from events
            CombatSystem.OnCombatStart -= OnCombatStart;
            CombatSystem.OnCombatEnd -= OnCombatEnd;
            CombatSystem.OnDamageReceived -= OnDamageReceived;
        }
        
        public void UseAbility(int slotIndex)
        {
            if (slotIndex >= 0 && slotIndex < abilitySlots.Count)
            {
                abilitySlots[slotIndex].UseAbility();
            }
        }
        
        public void SetTarget(NetworkIdentity target)
        {
            if (playerCombat != null)
            {
                playerCombat.currentTarget = target;
            }
        }
    }
    
    [System.Serializable]
    public class AbilitySlot : MonoBehaviour
    {
        [Header("UI Components")]
        public Image abilityIcon;
        public Image cooldownOverlay;
        public TextMeshProUGUI cooldownText;
        public TextMeshProUGUI hotkeyText;
        public Button slotButton;
        
        [Header("Settings")]
        public int slotIndex;
        public KeyCode hotkey;
        public CombatUI combatUI;
        
        private Ability assignedAbility;
        
        void Start()
        {
            if (slotButton != null)
            {
                slotButton.onClick.AddListener(UseAbility);
            }
            
            // Set hotkey text
            if (hotkeyText != null && hotkey != KeyCode.None)
            {
                hotkeyText.text = GetHotkeyString(hotkey);
            }
        }
        
        public void SetAbility(Ability ability)
        {
            assignedAbility = ability;
            
            if (abilityIcon != null)
            {
                if (ability != null && ability.icon != null)
                {
                    abilityIcon.sprite = ability.icon;
                    abilityIcon.color = Color.white;
                }
                else
                {
                    abilityIcon.sprite = null;
                    abilityIcon.color = Color.clear;
                }
            }
        }
        
        public void UpdateSlot(CombatSystem playerCombat)
        {
            if (assignedAbility == null || playerCombat == null) return;
            
            float cooldownRemaining = playerCombat.GetAbilityCooldown(assignedAbility.abilityName);
            bool isOnCooldown = cooldownRemaining > 0f;
            
            // Update cooldown overlay
            if (cooldownOverlay != null)
            {
                if (isOnCooldown)
                {
                    cooldownOverlay.fillAmount = cooldownRemaining / assignedAbility.cooldown;
                    cooldownOverlay.gameObject.SetActive(true);
                }
                else
                {
                    cooldownOverlay.gameObject.SetActive(false);
                }
            }
            
            // Update cooldown text
            if (cooldownText != null)
            {
                if (isOnCooldown)
                {
                    cooldownText.text = Mathf.Ceil(cooldownRemaining).ToString();
                    cooldownText.gameObject.SetActive(true);
                }
                else
                {
                    cooldownText.gameObject.SetActive(false);
                }
            }
            
            // Update button interactability
            if (slotButton != null)
            {
                bool canUse = !isOnCooldown && 
                             playerCombat.stats.currentMana >= assignedAbility.manaCost &&
                             playerCombat.currentState != CombatState.Dead &&
                             playerCombat.currentState != CombatState.Stunned;
                             
                slotButton.interactable = canUse;
            }
        }
        
        public void UseAbility()
        {
            if (assignedAbility == null || combatUI == null || combatUI.playerCombat == null) return;
            
            CombatSystem playerCombat = combatUI.playerCombat;
            
            // Check if ability can be used
            if (!playerCombat.IsAbilityReady(assignedAbility.abilityName)) return;
            if (playerCombat.stats.currentMana < assignedAbility.manaCost) return;
            
            // Determine target and position
            NetworkIdentity target = playerCombat.currentTarget;
            Vector3 targetPosition = Vector3.zero;
            
            if (target != null)
            {
                targetPosition = target.transform.position;
            }
            else if (assignedAbility.abilityType == AbilityType.Movement || 
                     assignedAbility.abilityType == AbilityType.Utility)
            {
                // Use mouse position for ground-targeted abilities
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out RaycastHit hit))
                {
                    targetPosition = hit.point;
                }
            }
            
            // Use the ability
            playerCombat.CmdUseAbility(assignedAbility.abilityName, target, targetPosition);
        }
        
        string GetHotkeyString(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Alpha1: return "1";
                case KeyCode.Alpha2: return "2";
                case KeyCode.Alpha3: return "3";
                case KeyCode.Alpha4: return "4";
                case KeyCode.Alpha5: return "5";
                case KeyCode.Alpha6: return "6";
                case KeyCode.Alpha7: return "7";
                case KeyCode.Alpha8: return "8";
                default: return key.ToString();
            }
        }
    }
}