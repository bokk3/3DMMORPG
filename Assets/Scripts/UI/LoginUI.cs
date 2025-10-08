using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MMORPG.Account;

namespace MMORPG.UI
{
    public class LoginUI : MonoBehaviour
    {
        [Header("Login Panel")]
        public GameObject loginPanel;
        public TMP_InputField usernameField;
        public TMP_InputField passwordField;
        public Button loginButton;
        public Button registerButton;
        public Button exitButton;
        public TextMeshProUGUI statusText;
        public Toggle rememberMeToggle;
        
        [Header("Registration Panel")]
        public GameObject registrationPanel;
        public TMP_InputField regUsernameField;
        public TMP_InputField regEmailField;
        public TMP_InputField regPasswordField;
        public TMP_InputField regConfirmPasswordField;
        public Button createAccountButton;
        public Button backToLoginButton;
        public TextMeshProUGUI regStatusText;
        
        [Header("Character Selection Panel")]
        public GameObject characterSelectionPanel;
        public Transform characterListParent;
        public GameObject characterButtonPrefab;
        public Button createCharacterButton;
        public Button deleteCharacterButton;
        public Button playButton;
        public Button logoutButton;
        public TextMeshProUGUI welcomeText;
        
        [Header("Character Creation Panel")]
        public GameObject characterCreationPanel;
        public TMP_InputField characterNameField;
        public TMP_Dropdown characterClassDropdown;
        public Button confirmCreateButton;
        public Button cancelCreateButton;
        public TextMeshProUGUI charCreateStatusText;
        
        [Header("Audio")]
        public AudioClip buttonClickSound;
        public AudioClip loginSuccessSound;
        public AudioClip errorSound;
        
        private AudioSource audioSource;
        private string selectedCharacterName;
        private bool isProcessing = false;
        
        private void Start()
        {
            InitializeUI();
            SetupEventListeners();
            ShowLoginPanel();
        }
        
        private void InitializeUI()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            
            // Load saved username if remember me was checked
            if (PlayerPrefs.HasKey("RememberedUsername") && PlayerPrefs.GetInt("RememberMe", 0) == 1)
            {
                usernameField.text = PlayerPrefs.GetString("RememberedUsername");
                rememberMeToggle.isOn = true;
            }
            
            // Set up character class dropdown
            if (characterClassDropdown != null)
            {
                characterClassDropdown.options.Clear();
                characterClassDropdown.options.Add(new TMP_Dropdown.OptionData("Warrior"));
                characterClassDropdown.options.Add(new TMP_Dropdown.OptionData("Mage"));
                characterClassDropdown.options.Add(new TMP_Dropdown.OptionData("Archer"));
                characterClassDropdown.options.Add(new TMP_Dropdown.OptionData("Rogue"));
                characterClassDropdown.RefreshShownValue();
            }
        }
        
        private void SetupEventListeners()
        {
            // Login panel events
            loginButton.onClick.AddListener(OnLoginButtonClicked);
            registerButton.onClick.AddListener(ShowRegistrationPanel);
            exitButton.onClick.AddListener(OnExitButtonClicked);
            
            // Registration panel events
            createAccountButton.onClick.AddListener(OnCreateAccountButtonClicked);
            backToLoginButton.onClick.AddListener(ShowLoginPanel);
            
            // Character selection events
            createCharacterButton.onClick.AddListener(ShowCharacterCreationPanel);
            deleteCharacterButton.onClick.AddListener(OnDeleteCharacterButtonClicked);
            playButton.onClick.AddListener(OnPlayButtonClicked);
            logoutButton.onClick.AddListener(OnLogoutButtonClicked);
            
            // Character creation events
            confirmCreateButton.onClick.AddListener(OnConfirmCreateCharacterClicked);
            cancelCreateButton.onClick.AddListener(ShowCharacterSelectionPanel);
            
            // Account Manager events
            if (AccountManager.Instance != null)
            {
                AccountManager.Instance.OnLoginSuccess += OnLoginSuccess;
                AccountManager.Instance.OnLoginFailed += OnLoginFailed;
                AccountManager.Instance.OnRegistrationComplete += OnRegistrationComplete;
                AccountManager.Instance.OnLogout += OnLogout;
            }
            
            // Input field events
            usernameField.onEndEdit.AddListener(OnUsernameEndEdit);
            passwordField.onEndEdit.AddListener(OnPasswordEndEdit);
        }
        
