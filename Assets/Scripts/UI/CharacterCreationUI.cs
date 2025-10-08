using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using MMORPG.Account;

namespace MMORPG.UI
{
    [System.Serializable]
    public class CharacterClass
    {
        public string className;
        public string description;
        public Sprite classIcon;
        public Color classColor;
        
        [Header("Starting Stats")]
        public int startingStrength = 10;
        public int startingIntelligence = 10;
        public int startingAgility = 10;
        public int startingVitality = 10;
        
        [Header("Stat Growth")]
        public float strGrowthRate = 1.0f;
        public float intGrowthRate = 1.0f;
        public float agiGrowthRate = 1.0f;
        public float vitGrowthRate = 1.0f;
        
        [Header("Special Abilities")]
        public List<string> classAbilities = new List<string>();
    }
    
    [System.Serializable]
    public class CharacterAppearance
    {
        public int skinColorIndex = 0;
        public int hairStyleIndex = 0;
        public int hairColorIndex = 0;
        public int eyeColorIndex = 0;
        public int faceIndex = 0;
        public int bodyTypeIndex = 0;
        
        // Clothing/Equipment
        public int shirtIndex = 0;
        public int pantsIndex = 0;
        public int bootsIndex = 0;
    }
    
    public class CharacterCreationUI : MonoBehaviour
    {
        [Header("Main Panels")]
        public GameObject characterCreationPanel;
        public GameObject classSelectionPanel;
        public GameObject appearancePanel;
        public GameObject statsPanel;
        public GameObject confirmationPanel;
        
        [Header("Character Preview")]
        public GameObject characterPreviewArea;
        public Camera previewCamera;
        public GameObject characterModel;
        public Transform characterSpawnPoint;
        
        [Header("Class Selection")]
        public Transform classButtonParent;
        public GameObject classButtonPrefab;
        public TextMeshProUGUI classNameText;
        public TextMeshProUGUI classDescriptionText;
        public Image classIconImage;
        
        [Header("Basic Info")]
        public TMP_InputField characterNameField;
        public TMP_Dropdown genderDropdown;
        public Button randomNameButton;
        
        [Header("Appearance Customization")]
        public Slider skinColorSlider;
        public Slider hairStyleSlider;
        public Slider hairColorSlider;
        public Slider eyeColorSlider;
        public Slider faceSlider;
        public Slider bodyTypeSlider;
        
        [Header("Clothing")]
        public Slider shirtSlider;
        public Slider pantsSlider;
        public Slider bootsSlider;
        
        [Header("Stats Display")]
        public TextMeshProUGUI strengthText;
        public TextMeshProUGUI intelligenceText;
        public TextMeshProUGUI agilityText;
        public TextMeshProUGUI vitalityText;
        public TextMeshProUGUI totalStatsText;
        
        [Header("Abilities Display")]
        public Transform abilitiesParent;
        public GameObject abilityItemPrefab;
        
        [Header("Navigation Buttons")]
        public Button nextButton;
        public Button backButton;
        public Button createButton;
        public Button cancelButton;
        public Button randomizeButton;
        
        [Header("Character Classes")]
        public List<CharacterClass> availableClasses = new List<CharacterClass>();
        
        [Header("Appearance Options")]
        public Color[] skinColors;
        public Color[] hairColors;
        public Color[] eyeColors;
        public Material[] hairMaterials;
        public Mesh[] faceMeshes;
        
        [Header("Random Names")]
        public string[] maleNames;
        public string[] femaleNames;
        public string[] surnames;
        
        [Header("Audio")]
        public AudioClip buttonClickSound;
        public AudioClip characterCreatedSound;
        public AudioClip errorSound;
        
        private int currentStep = 0; // 0=Class, 1=Appearance, 2=Stats, 3=Confirm
        private CharacterClass selectedClass;
        private CharacterAppearance currentAppearance = new CharacterAppearance();
        private AudioSource audioSource;
        private GameObject currentCharacterModel;
        
        // Step names for UI
        private readonly string[] stepNames = { "Class Selection", "Appearance", "Stats Overview", "Confirmation" };
        
        private void Start()
        {
            InitializeCharacterCreation();
            SetupEventListeners();
            ShowStep(0);
        }
        
