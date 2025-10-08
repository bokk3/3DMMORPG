using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace MMORPG.Account
{
    public static class SecurityUtils
    {
        private const int SaltSize = 32;
        private const int HashSize = 64;
        private const int Iterations = 100000; // PBKDF2 iterations
        
        /// <summary>
        /// Creates a secure password hash using PBKDF2
        /// </summary>
        public static string CreatePasswordHash(string password, out string salt)
        {
            // Generate random salt
            byte[] saltBytes = new byte[SaltSize];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(saltBytes);
            }
            salt = Convert.ToBase64String(saltBytes);
            
            // Create hash
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, saltBytes, Iterations, HashAlgorithmName.SHA256))
            {
                byte[] hashBytes = pbkdf2.GetBytes(HashSize);
                return Convert.ToBase64String(hashBytes);
            }
        }
        
        /// <summary>
        /// Verifies a password against a hash
        /// </summary>
        public static bool VerifyPassword(string password, string hash, string salt)
        {
            try
            {
                byte[] saltBytes = Convert.FromBase64String(salt);
                using (var pbkdf2 = new Rfc2898DeriveBytes(password, saltBytes, Iterations, HashAlgorithmName.SHA256))
                {
                    byte[] hashBytes = pbkdf2.GetBytes(HashSize);
                    string computedHash = Convert.ToBase64String(hashBytes);
                    return computedHash == hash;
                }
            }
            catch
            {
                return false;
            }
        }
        
        /// <summary>
        /// Generates a secure session token
        /// </summary>
        public static string GenerateSessionToken()
        {
            byte[] tokenBytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(tokenBytes);
            }
            return Convert.ToBase64String(tokenBytes);
        }
        
        /// <summary>
        /// Validates username format
        /// </summary>
        public static bool IsValidUsername(string username)
        {
            if (string.IsNullOrEmpty(username) || username.Length < 3 || username.Length > 16)
                return false;
            
            // Only allow alphanumeric characters and underscores
            foreach (char c in username)
            {
                if (!char.IsLetterOrDigit(c) && c != '_')
                    return false;
            }
            
            // Must start with a letter
            return char.IsLetter(username[0]);
        }
        
        /// <summary>
        /// Validates password strength
        /// </summary>
        public static PasswordStrength GetPasswordStrength(string password)
        {
            if (string.IsNullOrEmpty(password))
                return PasswordStrength.VeryWeak;
            
            int score = 0;
            
            // Length check
            if (password.Length >= 8) score++;
            if (password.Length >= 12) score++;
            
            // Character variety
            bool hasLower = false, hasUpper = false, hasDigit = false, hasSpecial = false;
            
            foreach (char c in password)
            {
                if (char.IsLower(c)) hasLower = true;
                else if (char.IsUpper(c)) hasUpper = true;
                else if (char.IsDigit(c)) hasDigit = true;
                else hasSpecial = true;
            }
            
            if (hasLower) score++;
            if (hasUpper) score++;
            if (hasDigit) score++;
            if (hasSpecial) score++;
            
            // Check for common patterns
            if (!ContainsCommonPatterns(password)) score++;
            
            return (PasswordStrength)Mathf.Clamp(score, 0, 5);
        }
        
        private static bool ContainsCommonPatterns(string password)
        {
            string lower = password.ToLower();
            string[] commonPatterns = { "123", "abc", "password", "qwerty", "admin" };
            
            foreach (string pattern in commonPatterns)
            {
                if (lower.Contains(pattern))
                    return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// Validates email format
        /// </summary>
        public static bool IsValidEmail(string email)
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
    }
    
    public enum PasswordStrength
    {
        VeryWeak = 0,
        Weak = 1,
        Fair = 2,
        Good = 3,
        Strong = 4,
        VeryStrong = 5
    }
    
    [System.Serializable]
    public class LoginSession
    {
        public string sessionToken;
        public string username;
        public DateTime creationTime;
        public DateTime lastActivity;
        public string ipAddress;
        public bool isActive;
        
        public LoginSession(string username, string ipAddress)
        {
            this.sessionToken = SecurityUtils.GenerateSessionToken();
            this.username = username;
            this.ipAddress = ipAddress;
            this.creationTime = DateTime.Now;
            this.lastActivity = DateTime.Now;
            this.isActive = true;
        }
        
        public bool IsExpired(int maxInactiveMinutes = 30)
        {
            return DateTime.Now.Subtract(lastActivity).TotalMinutes > maxInactiveMinutes;
        }
        
        public void UpdateActivity()
        {
            lastActivity = DateTime.Now;
        }
    }
    
    public class AuthenticationManager : MonoBehaviour
    {
        public static AuthenticationManager Instance { get; private set; }
        
        [Header("Security Settings")]
        public int maxLoginAttempts = 5;
        public int lockoutDurationMinutes = 15;
        public int sessionTimeoutMinutes = 30;
        public bool requireEmailVerification = false;
        public bool enableTwoFactorAuth = false;
        
        [Header("Password Policy")]
        public int minPasswordLength = 8;
        public bool requireUppercase = true;
        public bool requireLowercase = true;
        public bool requireNumbers = true;
        public bool requireSpecialChars = false;
        
        private Dictionary<string, int> loginAttempts = new Dictionary<string, int>();
        private Dictionary<string, DateTime> lockoutTimes = new Dictionary<string, DateTime>();
        private Dictionary<string, LoginSession> activeSessions = new Dictionary<string, LoginSession>();
        
        // Events
        public event Action<string> OnSecurityAlert;
        public event Action<string, string> OnSuspiciousActivity;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Update()
        {
            CleanupExpiredSessions();
        }
        
        #region Authentication
        
        public LoginResult AuthenticateUser(string username, string password, string ipAddress = "127.0.0.1")
        {
            // Check if account is locked out
            if (IsAccountLockedOut(username))
            {
                OnSecurityAlert?.Invoke($"Login attempt on locked account: {username}");
                return LoginResult.NetworkError; // Using as lockout indicator
            }
            
            // Get account from AccountManager
            if (AccountManager.Instance == null)
                return LoginResult.NetworkError;
            
            // Try to find account
            var account = GetAccountByUsername(username);
            if (account == null)
            {
                RecordFailedLogin(username);
                return LoginResult.AccountNotFound;
            }
            
            // Verify password
            if (!SecurityUtils.VerifyPassword(password, account.passwordHash, account.salt))
            {
                RecordFailedLogin(username);
                OnSuspiciousActivity?.Invoke(username, $"Failed login from IP: {ipAddress}");
                return LoginResult.InvalidCredentials;
            }
            
            // Check if account is active
            if (!account.isActive)
            {
                return LoginResult.AccountInactive;
            }
            
            // Check if already logged in
            if (IsUserLoggedIn(username))
            {
                return LoginResult.AlreadyLoggedIn;
            }
            
            // Create session
            CreateSession(username, ipAddress);
            
            // Clear failed attempts
            ClearFailedLogins(username);
            
            // Update account
            account.lastLoginDate = DateTime.Now;
            
            return LoginResult.Success;
        }
        
        public bool CreateAccount(string username, string email, string password, out RegistrationResult result)
        {
            result = ValidateRegistrationData(username, email, password);
            
            if (result != RegistrationResult.Success)
                return false;
            
            // Create password hash
            string salt;
            string passwordHash = SecurityUtils.CreatePasswordHash(password, out salt);
            
            // Create account through AccountManager
            AccountManager.Instance.RegisterAccount(username, email, password, (regResult) => {
                result = regResult;
            });
            
            if (result == RegistrationResult.Success)
            {
                Debug.Log($"Account created with secure authentication: {username}");
                return true;
            }
            
            return false;
        }
        
        #endregion
        
        #region Session Management
        
        private void CreateSession(string username, string ipAddress)
        {
            var session = new LoginSession(username, ipAddress);
            activeSessions[session.sessionToken] = session;
            
            Debug.Log($"Session created for {username}: {session.sessionToken.Substring(0, 8)}...");
        }
        
        public bool ValidateSession(string sessionToken)
        {
            if (activeSessions.ContainsKey(sessionToken))
            {
                var session = activeSessions[sessionToken];
                if (session.isActive && !session.IsExpired(sessionTimeoutMinutes))
                {
                    session.UpdateActivity();
                    return true;
                }
                else
                {
                    // Remove expired session
                    activeSessions.Remove(sessionToken);
                }
            }
            
            return false;
        }
        
        public void EndSession(string sessionToken)
        {
            if (activeSessions.ContainsKey(sessionToken))
            {
                activeSessions[sessionToken].isActive = false;
                activeSessions.Remove(sessionToken);
                Debug.Log($"Session ended: {sessionToken.Substring(0, 8)}...");
            }
        }
        
        public void EndAllUserSessions(string username)
        {
            var sessionsToEnd = new List<string>();
            
            foreach (var kvp in activeSessions)
            {
                if (kvp.Value.username == username)
                {
                    sessionsToEnd.Add(kvp.Key);
                }
            }
            
            foreach (string token in sessionsToEnd)
            {
                EndSession(token);
            }
        }
        
        private void CleanupExpiredSessions()
        {
            var expiredSessions = new List<string>();
            
            foreach (var kvp in activeSessions)
            {
                if (kvp.Value.IsExpired(sessionTimeoutMinutes))
                {
                    expiredSessions.Add(kvp.Key);
                }
            }
            
            foreach (string token in expiredSessions)
            {
                activeSessions.Remove(token);
            }
        }
        
        #endregion
        
        #region Security Monitoring
        
        private void RecordFailedLogin(string username)
        {
            if (!loginAttempts.ContainsKey(username))
                loginAttempts[username] = 0;
            
            loginAttempts[username]++;
            
            if (loginAttempts[username] >= maxLoginAttempts)
            {
                lockoutTimes[username] = DateTime.Now.AddMinutes(lockoutDurationMinutes);
                OnSecurityAlert?.Invoke($"Account locked due to failed attempts: {username}");
            }
        }
        
        private void ClearFailedLogins(string username)
        {
            if (loginAttempts.ContainsKey(username))
                loginAttempts.Remove(username);
            
            if (lockoutTimes.ContainsKey(username))
                lockoutTimes.Remove(username);
        }
        
        private bool IsAccountLockedOut(string username)
        {
            if (lockoutTimes.ContainsKey(username))
            {
                if (DateTime.Now < lockoutTimes[username])
                    return true;
                else
                {
                    // Lockout expired, remove it
                    lockoutTimes.Remove(username);
                    loginAttempts.Remove(username);
                }
            }
            
            return false;
        }
        
        private bool IsUserLoggedIn(string username)
        {
            foreach (var session in activeSessions.Values)
            {
                if (session.username == username && session.isActive && !session.IsExpired(sessionTimeoutMinutes))
                    return true;
            }
            
            return false;
        }
        
        #endregion
        
        #region Validation
        
        private RegistrationResult ValidateRegistrationData(string username, string email, string password)
        {
            // Validate username
            if (!SecurityUtils.IsValidUsername(username))
                return RegistrationResult.InvalidUsername;
            
            // Validate email
            if (!SecurityUtils.IsValidEmail(email))
                return RegistrationResult.InvalidEmail;
            
            // Validate password strength
            var strength = SecurityUtils.GetPasswordStrength(password);
            if (strength < PasswordStrength.Fair)
                return RegistrationResult.InvalidPassword;
            
            // Check password policy
            if (password.Length < minPasswordLength)
                return RegistrationResult.InvalidPassword;
            
            if (requireUppercase && !System.Text.RegularExpressions.Regex.IsMatch(password, @"[A-Z]"))
                return RegistrationResult.InvalidPassword;
            
            if (requireLowercase && !System.Text.RegularExpressions.Regex.IsMatch(password, @"[a-z]"))
                return RegistrationResult.InvalidPassword;
            
            if (requireNumbers && !System.Text.RegularExpressions.Regex.IsMatch(password, @"[0-9]"))
                return RegistrationResult.InvalidPassword;
            
            if (requireSpecialChars && !System.Text.RegularExpressions.Regex.IsMatch(password, @"[^a-zA-Z0-9]"))
                return RegistrationResult.InvalidPassword;
            
            return RegistrationResult.Success;
        }
        
        #endregion
        
        #region Helper Methods
        
        private UserAccount GetAccountByUsername(string username)
        {
            // This would normally query the database
            // For now, we'll use the AccountManager's method
            return AccountManager.Instance?.GetCurrentUser();
        }
        
        public int GetActiveSessionCount()
        {
            return activeSessions.Count;
        }
        
        public List<string> GetActiveUsers()
        {
            var users = new List<string>();
            foreach (var session in activeSessions.Values)
            {
                if (session.isActive && !users.Contains(session.username))
                    users.Add(session.username);
            }
            return users;
        }
        
        public TimeSpan GetLockoutTimeRemaining(string username)
        {
            if (lockoutTimes.ContainsKey(username))
            {
                var remaining = lockoutTimes[username].Subtract(DateTime.Now);
                return remaining.TotalSeconds > 0 ? remaining : TimeSpan.Zero;
            }
            return TimeSpan.Zero;
        }
        
        #endregion
    }
}