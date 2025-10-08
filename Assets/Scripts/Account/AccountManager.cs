using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace MMORPG.Account
{
    [System.Serializable]
    public class UserAccount
    {
        public string username;
        public string email;
        public string passwordHash;
        public string salt;
        public DateTime creationDate;
        public DateTime lastLoginDate;
        public bool isActive;
        public int totalPlayTime; // in seconds
        public List<CharacterData> characters;
        
        public UserAccount()
        {
            characters = new List<CharacterData>();
            creationDate = DateTime.Now;
            isActive = true;
        }
    }
    
    [System.Serializable]
    public class CharacterData
    {
        public string characterName;
        public int characterLevel;
        public string characterClass;
        public Vector3 lastPosition;
        public string lastWorld;
        public DateTime creationDate;
        public Player.PlayerStats stats;
        
        public CharacterData()
        {
            stats = new Player.PlayerStats();
            creationDate = DateTime.Now;
        }
    }
    
    [System.Serializable]
    public class AccountDatabase
    {
        public List<UserAccount> accounts;
        public DateTime lastSaveTime;
        
        public AccountDatabase()
        {
            accounts = new List<UserAccount>();
            lastSaveTime = DateTime.Now;
        }
    }
    
    public enum LoginResult
    {
        Success,
        InvalidCredentials,
        AccountNotFound,
        AccountInactive,
        AlreadyLoggedIn,
        NetworkError
    }
    
    public enum RegistrationResult
    {
        Success,
        UsernameExists,
        EmailExists,
        InvalidUsername,
        InvalidEmail,
        InvalidPassword,
        NetworkError
    }
    
    public class AccountManager : MonoBehaviour
    {
        public static AccountManager Instance { get; private set; }
        
        [Header("Account Settings")]
        public int minUsernameLength = 3;
        public int maxUsernameLength = 12;
        public int minPasswordLength = 6;
        public bool requireEmailVerification = false;
        
        [Header("Security Settings")]
        public int saltLength = 32;
        public int maxLoginAttempts = 5;
        public float loginCooldownTime = 300f; // 5 minutes
        
        private AccountDatabase accountDatabase;
        private string accountDataPath;
        private UserAccount currentUser;
        private Dictionary<string, int> loginAttempts = new Dictionary<string, int>();
        private Dictionary<string, DateTime> loginCooldowns = new Dictionary<string, DateTime>();
        
        // Events
        public event Action<UserAccount> OnLoginSuccess;
        public event Action<LoginResult> OnLoginFailed;
        public event Action<RegistrationResult> OnRegistrationComplete;
        public event Action OnLogout;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeAccountSystem();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void InitializeAccountSystem()
        {
            accountDataPath = System.IO.Path.Combine(Application.persistentDataPath, "accounts.json");
            LoadAccountDatabase();
            Debug.Log("Account system initialized");
        }
        
        #region Database Management
        
        private void LoadAccountDatabase()
        {
            try
            {
                if (System.IO.File.Exists(accountDataPath))
                {
                    string jsonData = System.IO.File.ReadAllText(accountDataPath);
                    accountDatabase = JsonUtility.FromJson<AccountDatabase>(jsonData);
                    Debug.Log($"Loaded {accountDatabase.accounts.Count} accounts from database");
                }
                else
                {
                    accountDatabase = new AccountDatabase();
                    Debug.Log("Created new account database");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to load account database: {e.Message}");
                accountDatabase = new AccountDatabase();
            }
        }
        
        private void SaveAccountDatabase()
        {
            try
            {
                accountDatabase.lastSaveTime = DateTime.Now;
                string jsonData = JsonUtility.ToJson(accountDatabase, true);
                System.IO.File.WriteAllText(accountDataPath, jsonData);
                Debug.Log("Account database saved successfully");
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to save account database: {e.Message}");
            }
        }
        
        #endregion
        
        #region Registration
        
        public void RegisterAccount(string username, string email, string password, Action<RegistrationResult> callback = null)
        {
            RegistrationResult result = ValidateRegistration(username, email, password);
            
            if (result == RegistrationResult.Success)
            {
                // Create new account
                UserAccount newAccount = new UserAccount
                {
                    username = username,
                    email = email.ToLower()
                };
                
                // Hash password with salt
                string salt = GenerateSalt();
                newAccount.salt = salt;
                newAccount.passwordHash = HashPassword(password, salt);
                
                // Add to database
                accountDatabase.accounts.Add(newAccount);
                SaveAccountDatabase();
                
                Debug.Log($"Account created successfully for {username}");
            }
            
            callback?.Invoke(result);
            OnRegistrationComplete?.Invoke(result);
        }
        
        private RegistrationResult ValidateRegistration(string username, string email, string password)
        {
            // Validate username
            if (string.IsNullOrEmpty(username) || username.Length < minUsernameLength || username.Length > maxUsernameLength)
            {
                return RegistrationResult.InvalidUsername;
            }
            
            // Check if username contains only valid characters
            if (!System.Text.RegularExpressions.Regex.IsMatch(username, @"^[a-zA-Z0-9_]+$"))
            {
                return RegistrationResult.InvalidUsername;
            }
            
            // Check if username already exists
            if (GetAccountByUsername(username) != null)
            {
                return RegistrationResult.UsernameExists;
            }
            
            // Validate email
            if (string.IsNullOrEmpty(email) || !IsValidEmail(email))
            {
                return RegistrationResult.InvalidEmail;
            }
            
            // Check if email already exists
            if (GetAccountByEmail(email) != null)
            {
                return RegistrationResult.EmailExists;
            }
            
            // Validate password
            if (string.IsNullOrEmpty(password) || password.Length < minPasswordLength)
            {
                return RegistrationResult.InvalidPassword;
            }
            
            return RegistrationResult.Success;
        }
        
        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
        
        #endregion
        
        #region Login/Logout
        
        public void LoginAccount(string username, string password, Action<LoginResult> callback = null)
        {
            LoginResult result = AttemptLogin(username, password);
            
            if (result == LoginResult.Success)
            {
                currentUser = GetAccountByUsername(username);
                currentUser.lastLoginDate = DateTime.Now;
                SaveAccountDatabase();
                
                // Clear login attempts
                if (loginAttempts.ContainsKey(username))
                {
                    loginAttempts.Remove(username);
                }
                if (loginCooldowns.ContainsKey(username))
                {
                    loginCooldowns.Remove(username);
                }
                
                Debug.Log($"User {username} logged in successfully");
                OnLoginSuccess?.Invoke(currentUser);
            }
            else
            {
                // Track failed login attempts
                if (!loginAttempts.ContainsKey(username))
                {
                    loginAttempts[username] = 0;
                }
                loginAttempts[username]++;
                
                if (loginAttempts[username] >= maxLoginAttempts)
                {
                    loginCooldowns[username] = DateTime.Now.AddSeconds(loginCooldownTime);
                    Debug.LogWarning($"Account {username} locked due to too many failed attempts");
                }
                
                OnLoginFailed?.Invoke(result);
            }
            
            callback?.Invoke(result);
        }
        
        private LoginResult AttemptLogin(string username, string password)
        {
            // Check cooldown
            if (loginCooldowns.ContainsKey(username) && DateTime.Now < loginCooldowns[username])
            {
                return LoginResult.NetworkError; // Use as cooldown indicator
            }
            
            // Find account
            UserAccount account = GetAccountByUsername(username);
            if (account == null)
            {
                return LoginResult.AccountNotFound;
            }
            
            // Check if account is active
            if (!account.isActive)
            {
                return LoginResult.AccountInactive;
            }
            
            // Verify password
            string hashedPassword = HashPassword(password, account.salt);
            if (hashedPassword != account.passwordHash)
            {
                return LoginResult.InvalidCredentials;
            }
            
            return LoginResult.Success;
        }
        
        public void LogoutAccount()
        {
            if (currentUser != null)
            {
                Debug.Log($"User {currentUser.username} logged out");
                currentUser = null;
                OnLogout?.Invoke();
            }
        }
        
        #endregion
        
        #region Character Management
        
        public void CreateCharacter(string characterName, string characterClass, Action<bool> callback = null)
        {
            if (currentUser == null)
            {
                callback?.Invoke(false);
                return;
            }
            
            // Check if character name already exists
            foreach (var character in currentUser.characters)
            {
                if (character.characterName.Equals(characterName, StringComparison.OrdinalIgnoreCase))
                {
                    callback?.Invoke(false);
                    return;
                }
            }
            
            // Create new character
            CharacterData newCharacter = new CharacterData
            {
                characterName = characterName,
                characterClass = characterClass,
                characterLevel = 1,
                lastWorld = "Tutorial",
                lastPosition = Vector3.zero
            };
            
            currentUser.characters.Add(newCharacter);
            SaveAccountDatabase();
            
            Debug.Log($"Character {characterName} created for user {currentUser.username}");
            callback?.Invoke(true);
        }
        
        public void DeleteCharacter(string characterName, Action<bool> callback = null)
        {
            if (currentUser == null)
            {
                callback?.Invoke(false);
                return;
            }
            
            for (int i = 0; i < currentUser.characters.Count; i++)
            {
                if (currentUser.characters[i].characterName.Equals(characterName, StringComparison.OrdinalIgnoreCase))
                {
                    currentUser.characters.RemoveAt(i);
                    SaveAccountDatabase();
                    Debug.Log($"Character {characterName} deleted");
                    callback?.Invoke(true);
                    return;
                }
            }
            
            callback?.Invoke(false);
        }
        
        #endregion
        
        #region Utility Methods
        
        private UserAccount GetAccountByUsername(string username)
        {
            foreach (var account in accountDatabase.accounts)
            {
                if (account.username.Equals(username, StringComparison.OrdinalIgnoreCase))
                {
                    return account;
                }
            }
            return null;
        }
        
        private UserAccount GetAccountByEmail(string email)
        {
            email = email.ToLower();
            foreach (var account in accountDatabase.accounts)
            {
                if (account.email.Equals(email, StringComparison.OrdinalIgnoreCase))
                {
                    return account;
                }
            }
            return null;
        }
        
        private string GenerateSalt()
        {
            byte[] saltBytes = new byte[saltLength];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            return Convert.ToBase64String(saltBytes);
        }
        
        private string HashPassword(string password, string salt)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] saltedPassword = Encoding.UTF8.GetBytes(password + salt);
                byte[] hashedBytes = sha256.ComputeHash(saltedPassword);
                return Convert.ToBase64String(hashedBytes);
            }
        }
        
        #endregion
        
        #region Public Accessors
        
        public UserAccount GetCurrentUser()
        {
            return currentUser;
        }
        
        public bool IsLoggedIn()
        {
            return currentUser != null;
        }
        
        public List<CharacterData> GetUserCharacters()
        {
            return currentUser?.characters ?? new List<CharacterData>();
        }
        
        public int GetTotalAccounts()
        {
            return accountDatabase.accounts.Count;
        }
        
        #endregion
        
        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveAccountDatabase();
        }
        
        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) SaveAccountDatabase();
        }
        
        private void OnDestroy()
        {
            SaveAccountDatabase();
        }
    }
}