        private void InitializeCharacterCreation()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            
            // Initialize default classes if none are set
            if (availableClasses.Count == 0)
            {
                CreateDefaultClasses();
            }
            
            // Setup gender dropdown
            genderDropdown.options.Clear();
            genderDropdown.options.Add(new TMP_Dropdown.OptionData("Male"));
            genderDropdown.options.Add(new TMP_Dropdown.OptionData("Female"));
            genderDropdown.RefreshShownValue();
            
            // Initialize appearance sliders
            InitializeAppearanceSliders();
            
            // Create initial character model
            UpdateCharacterModel();
        }
        
        private void CreateDefaultClasses()
        {
            // Warrior
            var warrior = new CharacterClass
            {
                className = "Warrior",
                description = "A mighty fighter skilled in melee combat. High strength and vitality make warriors excellent tanks and damage dealers in close combat.",
                classColor = new Color(0.8f, 0.2f, 0.2f), // Red
                startingStrength = 15,
                startingIntelligence = 8,
                startingAgility = 10,
                startingVitality = 17,
                strGrowthRate = 1.3f,
                vitGrowthRate = 1.2f
            };
            warrior.classAbilities.AddRange(new[] { "Sword Mastery", "Shield Block", "Battle Rage" });
            
            // Mage
            var mage = new CharacterClass
            {
                className = "Mage",
                description = "A master of arcane arts who wields powerful spells. High intelligence allows for devastating magical attacks and utility spells.",
                classColor = new Color(0.2f, 0.2f, 0.8f), // Blue
                startingStrength = 7,
                startingIntelligence = 17,
                startingAgility = 9,
                startingVitality = 12,
                intGrowthRate = 1.4f,
                agiGrowthRate = 1.1f
            };
            mage.classAbilities.AddRange(new[] { "Fireball", "Magic Shield", "Mana Regeneration" });
            
            // Archer
            var archer = new CharacterClass
            {
                className = "Archer",
                description = "A skilled marksman who excels at ranged combat. High agility provides accuracy, speed, and the ability to strike from distance.",
                classColor = new Color(0.2f, 0.8f, 0.2f), // Green
                startingStrength = 11,
                startingIntelligence = 10,
                startingAgility = 16,
                startingVitality = 13,
                agiGrowthRate = 1.3f,
                strGrowthRate = 1.1f
            };
            archer.classAbilities.AddRange(new[] { "Eagle Eye", "Multi-Shot", "Trap Setting" });
            
            // Rogue
            var rogue = new CharacterClass
            {
                className = "Rogue",
                description = "A stealthy assassin who strikes from the shadows. Balanced stats with high agility allow for critical strikes and evasion.",
                classColor = new Color(0.5f, 0.2f, 0.8f), // Purple
                startingStrength = 12,
                startingIntelligence = 11,
                startingAgility = 15,
                startingVitality = 12,
                agiGrowthRate = 1.2f,
                strGrowthRate = 1.2f
            };
            rogue.classAbilities.AddRange(new[] { "Stealth", "Critical Strike", "Poison Blade" });
            
            availableClasses.AddRange(new[] { warrior, mage, archer, rogue });
        }
        
        private void InitializeAppearanceSliders()
        {
            if (skinColors != null && skinColors.Length > 0)
            {
                skinColorSlider.maxValue = skinColors.Length - 1;
                skinColorSlider.onValueChanged.AddListener(OnAppearanceChanged);
            }
            
            if (hairColors != null && hairColors.Length > 0)
            {
                hairColorSlider.maxValue = hairColors.Length - 1;
                hairColorSlider.onValueChanged.AddListener(OnAppearanceChanged);
            }
            
            if (eyeColors != null && eyeColors.Length > 0)
            {
                eyeColorSlider.maxValue = eyeColors.Length - 1;
                eyeColorSlider.onValueChanged.AddListener(OnAppearanceChanged);
            }
            
            // Set reasonable max values for other sliders
            hairStyleSlider.maxValue = 5;
            faceSlider.maxValue = 4;
            bodyTypeSlider.maxValue = 2;
            shirtSlider.maxValue = 6;
            pantsSlider.maxValue = 4;
            bootsSlider.maxValue = 3;
            
            // Add listeners
            hairStyleSlider.onValueChanged.AddListener(OnAppearanceChanged);
            faceSlider.onValueChanged.AddListener(OnAppearanceChanged);
            bodyTypeSlider.onValueChanged.AddListener(OnAppearanceChanged);
            shirtSlider.onValueChanged.AddListener(OnAppearanceChanged);
            pantsSlider.onValueChanged.AddListener(OnAppearanceChanged);
            bootsSlider.onValueChanged.AddListener(OnAppearanceChanged);
        }
        
