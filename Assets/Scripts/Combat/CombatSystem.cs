using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Mirror;
using System;

namespace MMORPG.Combat
{
    [System.Serializable]
    public class CombatStats
    {
        public int maxHealth = 100;
        public int currentHealth = 100;
        public int maxMana = 50;
        public int currentMana = 50;
        public int attackPower = 10;
        public int magicPower = 8;
        public int defense = 5;
        public int magicResistance = 3;
        public float attackSpeed = 1.0f;
        public float criticalChance = 0.05f;
        public float criticalMultiplier = 1.5f;
        public float dodgeChance = 0.02f;
        public float blockChance = 0.1f;
        
        public bool isDead => currentHealth <= 0;
        public float healthPercentage => (float)currentHealth / maxHealth;
        public float manaPercentage => (float)currentMana / maxMana;
    }

    [System.Serializable]
    public class DamageInfo
    {
        public int damage;
        public DamageType damageType;
        public bool isCritical;
        public bool isBlocked;
        public bool isDodged;
        public NetworkIdentity attacker;
        public NetworkIdentity target;
        public Vector3 hitPosition;
        public string abilityName;
    }

    public enum DamageType
    {
        Physical,
        Magical,
        True, // Ignores all resistances
        Healing
    }

    public enum CombatState
    {
        Idle,
        InCombat,
        Casting,
        Channeling,
        Stunned,
        Dead
    }

    public class CombatSystem : NetworkBehaviour
    {
        [Header("Combat Stats")]
        [SyncVar] public CombatStats stats = new CombatStats();
        [SyncVar] public CombatState currentState = CombatState.Idle;
        [SyncVar] public float lastCombatTime;
        [SyncVar] public NetworkIdentity currentTarget;
        
        [Header("Combat Settings")]
        public float combatTimeout = 5f; // Seconds out of combat before regen starts
        public float healthRegenRate = 2f; // HP per second
        public float manaRegenRate = 5f; // MP per second
        public float attackRange = 2f;
        public float castRange = 8f;
        
        [Header("Class Abilities")]
        public List<Ability> availableAbilities = new List<Ability>();
        public Dictionary<string, float> abilityCooldowns = new Dictionary<string, float>();
        
        [Header("Combat Effects")]
        public GameObject damageNumberPrefab;
        public GameObject hitEffectPrefab;
        public GameObject criticalHitEffectPrefab;
        public AudioSource combatAudioSource;
        
        // Events
        public static event Action<DamageInfo> OnDamageDealt;
        public static event Action<DamageInfo> OnDamageReceived;
        public static event Action<NetworkIdentity> OnPlayerDeath;
        public static event Action<NetworkIdentity, NetworkIdentity> OnCombatStart;
        public static event Action<NetworkIdentity> OnCombatEnd;
        
        private Coroutine regenCoroutine;
        private PlayerController playerController;
        
        void Start()
        {
            playerController = GetComponent<PlayerController>();
            InitializeClassAbilities();
            
            if (isServer)
            {
                StartCoroutine(CombatUpdateLoop());
            }
        }
        
        void InitializeClassAbilities()
        {
            if (playerController == null) return;
            
            string playerClass = playerController.characterData.characterClass;
            availableAbilities.Clear();
            
            switch (playerClass.ToLower())
            {
                case "warrior":
                    availableAbilities.Add(new SwordStrike());
                    availableAbilities.Add(new ShieldBash());
                    availableAbilities.Add(new BattleRage());
                    availableAbilities.Add(new Whirlwind());
                    break;
                case "mage":
                    availableAbilities.Add(new Fireball());
                    availableAbilities.Add(new Lightning());
                    availableAbilities.Add(new MagicShield());
                    availableAbilities.Add(new Teleport());
                    break;
                case "archer":
                    availableAbilities.Add(new PowerShot());
                    availableAbilities.Add(new MultiShot());
                    availableAbilities.Add(new TrapArrow());
                    availableAbilities.Add(new EagleEye());
                    break;
                case "rogue":
                    availableAbilities.Add(new Backstab());
                    availableAbilities.Add(new PoisonBlade());
                    availableAbilities.Add(new Stealth());
                    availableAbilities.Add(new ShadowStep());
                    break;
            }
        }
        
        IEnumerator CombatUpdateLoop()
        {
            while (true)
            {
                if (isServer)
                {
                    UpdateCombatState();
                    UpdateCooldowns();
                    UpdateRegeneration();
                }
                yield return new WaitForSeconds(0.1f);
            }
        }
        