        #region Panel Management
        
        private void ShowLoginPanel()
        {
            HideAllPanels();
            loginPanel.SetActive(true);
            usernameField.Select();
            ClearStatusText();
            PlayButtonSound();
        }
        
        private void ShowRegistrationPanel()
        {
            HideAllPanels();
            registrationPanel.SetActive(true);
            regUsernameField.Select();
            ClearRegistrationStatusText();
            PlayButtonSound();
        }
        
        private void ShowCharacterSelectionPanel()
        {
            HideAllPanels();
            characterSelectionPanel.SetActive(true);
            RefreshCharacterList();
            PlayButtonSound();
        }
        
        private void ShowCharacterCreationPanel()
        {
            HideAllPanels();
            characterCreationPanel.SetActive(true);
            characterNameField.Select();
            charCreateStatusText.text = "";
            PlayButtonSound();
        }
        
        private void HideAllPanels()
        {
            loginPanel.SetActive(false);
            registrationPanel.SetActive(false);
            characterSelectionPanel.SetActive(false);
            characterCreationPanel.SetActive(false);
        }
        
        #endregion
        
        #region Login System
        
        private void OnLoginButtonClicked()
        {
            if (isProcessing) return;
            
            string username = usernameField.text.Trim();
            string password = passwordField.text;
            
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                SetStatusText("Please enter username and password", Color.red);
                PlayErrorSound();
                return;
            }
            
            isProcessing = true;
            SetStatusText("Logging in...", Color.yellow);
            loginButton.interactable = false;
            
            // Save username if remember me is checked
            if (rememberMeToggle.isOn)
            {
                PlayerPrefs.SetString("RememberedUsername", username);
                PlayerPrefs.SetInt("RememberMe", 1);
            }
            else
            {
                PlayerPrefs.DeleteKey("RememberedUsername");
                PlayerPrefs.SetInt("RememberMe", 0);
            }
            