        private void SetupEventListeners()
        {
            nextButton.onClick.AddListener(OnNextButtonClicked);
            backButton.onClick.AddListener(OnBackButtonClicked);
            createButton.onClick.AddListener(OnCreateButtonClicked);
            cancelButton.onClick.AddListener(OnCancelButtonClicked);
            randomizeButton.onClick.AddListener(OnRandomizeButtonClicked);
            randomNameButton.onClick.AddListener(OnRandomNameButtonClicked);
            
            characterNameField.onValueChanged.AddListener(OnCharacterNameChanged);
            genderDropdown.onValueChanged.AddListener(OnGenderChanged);
        }
        
        #region Step Navigation
        
        private void ShowStep(int step)
        {
            currentStep = step;
            
            // Hide all panels
            classSelectionPanel.SetActive(false);
            appearancePanel.SetActive(false);
            statsPanel.SetActive(false);
            confirmationPanel.SetActive(false);
            
            // Show current step panel
            switch (step)
            {
                case 0:
                    classSelectionPanel.SetActive(true);
                    SetupClassSelection();
                    break;
                case 1:
                    appearancePanel.SetActive(true);
                    break;
                case 2:
                    statsPanel.SetActive(true);
                    UpdateStatsDisplay();
                    break;
                case 3:
                    confirmationPanel.SetActive(true);
                    SetupConfirmation();
                    break;
            }
            
            // Update navigation buttons
            UpdateNavigationButtons();
            
            PlayButtonSound();
        }
        
        private void UpdateNavigationButtons()
        {
            backButton.gameObject.SetActive(currentStep > 0);
            nextButton.gameObject.SetActive(currentStep < 3);
            createButton.gameObject.SetActive(currentStep == 3);
            
            // Update next button interactability
            bool canProceed = CanProceedToNextStep();
            nextButton.interactable = canProceed;
            
            if (currentStep == 3)
            {
                createButton.interactable = canProceed && !string.IsNullOrEmpty(characterNameField.text.Trim());
            }
        }
        
        private bool CanProceedToNextStep()
        {
            switch (currentStep)
            {
                case 0: return selectedClass != null;
                case 1: return true; // Appearance is always valid
                case 2: return true; // Stats are auto-calculated
                case 3: return !string.IsNullOrEmpty(characterNameField.text.Trim());
                default: return false;
            }
        }
        
        #endregion
        
        #region Class Selection
        
        private void SetupClassSelection()
        {
            // Clear existing class buttons
            foreach (Transform child in classButtonParent)
            {
                Destroy(child.gameObject);
            }
            
            // Create class buttons
            foreach (var characterClass in availableClasses)
            {
                CreateClassButton(characterClass);
            }
            
            // Select first class by default if none selected
            if (selectedClass == null && availableClasses.Count > 0)
            {
                SelectClass(availableClasses[0]);
            }
        }
        
        private void CreateClassButton(CharacterClass characterClass)
        {
            GameObject buttonObj = Instantiate(classButtonPrefab, classButtonParent);
            Button button = buttonObj.GetComponent<Button>();
            
            // Set up button appearance
            var buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
            {
                buttonText.text = characterClass.className;
                buttonText.color = characterClass.classColor;
            }
            
            var buttonImage = buttonObj.GetComponent<Image>();
            if (buttonImage != null && characterClass.classIcon != null)
            {
                buttonImage.sprite = characterClass.classIcon;
            }
            
            // Set up click event
            button.onClick.AddListener(() => SelectClass(characterClass));
        }
        
