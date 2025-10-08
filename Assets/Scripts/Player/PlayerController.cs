using UnityEngine;
using Mirror;
using MMORPG.Networking;

namespace MMORPG.Player
{
    [System.Serializable]
    public class PlayerStats
    {
        public int level = 1;
        public int health = 100;
        public int maxHealth = 100;
        public int mana = 50;
        public int maxMana = 50;
        public int experience = 0;
        public int experienceToNextLevel = 100;
        
        public int strength = 10;
        public int intelligence = 10;
        public int agility = 10;
        public int vitality = 10;
    }
    
    [System.Serializable]
    public class PlayerMovementData
    {
        public Vector3 position;
        public Vector3 rotation;
        public Vector3 velocity;
        public bool isGrounded;
        public float timestamp;
        
        public PlayerMovementData(Vector3 pos, Vector3 rot, Vector3 vel, bool grounded)
        {
            position = pos;
            rotation = rot;
            velocity = vel;
            isGrounded = grounded;
            timestamp = Time.time;
        }
    }
    
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(Animator))]
    public class PlayerController : NetworkBehaviour
    {
        [Header("Player Info")]
        [SyncVar] public int playerId = -1;
        [SyncVar] public string playerName = "Player";
        
        [Header("Movement Settings")]
        public float walkSpeed = 5f;
        public float runSpeed = 8f;
        public float jumpHeight = 2f;
        public float gravity = -9.81f;
        public float rotationSpeed = 10f;
        
        [Header("Combat Settings")]
        public float attackRange = 2f;
        public float attackCooldown = 1f;
        
        // Components
        private CharacterController characterController;
        private Animator animator;
        private Camera playerCamera;
        
        // Movement
        private Vector3 velocity;
        private bool isGrounded;
        private bool isRunning;
        private float lastAttackTime;
        
        // Input
        private Vector2 moveInput;
        private Vector2 lookInput;
        private bool jumpInput;
        private bool attackInput;
        private bool runInput;
        
        // Player Stats (synchronized across network)
        [SyncVar] public PlayerStats stats = new PlayerStats();
        
        // Network sync
        private float lastNetworkUpdate;
        private float networkUpdateRate = 20f; // 20 updates per second
        
        // Synchronized position for smooth movement
        [SyncVar] private Vector3 networkPosition;
        [SyncVar] private Quaternion networkRotation;
        
        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            animator = GetComponent<Animator>();
            
            // Get camera for local player
            if (isLocalPlayer)
            {
                playerCamera = Camera.main;
                if (playerCamera == null)
                {
                    playerCamera = FindObjectOfType<Camera>();
                }
            }
        }
        
        private void Start()
        {
            // Register player with GameManager
            if (GameManagement.GameManager.Instance != null)
            {
                GameManagement.GameManager.Instance.RegisterPlayer(playerId, gameObject);
            }
            
            // Initialize player stats
            InitializePlayer();
        }
        
        private void Update()
        {
            if (isLocalPlayer)
            {
                HandleInput();
                HandleMovement();
                HandleCamera();
                HandleCombat();
                
                // Network updates
                if (Time.time - lastNetworkUpdate >= 1f / networkUpdateRate)
                {
                    CmdSendMovementUpdate(transform.position, transform.rotation);
                    lastNetworkUpdate = Time.time;
                }
            }
            else
            {
                // Smooth interpolation for remote players
                InterpolateMovement();
            }
            
            UpdateAnimations();
        }
        
        private void InitializePlayer()
        {
            // Set initial health and mana
            stats.health = stats.maxHealth;
            stats.mana = stats.maxMana;
            
            // Set player name above head (you would typically create UI for this)
            gameObject.name = $"Player_{playerId}_{playerName}";
            
            Debug.Log($"Player {playerName} (ID: {playerId}) initialized");
        }
        
        private void HandleInput()
        {
            // Movement input
            moveInput.x = Input.GetAxis("Horizontal");
            moveInput.y = Input.GetAxis("Vertical");
            
            // Look input (for camera)
            lookInput.x = Input.GetAxis("Mouse X");
            lookInput.y = Input.GetAxis("Mouse Y");
            
            // Action inputs
            jumpInput = Input.GetButtonDown("Jump");
            attackInput = Input.GetMouseButtonDown(0); // Left click
            runInput = Input.GetKey(KeyCode.LeftShift);
        }
        
        private void HandleMovement()
        {
            // Check if grounded
            isGrounded = characterController.isGrounded;
            
            if (isGrounded && velocity.y < 0)
            {
                velocity.y = -2f; // Small downward force to keep grounded
            }
            
            // Calculate movement direction
            Vector3 moveDirection = transform.right * moveInput.x + transform.forward * moveInput.y;
            moveDirection.Normalize();
            
            // Determine movement speed
            isRunning = runInput && moveInput.magnitude > 0.1f;
            float currentSpeed = isRunning ? runSpeed : walkSpeed;
            
            // Apply movement
            if (moveDirection.magnitude > 0.1f)
            {
                characterController.Move(moveDirection * currentSpeed * Time.deltaTime);
                
                // Rotate player to face movement direction
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }
            
            // Handle jumping
            if (jumpInput && isGrounded)
            {
                velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            
            // Apply gravity
            velocity.y += gravity * Time.deltaTime;
            characterController.Move(velocity * Time.deltaTime);
        }
        
        private void HandleCamera()
        {
            if (playerCamera != null)
            {
                // Simple third-person camera follow
                Vector3 desiredPosition = transform.position - transform.forward * 5f + Vector3.up * 2f;
                playerCamera.transform.position = Vector3.Lerp(playerCamera.transform.position, desiredPosition, Time.deltaTime * 5f);
                playerCamera.transform.LookAt(transform.position + Vector3.up * 1.5f);
            }
        }
        
        private void HandleCombat()
        {
            if (attackInput && Time.time - lastAttackTime >= attackCooldown)
            {
                PerformAttack();
                lastAttackTime = Time.time;
            }
        }
        
        private void PerformAttack()
        {
            if (!isLocalPlayer) return;
            
            // Send attack command to server
            CmdPerformAttack();
        }
        
        [Command]
        private void CmdPerformAttack()
        {
            Debug.Log($"{playerName} performs attack!");
            
            // Trigger attack animation on all clients
            RpcTriggerAttackAnimation();
            
            // Detect enemies in range (server authoritative)
            Collider[] hitColliders = Physics.OverlapSphere(transform.position + transform.forward * attackRange, 1f);
            foreach (var hitCollider in hitColliders)
            {
                if (hitCollider.gameObject != gameObject && hitCollider.CompareTag("Player"))
                {
                    // Deal damage to other player
                    PlayerController otherPlayer = hitCollider.GetComponent<PlayerController>();
                    if (otherPlayer != null)
                    {
                        otherPlayer.CmdTakeDamage(10); // Base damage
                    }
                }
            }
        }
        
        [ClientRpc]
        private void RpcTriggerAttackAnimation()
        {
            // Trigger attack animation on all clients
            if (animator != null)
            {
                animator.SetTrigger("Attack");
            }
        }
        
        [Command]
        public void CmdTakeDamage(int damage)
        {
            // Server processes damage
            stats.health -= damage;
            stats.health = Mathf.Max(0, stats.health);
            
            Debug.Log($"{playerName} takes {damage} damage. Health: {stats.health}/{stats.maxHealth}");
            
            // Update all clients
            RpcUpdateHealth(stats.health);
            
            if (stats.health <= 0)
            {
                CmdDie();
            }
        }
        
        [ClientRpc]
        private void RpcUpdateHealth(int newHealth)
        {
            stats.health = newHealth;
        }
        
        public void Heal(int amount)
        {
            stats.health += amount;
            stats.health = Mathf.Min(stats.maxHealth, stats.health);
            
            Debug.Log($"{playerName} heals for {amount}. Health: {stats.health}/{stats.maxHealth}");
        }
        
        public void GainExperience(int amount)
        {
            stats.experience += amount;
            
            while (stats.experience >= stats.experienceToNextLevel)
            {
                LevelUp();
            }
        }
        
        private void LevelUp()
        {
            stats.experience -= stats.experienceToNextLevel;
            stats.level++;
            stats.experienceToNextLevel = Mathf.RoundToInt(stats.experienceToNextLevel * 1.2f);
            
            // Increase stats
            stats.maxHealth += 10;
            stats.maxMana += 5;
            stats.strength += 2;
            stats.intelligence += 2;
            stats.agility += 2;
            stats.vitality += 2;
            
            // Restore health and mana
            stats.health = stats.maxHealth;
            stats.mana = stats.maxMana;
            
            Debug.Log($"{playerName} leveled up to level {stats.level}!");
        }
        
        [Command]
        private void CmdDie()
        {
            Debug.Log($"{playerName} has died!");
            
            // Trigger death animation on all clients
            RpcTriggerDeathAnimation();
            
            // Respawn after delay (server controlled)
            Invoke(nameof(ServerRespawn), 5f);
        }
        
        [ClientRpc]
        private void RpcTriggerDeathAnimation()
        {
            // Trigger death animation
            if (animator != null)
            {
                animator.SetTrigger("Die");
            }
        }
        
        [Server]
        private void ServerRespawn()
        {
            // Reset position to spawn point
            if (GameManagement.GameManager.Instance != null)
            {
                transform.position = GameManagement.GameManager.Instance.worldSpawnPoint;
                networkPosition = transform.position;
            }
            
            // Restore health
            stats.health = stats.maxHealth;
            stats.mana = stats.maxMana;
            
            // Update all clients
            RpcRespawn();
            
            Debug.Log($"{playerName} has respawned!");
        }
        
        [ClientRpc]
        private void RpcRespawn()
        {
            // Reset any client-side death effects
            Debug.Log($"{playerName} has respawned!");
        }
        
        private void UpdateAnimations()
        {
            if (animator != null)
            {
                // Movement animations
                float speed = characterController.velocity.magnitude;
                animator.SetFloat("Speed", speed);
                animator.SetBool("IsRunning", isRunning);
                animator.SetBool("IsGrounded", isGrounded);
                animator.SetFloat("VerticalVelocity", velocity.y);
            }
        }
        
        [Command]
        private void CmdSendMovementUpdate(Vector3 position, Quaternion rotation)
        {
            networkPosition = position;
            networkRotation = rotation;
        }
        
        private void InterpolateMovement()
        {
            // Smoothly interpolate to network position for remote players
            if (Vector3.Distance(transform.position, networkPosition) > 0.1f)
            {
                transform.position = Vector3.Lerp(transform.position, networkPosition, Time.deltaTime * 10f);
            }
            
            if (Quaternion.Angle(transform.rotation, networkRotation) > 1f)
            {
                transform.rotation = Quaternion.Lerp(transform.rotation, networkRotation, Time.deltaTime * 10f);
            }
        }
        
        public void ProcessNetworkAction(string actionData)
        {
            // Process network actions received from other systems
            switch (actionData)
            {
                case "attack":
                    RpcTriggerAttackAnimation();
                    break;
                default:
                    Debug.LogWarning($"Unknown network action: {actionData}");
                    break;
            }
        }
        
        public override void OnStartLocalPlayer()
        {
            base.OnStartLocalPlayer();
            
            // Set up local player
            Debug.Log("Local player started");
            
            // Enable camera for local player
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
                if (playerCamera == null)
                {
                    playerCamera = FindObjectOfType<Camera>();
                }
            }
            
            // Load player data from database
            if (Database.DatabaseManager.Instance != null)
            {
                var playerData = Database.DatabaseManager.Instance.LoadPlayerData(playerName);
                if (playerData != null)
                {
                    Database.DatabaseManager.Instance.ApplyPlayerData(this, playerData);
                }
            }
        }
        
        public override void OnStartClient()
        {
            base.OnStartClient();
            
            // Register player with GameManager
            if (GameManagement.GameManager.Instance != null)
            {
                GameManagement.GameManager.Instance.RegisterPlayer(playerId, gameObject);
            }
        }
        
        public override void OnStopClient()
        {
            base.OnStopClient();
            
            // Save player data if this was the local player
            if (isLocalPlayer && Database.DatabaseManager.Instance != null)
            {
                Database.DatabaseManager.Instance.UpdatePlayerData(this);
            }
            
            // Unregister player
            if (GameManagement.GameManager.Instance != null)
            {
                GameManagement.GameManager.Instance.UnregisterPlayer(playerId);
            }
        }
        
        // Helper methods for UI and other systems
        public float GetHealthPercentage()
        {
            return (float)stats.health / stats.maxHealth;
        }
        
        public float GetManaPercentage()
        {
            return (float)stats.mana / stats.maxMana;
        }
        
        public float GetExperiencePercentage()
        {
            return (float)stats.experience / stats.experienceToNextLevel;
        }
    }
}