        void UpdateCombatState()
        {
            bool wasInCombat = currentState == CombatState.InCombat;
            bool isInCombat = Time.time - lastCombatTime < combatTimeout;
            
            if (stats.isDead)
            {
                if (currentState != CombatState.Dead)
                {
                    currentState = CombatState.Dead;
                    OnPlayerDeath?.Invoke(netIdentity);
                }
                return;
            }
            
            if (isInCombat && !wasInCombat)
            {
                currentState = CombatState.InCombat;
                OnCombatStart?.Invoke(netIdentity, currentTarget);
                if (regenCoroutine != null)
                {
                    StopCoroutine(regenCoroutine);
                    regenCoroutine = null;
                }
            }
            else if (!isInCombat && wasInCombat)
            {
                currentState = CombatState.Idle;
                currentTarget = null;
                OnCombatEnd?.Invoke(netIdentity);
                if (regenCoroutine == null)
                {
                    regenCoroutine = StartCoroutine(RegenerateResources());
                }
            }
        }
        
        void UpdateCooldowns()
        {
            var cooldownKeys = new List<string>(abilityCooldowns.Keys);
            foreach (string abilityName in cooldownKeys)
            {
                if (abilityCooldowns[abilityName] > 0)
                {
                    abilityCooldowns[abilityName] -= 0.1f;
                    if (abilityCooldowns[abilityName] <= 0)
                    {
                        abilityCooldowns[abilityName] = 0;
                    }
                }
            }
        }
        
        void UpdateRegeneration()
        {
            // Only regen when out of combat
            if (currentState != CombatState.Idle) return;
            
            if (stats.currentHealth < stats.maxHealth)
            {
                stats.currentHealth = Mathf.Min(stats.maxHealth, 
                    stats.currentHealth + Mathf.RoundToInt(healthRegenRate * 0.1f));
            }
            
            if (stats.currentMana < stats.maxMana)
            {
                stats.currentMana = Mathf.Min(stats.maxMana, 
                    stats.currentMana + Mathf.RoundToInt(manaRegenRate * 0.1f));
            }
        }
        
        IEnumerator RegenerateResources()
        {
            while (currentState == CombatState.Idle && !stats.isDead)
            {
                if (stats.currentHealth < stats.maxHealth)
                {
                    stats.currentHealth = Mathf.Min(stats.maxHealth, 
                        stats.currentHealth + Mathf.RoundToInt(healthRegenRate));
                }
                
                if (stats.currentMana < stats.maxMana)
                {
                    stats.currentMana = Mathf.Min(stats.maxMana, 
                        stats.currentMana + Mathf.RoundToInt(manaRegenRate));
                }
                
                yield return new WaitForSeconds(1f);
            }
        }
        
        [Command]
        public void CmdBasicAttack(NetworkIdentity target)
        {
            if (!CanAttack(target)) return;
            
            StartCoroutine(PerformBasicAttack(target));
        }
        
        [Command]
        public void CmdUseAbility(string abilityName, NetworkIdentity target, Vector3 targetPosition)
        {
            if (!CanUseAbility(abilityName)) return;
            
            Ability ability = availableAbilities.Find(a => a.abilityName == abilityName);
            if (ability != null)
            {
                StartCoroutine(CastAbility(ability, target, targetPosition));
            }
        }
        
        bool CanAttack(NetworkIdentity target)
        {
            if (currentState == CombatState.Dead || currentState == CombatState.Stunned) return false;
            if (target == null || target == netIdentity) return false;
            
            float distance = Vector3.Distance(transform.position, target.transform.position);
            return distance <= attackRange;
        }
        
        bool CanUseAbility(string abilityName)
        {
            if (currentState == CombatState.Dead || currentState == CombatState.Stunned) return false;
            
            Ability ability = availableAbilities.Find(a => a.abilityName == abilityName);
            if (ability == null) return false;
            
            // Check cooldown
            if (abilityCooldowns.ContainsKey(abilityName) && abilityCooldowns[abilityName] > 0)
                return false;
            
            // Check mana cost
            if (stats.currentMana < ability.manaCost) return false;
            
            return true;
        }
        
        IEnumerator PerformBasicAttack(NetworkIdentity target)
        {
            currentState = CombatState.Casting;
            
            // Animation delay
            yield return new WaitForSeconds(0.5f / stats.attackSpeed);
            
            if (target != null)
            {
                int damage = CalculateDamage(stats.attackPower, DamageType.Physical, target);
                ApplyDamage(target, damage, DamageType.Physical, "Basic Attack");
            }
            
            currentState = CombatState.InCombat;
            lastCombatTime = Time.time;
        }
        
        IEnumerator CastAbility(Ability ability, NetworkIdentity target, Vector3 targetPosition)
        {
            currentState = CombatState.Casting;
            
            // Consume mana
            stats.currentMana -= ability.manaCost;
            
            // Set cooldown
            abilityCooldowns[ability.abilityName] = ability.cooldown;
            
            // Cast time
            yield return new WaitForSeconds(ability.castTime);
            
            // Execute ability
            ability.Execute(this, target, targetPosition);
            
            currentState = CombatState.InCombat;
            lastCombatTime = Time.time;
        }
        