        private void SelectClass(CharacterClass characterClass)
        {
            selectedClass = characterClass;
            
            // Update class info display
            classNameText.text = characterClass.className;
            classDescriptionText.text = characterClass.description;
            classIconImage.color = characterClass.classColor;
            
            // Update abilities list
            UpdateAbilitiesList();
            
            // Update character model colors
            UpdateCharacterModel();
            
            // Update navigation
            UpdateNavigationButtons();
            
            PlayButtonSound();
        }
        
        private void UpdateAbilitiesList()
        {
            // Clear existing abilities
            foreach (Transform child in abilitiesParent)
            {
                Destroy(child.gameObject);
            }
            
            if (selectedClass != null)
            {
                foreach (string ability in selectedClass.classAbilities)
                {
                    GameObject abilityObj = Instantiate(abilityItemPrefab, abilitiesParent);
                    var abilityText = abilityObj.GetComponent<TextMeshProUGUI>();
                    if (abilityText != null)
                    {
                        abilityText.text = "• " + ability;
                    }
                }
            }
        }
        
        #endregion
        
        #region Appearance Customization
        
        private void OnAppearanceChanged(float value)
        {
            // Update appearance data
            currentAppearance.skinColorIndex = Mathf.RoundToInt(skinColorSlider.value);
            currentAppearance.hairStyleIndex = Mathf.RoundToInt(hairStyleSlider.value);
            currentAppearance.hairColorIndex = Mathf.RoundToInt(hairColorSlider.value);
            currentAppearance.eyeColorIndex = Mathf.RoundToInt(eyeColorSlider.value);
            currentAppearance.faceIndex = Mathf.RoundToInt(faceSlider.value);
            currentAppearance.bodyTypeIndex = Mathf.RoundToInt(bodyTypeSlider.value);
            currentAppearance.shirtIndex = Mathf.RoundToInt(shirtSlider.value);
            currentAppearance.pantsIndex = Mathf.RoundToInt(pantsSlider.value);
            currentAppearance.bootsIndex = Mathf.RoundToInt(bootsSlider.value);
            
            // Update character model
            UpdateCharacterModel();
        }
        
        private void UpdateCharacterModel()
        {
            // This would update the 3D character model based on appearance settings
            // For now, we'll just log the changes
            Debug.Log($"Character Model Updated - Class: {selectedClass?.className}, Appearance: Skin({currentAppearance.skinColorIndex}), Hair({currentAppearance.hairStyleIndex})");
            
            // In a real implementation, you would:
            // 1. Update skin color materials
            // 2. Change hair mesh and materials
            // 3. Update eye color
            // 4. Change clothing meshes
            // 5. Apply face morphs/blend shapes
        }
        
        #endregion
        
        #region Stats and Confirmation
        
        private void UpdateStatsDisplay()
        {
            if (selectedClass == null) return;
            
            strengthText.text = $"Strength: {selectedClass.startingStrength}";
            intelligenceText.text = $"Intelligence: {selectedClass.startingIntelligence}";
            agilityText.text = $"Agility: {selectedClass.startingAgility}";
            vitalityText.text = $"Vitality: {selectedClass.startingVitality}";
            
            int total = selectedClass.startingStrength + selectedClass.startingIntelligence + 
                       selectedClass.startingAgility + selectedClass.startingVitality;
            totalStatsText.text = $"Total: {total}";
        }
        
        private void SetupConfirmation()
        {
            // Display final character information
            UpdateStatsDisplay();
            UpdateAbilitiesList();
        }
        
        #endregion
        
        #region Event Handlers
        
        private void OnNextButtonClicked()
        {
            if (currentStep < 3 && CanProceedToNextStep())
            {
                ShowStep(currentStep + 1);
            }
        }
        
        private void OnBackButtonClicked()
        {
            if (currentStep > 0)
            {
                ShowStep(currentStep - 1);
            }
        }
        
        private void OnCreateButtonClicked()
        {
            string characterName = characterNameField.text.Trim();
            
            if (string.IsNullOrEmpty(characterName))
            {
                Debug.LogWarning("Character name is required");
                PlayErrorSound();
                return;
            }
            
            if (selectedClass == null)
            {
                Debug.LogWarning("Character class must be selected");
                PlayErrorSound();
                return;
            }
            
            CreateCharacter(characterName);
        }
        