            AccountManager.Instance.LoginAccount(username, password);
            PlayButtonSound();
        }
        
        private void OnLoginSuccess(UserAccount account)
        {
            isProcessing = false;
            loginButton.interactable = true;
            
            SetStatusText($"Welcome back, {account.username}!", Color.green);
            welcomeText.text = $"Welcome, {account.username}";
            
            PlayLoginSuccessSound();
            
            // Show character selection after a short delay
            Invoke(nameof(ShowCharacterSelectionPanel), 1.5f);
        }
        
        private void OnLoginFailed(LoginResult result)
        {
            isProcessing = false;
            loginButton.interactable = true;
            
            string message = GetLoginErrorMessage(result);
            SetStatusText(message, Color.red);
            PlayErrorSound();
        }
        
        private string GetLoginErrorMessage(LoginResult result)
        {
            switch (result)
            {
                case LoginResult.InvalidCredentials:
                    return "Invalid username or password";
                case LoginResult.AccountNotFound:
                    return "Account not found";
                case LoginResult.AccountInactive:
                    return "Account is inactive";
                case LoginResult.AlreadyLoggedIn:
                    return "Account is already logged in";
                case LoginResult.NetworkError:
                    return "Too many failed attempts. Please wait.";
                default:
                    return "Login failed. Please try again.";
            }
        }
        
        #endregion
        
        #region Registration System
        
        private void OnCreateAccountButtonClicked()
        {
            if (isProcessing) return;
            
            string username = regUsernameField.text.Trim();
            string email = regEmailField.text.Trim();
            string password = regPasswordField.text;
            string confirmPassword = regConfirmPasswordField.text;
            
            // Validate input
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || 
                string.IsNullOrEmpty(password) || string.IsNullOrEmpty(confirmPassword))
            {
                SetRegistrationStatusText("Please fill in all fields", Color.red);
                PlayErrorSound();
                return;
            }
            
            if (password != confirmPassword)
            {
                SetRegistrationStatusText("Passwords do not match", Color.red);
                PlayErrorSound();
                return;
            }
            
            isProcessing = true;
            SetRegistrationStatusText("Creating account...", Color.yellow);
            createAccountButton.interactable = false;
            
            AccountManager.Instance.RegisterAccount(username, email, password);
            PlayButtonSound();
        }
        
        private void OnRegistrationComplete(RegistrationResult result)
        {
            isProcessing = false;
            createAccountButton.interactable = true;
            
            if (result == RegistrationResult.Success)
            {
                SetRegistrationStatusText("Account created successfully!", Color.green);
                PlayLoginSuccessSound();
                
                // Clear fields and return to login
                regUsernameField.text = "";
                regEmailField.text = "";
                regPasswordField.text = "";
                regConfirmPasswordField.text = "";
                
                Invoke(nameof(ShowLoginPanel), 2f);
            }
            else
            {
                string message = GetRegistrationErrorMessage(result);
                SetRegistrationStatusText(message, Color.red);
                PlayErrorSound();
            }
        }
        
        private string GetRegistrationErrorMessage(RegistrationResult result)
        {
            switch (result)
            {
                case RegistrationResult.UsernameExists:
                    return "Username already exists";
                case RegistrationResult.EmailExists:
                    return "Email already registered";
                case RegistrationResult.InvalidUsername:
                    return "Invalid username (3-12 chars, letters/numbers/_)";
                case RegistrationResult.InvalidEmail:
                    return "Invalid email address";
                case RegistrationResult.InvalidPassword:
                    return "Password too short (minimum 6 characters)";
                default:
                    return "Registration failed. Please try again.";
            }
        }
        
        #endregion
        
        #region Character Management
        
        private void RefreshCharacterList()
        {
            // Clear existing character buttons
            foreach (Transform child in characterListParent)
            {
                Destroy(child.gameObject);
            }
            
            var characters = AccountManager.Instance.GetUserCharacters();
            
            if (characters.Count == 0)
            {
                // Show "No characters" message
                GameObject noCharMsg = new GameObject("NoCharactersMessage");
                noCharMsg.transform.SetParent(characterListParent);
                
                TextMeshProUGUI text = noCharMsg.AddComponent<TextMeshProUGUI>();
                text.text = "No characters found. Create your first character!";
                text.color = Color.white;
                text.fontSize = 16;
                text.alignment = TextAlignmentOptions.Center;
                
                RectTransform rect = text.rectTransform;
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(300, 50);
            }
            else
            {
                // Create character buttons
                foreach (var character in characters)
                {
                    CreateCharacterButton(character);
                }
            }
            
            // Update UI state
            deleteCharacterButton.interactable = !string.IsNullOrEmpty(selectedCharacterName);
            playButton.interactable = !string.IsNullOrEmpty(selectedCharacterName);
        }
        
        private void CreateCharacterButton(CharacterData character)
        {
            GameObject buttonObj = Instantiate(characterButtonPrefab, characterListParent);
            Button button = buttonObj.GetComponent<Button>();
            
            // Set up button text
            TextMeshProUGUI buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            buttonText.text = $"{character.characterName}\n{character.characterClass} - Level {character.characterLevel}";
            
            // Set up button click event
            button.onClick.AddListener(() => {
                selectedCharacterName = character.characterName;
                
                // Update button selections (visual feedback)
                foreach (Transform child in characterListParent)
                {
                    var childButton = child.GetComponent<Button>();
                    if (childButton != null)
                    {
                        var colors = childButton.colors;
                        colors.normalColor = child == buttonObj.transform ? 
                            new Color(0.8f, 0.6f, 0.2f, 1f) : Color.white; // RuneScape gold highlight
                        childButton.colors = colors;
                    }
                }
                
                deleteCharacterButton.interactable = true;
                playButton.interactable = true;
                PlayButtonSound();
            });
        }
        
        private void OnDeleteCharacterButtonClicked()
        {
            if (string.IsNullOrEmpty(selectedCharacterName)) return;
            
            // Show confirmation (simplified for now)
            if (System.Windows.Forms.MessageBox.Show(
                $"Are you sure you want to delete {selectedCharacterName}?", 
                "Delete Character", 
                System.Windows.Forms.MessageBoxButtons.YesNo) == System.Windows.Forms.DialogResult.Yes)
            {
                AccountManager.Instance.DeleteCharacter(selectedCharacterName, (success) => {
                    if (success)
                    {
                        selectedCharacterName = "";
                        RefreshCharacterList();
                        PlayButtonSound();
                    }
                    else
                    {
                        PlayErrorSound();
                    }
                });
            }
        }
        
        private void OnConfirmCreateCharacterClicked()
        {
            string characterName = characterNameField.text.Trim();
            string characterClass = characterClassDropdown.options[characterClassDropdown.value].text;
            
            if (string.IsNullOrEmpty(characterName))
            {
                charCreateStatusText.text = "Please enter a character name";
                charCreateStatusText.color = Color.red;
                PlayErrorSound();
                return;
            }
            
            if (characterName.Length < 3 || characterName.Length > 12)
            {
                charCreateStatusText.text = "Character name must be 3-12 characters";
                charCreateStatusText.color = Color.red;
                PlayErrorSound();
                return;
            }
            
            AccountManager.Instance.CreateCharacter(characterName, characterClass, (success) => {
                if (success)
                {
                    charCreateStatusText.text = "Character created successfully!";
                    charCreateStatusText.color = Color.green;
                    characterNameField.text = "";
                    PlayLoginSuccessSound();
                    
                    Invoke(nameof(ShowCharacterSelectionPanel), 1.5f);
                }
                else
                {
                    charCreateStatusText.text = "Character name already exists";
                    charCreateStatusText.color = Color.red;
                    PlayErrorSound();
                }
            });
            
            PlayButtonSound();
        }
        
        #endregion
        
        #region Game Launch
        
        private void OnPlayButtonClicked()
        {
            if (string.IsNullOrEmpty(selectedCharacterName)) return;
            
            // Find selected character
            var characters = AccountManager.Instance.GetUserCharacters();
            var selectedCharacter = characters.Find(c => c.characterName == selectedCharacterName);
            
            if (selectedCharacter != null)
            {
                // Launch game with selected character
                LaunchGameWithCharacter(selectedCharacter);
            }
            
            PlayButtonSound();
        }
        
        private void LaunchGameWithCharacter(CharacterData character)
        {
            Debug.Log($"Launching game with character: {character.characterName}");
            
            // Store selected character data for the networking system
            PlayerPrefs.SetString("SelectedCharacterName", character.characterName);
            PlayerPrefs.SetString("SelectedCharacterClass", character.characterClass);
            PlayerPrefs.SetInt("SelectedCharacterLevel", character.characterLevel);
            
            // Hide login UI
            HideAllPanels();
            
            // Connect to game server or start host
            if (Networking.MMORPGNetworkManager.Instance != null)
            {
                var networkManager = Networking.MMORPGNetworkManager.Instance;
                
                // For development, auto-start as host
                // In production, you'd show server selection UI
                if (!networkManager.IsConnected())
                {
                    networkManager.StartHost(); // Start as host for single-player/local testing
                    Debug.Log($"Started game as host with character: {character.characterName}");
                }
                
                // Show the main game UI
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowHUD();
                }
            }
        }
        
        #endregion
        
        #region Utility Methods
        
        private void OnUsernameEndEdit(string value)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                passwordField.Select();
        }
        
        private void OnPasswordEndEdit(string value)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                OnLoginButtonClicked();
        }
        
        private void OnExitButtonClicked()
        {
            PlayButtonSound();
            Application.Quit();
        }
        
        private void OnLogoutButtonClicked()
        {
            AccountManager.Instance.LogoutAccount();
            PlayButtonSound();
        }
        
        private void OnLogout()
        {
            selectedCharacterName = "";
            ShowLoginPanel();
        }
        
        private void SetStatusText(string message, Color color)
        {
            statusText.text = message;
            statusText.color = color;
        }
        
        private void SetRegistrationStatusText(string message, Color color)
        {
            regStatusText.text = message;
            regStatusText.color = color;
        }
        
        private void ClearStatusText()
        {
            statusText.text = "";
        }
        
        private void ClearRegistrationStatusText()
        {
            regStatusText.text = "";
        }
        
        #endregion
        
        #region Audio
        
        private void PlayButtonSound()
        {
            if (audioSource != null && buttonClickSound != null)
                audioSource.PlayOneShot(buttonClickSound);
        }
        
        private void PlayLoginSuccessSound()
        {
            if (audioSource != null && loginSuccessSound != null)
                audioSource.PlayOneShot(loginSuccessSound);
        }
        
        private void PlayErrorSound()
        {
            if (audioSource != null && errorSound != null)
                audioSource.PlayOneShot(errorSound);
        }
        
        #endregion
        
        private void OnDestroy()
        {
            // Unsubscribe from events
            if (AccountManager.Instance != null)
            {
                AccountManager.Instance.OnLoginSuccess -= OnLoginSuccess;
                AccountManager.Instance.OnLoginFailed -= OnLoginFailed;
                AccountManager.Instance.OnRegistrationComplete -= OnRegistrationComplete;
                AccountManager.Instance.OnLogout -= OnLogout;
            }
        }
    }
}