        public void ApplyDamage(NetworkIdentity target, int baseDamage, DamageType damageType, string abilityName)
        {
            if (target == null) return;
            
            CombatSystem targetCombat = target.GetComponent<CombatSystem>();
            if (targetCombat == null) return;
            
            DamageInfo damageInfo = new DamageInfo
            {
                damage = baseDamage,
                damageType = damageType,
                attacker = netIdentity,
                target = target,
                hitPosition = target.transform.position,
                abilityName = abilityName
            };
            
            // Calculate final damage with resistances, crits, etc.
            ProcessDamageCalculation(damageInfo, targetCombat.stats);
            
            // Apply damage on server
            targetCombat.TakeDamage(damageInfo);
            
            // Update combat states
            lastCombatTime = Time.time;
            targetCombat.lastCombatTime = Time.time;
            currentTarget = target;
            targetCombat.currentTarget = netIdentity;
            
            // Trigger events
            OnDamageDealt?.Invoke(damageInfo);
        }
        
        void ProcessDamageCalculation(DamageInfo damageInfo, CombatStats targetStats)
        {
            // Check for dodge
            if (UnityEngine.Random.value < targetStats.dodgeChance)
            {
                damageInfo.isDodged = true;
                damageInfo.damage = 0;
                return;
            }
            
            // Check for block
            if (UnityEngine.Random.value < targetStats.blockChance)
            {
                damageInfo.isBlocked = true;
                damageInfo.damage = Mathf.RoundToInt(damageInfo.damage * 0.5f);
            }
            
            // Apply resistances
            if (damageInfo.damageType == DamageType.Physical)
            {
                damageInfo.damage = Mathf.Max(1, damageInfo.damage - targetStats.defense);
            }
            else if (damageInfo.damageType == DamageType.Magical)
            {
                damageInfo.damage = Mathf.Max(1, damageInfo.damage - targetStats.magicResistance);
            }
            
            // Check for critical hit
            if (UnityEngine.Random.value < stats.criticalChance && !damageInfo.isBlocked)
            {
                damageInfo.isCritical = true;
                damageInfo.damage = Mathf.RoundToInt(damageInfo.damage * stats.criticalMultiplier);
            }
        }
        
        int CalculateDamage(int basePower, DamageType damageType, NetworkIdentity target)
        {
            int damage = basePower;
            
            // Add some randomness (±10%)
            float randomFactor = UnityEngine.Random.Range(0.9f, 1.1f);
            damage = Mathf.RoundToInt(damage * randomFactor);
            
            return damage;
        }
        
        [Server]
        public void TakeDamage(DamageInfo damageInfo)
        {
            if (stats.isDead) return;
            
            if (damageInfo.damageType == DamageType.Healing)
            {
                stats.currentHealth = Mathf.Min(stats.maxHealth, stats.currentHealth + damageInfo.damage);
            }
            else
            {
                stats.currentHealth = Mathf.Max(0, stats.currentHealth - damageInfo.damage);
            }
            
            // Show damage on all clients
            RpcShowDamage(damageInfo);
            
            // Trigger events
            OnDamageReceived?.Invoke(damageInfo);
            
            // Check for death
            if (stats.currentHealth <= 0)
            {
                HandleDeath();
            }
        }
        
        [ClientRpc]
        void RpcShowDamage(DamageInfo damageInfo)
        {
            if (damageNumberPrefab != null)
            {
                GameObject damageNumber = Instantiate(damageNumberPrefab, damageInfo.hitPosition, Quaternion.identity);
                DamageNumber damageNumberScript = damageNumber.GetComponent<DamageNumber>();
                if (damageNumberScript != null)
                {
                    damageNumberScript.ShowDamage(damageInfo);
                }
            }
            
            // Show hit effects
            GameObject effectPrefab = damageInfo.isCritical ? criticalHitEffectPrefab : hitEffectPrefab;
            if (effectPrefab != null)
            {
                Instantiate(effectPrefab, damageInfo.hitPosition, Quaternion.identity);
            }
        }
        
        [Server]
        void HandleDeath()
        {
            currentState = CombatState.Dead;
            currentTarget = null;
            
            // Clear all cooldowns
            abilityCooldowns.Clear();
            
            // Trigger death event
            OnPlayerDeath?.Invoke(netIdentity);
            
            // Respawn after delay
            StartCoroutine(RespawnAfterDelay(10f));
        }
        
        IEnumerator RespawnAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            Respawn();
        }
        
        [Server]
        public void Respawn()
        {
            stats.currentHealth = stats.maxHealth;
            stats.currentMana = stats.maxMana;
            currentState = CombatState.Idle;
            
            // Move to spawn point
            Vector3 spawnPoint = playerController.GetRespawnPoint();
            transform.position = spawnPoint;
            
            RpcOnRespawn();
        }
        
        [ClientRpc]
        void RpcOnRespawn()
        {
            // Play respawn effects
            if (hitEffectPrefab != null)
            {
                Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
            }
        }
        
        public float GetAbilityCooldown(string abilityName)
        {
            return abilityCooldowns.ContainsKey(abilityName) ? abilityCooldowns[abilityName] : 0f;
        }
        
        public bool IsAbilityReady(string abilityName)
        {
            return GetAbilityCooldown(abilityName) <= 0f;
        }
    }
}