        private void OnCancelButtonClicked()
        {
            // Return to character selection or main menu
            if (LoginUI.Instance != null)
            {
                LoginUI.Instance.ShowCharacterSelectionPanel();
            }
            
            PlayButtonSound();
        }
        
        private void OnRandomizeButtonClicked()
        {
            RandomizeAppearance();
            PlayButtonSound();
        }
        
        private void OnRandomNameButtonClicked()
        {
            GenerateRandomName();
            PlayButtonSound();
        }
        
        private void OnCharacterNameChanged(string value)
        {
            UpdateNavigationButtons();
        }
        
        private void OnGenderChanged(int value)
        {
            // Update character model based on gender
            UpdateCharacterModel();
        }
        
        #endregion
        
        #region Character Creation
        
        private void CreateCharacter(string characterName)
        {
            if (AccountManager.Instance == null)
            {
                Debug.LogError("AccountManager not found");
                PlayErrorSound();
                return;
            }
            
            AccountManager.Instance.CreateCharacter(characterName, selectedClass.className, (success) => {
                if (success)
                {
                    Debug.Log($"Character created successfully: {characterName}");
                    
                    // Save appearance data (you'd typically save this to the database)
                    SaveCharacterAppearance(characterName);
                    
                    PlayCharacterCreatedSound();
                    
                    // Return to character selection
                    if (LoginUI.Instance != null)
                    {
                        LoginUI.Instance.ShowCharacterSelectionPanel();
                    }
                }
                else
                {
                    Debug.LogWarning("Failed to create character - name may already exist");
                    PlayErrorSound();
                }
            });
        }
        
        private void SaveCharacterAppearance(string characterName)
        {
            // In a real implementation, you'd save this to a database
            string appearanceData = JsonUtility.ToJson(currentAppearance);
            PlayerPrefs.SetString($"CharacterAppearance_{characterName}", appearanceData);
            Debug.Log($"Saved appearance data for {characterName}");
        }
        
        #endregion
        
        #region Utility Methods
        
        private void RandomizeAppearance()
        {
            if (skinColors != null && skinColors.Length > 0)
                skinColorSlider.value = Random.Range(0, skinColors.Length);
            
            hairStyleSlider.value = Random.Range(0, (int)hairStyleSlider.maxValue + 1);
            
            if (hairColors != null && hairColors.Length > 0)
                hairColorSlider.value = Random.Range(0, hairColors.Length);
            
            if (eyeColors != null && eyeColors.Length > 0)
                eyeColorSlider.value = Random.Range(0, eyeColors.Length);
            
            faceSlider.value = Random.Range(0, (int)faceSlider.maxValue + 1);
            bodyTypeSlider.value = Random.Range(0, (int)bodyTypeSlider.maxValue + 1);
            shirtSlider.value = Random.Range(0, (int)shirtSlider.maxValue + 1);
            pantsSlider.value = Random.Range(0, (int)pantsSlider.maxValue + 1);
            bootsSlider.value = Random.Range(0, (int)bootsSlider.maxValue + 1);
        }
        
        private void GenerateRandomName()
        {
            bool isMale = genderDropdown.value == 0;
            
            string[] firstNames = isMale ? maleNames : femaleNames;
            
            if (firstNames != null && firstNames.Length > 0)
            {
                string firstName = firstNames[Random.Range(0, firstNames.Length)];
                
                if (surnames != null && surnames.Length > 0 && Random.value > 0.3f) // 70% chance for surname
                {
                    string surname = surnames[Random.Range(0, surnames.Length)];
                    characterNameField.text = firstName + " " + surname;
                }
                else
                {
                    characterNameField.text = firstName;
                }
            }
        }
        
        #endregion
        
        #region Audio
        
        private void PlayButtonSound()
        {
            if (audioSource != null && buttonClickSound != null)
                audioSource.PlayOneShot(buttonClickSound);
        }
        
        private void PlayCharacterCreatedSound()
        {
            if (audioSource != null && characterCreatedSound != null)
                audioSource.PlayOneShot(characterCreatedSound);
        }
        
        private void PlayErrorSound()
        {
            if (audioSource != null && errorSound != null)
                audioSource.PlayOneShot(errorSound);
        }
        
        #endregion
    }
}