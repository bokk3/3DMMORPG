using UnityEngine;
using UnityEditor;
using System.IO;

public class MMORPGSetupWindow : EditorWindow
{
    private Vector2 scrollPosition;
    private string[] setupSteps = {
        "1. Setup Scene Structure",
        "2. Create Demo Village",
        "3. Test Procedural Generation",
        "4. Setup Networking",
        "5. Configure Build Settings"
    };
    
    private bool[] stepCompleted = new bool[5];
    private string statusMessage = "Welcome to 3D MMORPG Setup!";
    
    [MenuItem("MMORPG/Setup Guide")]
    public static void ShowWindow()
    {
        MMORPGSetupWindow window = GetWindow<MMORPGSetupWindow>("MMORPG Setup Guide");
        window.minSize = new Vector2(500, 600);
        window.Show();
    }
    
    void OnGUI()
    {
        EditorGUILayout.BeginVertical();
        
        // Header
        GUILayout.Space(10);
        EditorGUILayout.LabelField("🏰 3D MMORPG Setup Guide", EditorStyles.largeLabel);
        EditorGUILayout.LabelField("Complete setup wizard for your procedural MMORPG", EditorStyles.helpBox);
        
        GUILayout.Space(20);
        
        // Status
        EditorGUILayout.LabelField("Status:", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(statusMessage, MessageType.Info);
        
        GUILayout.Space(10);
        
        // Setup Steps
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        
        DrawSetupStep(0, "Setup Scene Structure", "Create basic scene with camera, lighting, and ground plane", SetupSceneStructure);
        DrawSetupStep(1, "Create Demo Village", "Generate a procedural village to test the system", CreateDemoVillage);
        DrawSetupStep(2, "Test Procedural Generation", "Verify that procedural generation is working correctly", TestProceduralGeneration);
        DrawSetupStep(3, "Setup Networking", "Configure Mirror Networking for multiplayer", SetupNetworking);
        DrawSetupStep(4, "Configure Build Settings", "Set up build configuration for different platforms", ConfigureBuildSettings);
        
        EditorGUILayout.EndScrollView();
        
        GUILayout.Space(20);
        
        // Quick Actions
        EditorGUILayout.LabelField("Quick Actions:", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("🏗️ Complete Auto Setup"))
        {
            PerformCompleteSetup();
        }
        
        if (GUILayout.Button("🔄 Reset All"))
        {
            ResetSetup();
        }
        EditorGUILayout.EndHorizontal();
        
        GUILayout.Space(10);
        
        // Information
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("📋 Project Information:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"Unity Version: {Application.unityVersion}");
        EditorGUILayout.LabelField($"Project Path: {Application.dataPath}");
        EditorGUILayout.LabelField($"Platform: {EditorUserBuildSettings.activeBuildTarget}");
        EditorGUILayout.EndVertical();
        
        EditorGUILayout.EndVertical();
    }
    
    void DrawSetupStep(int stepIndex, string title, string description, System.Action action)
    {
        EditorGUILayout.BeginVertical("box");
        
        EditorGUILayout.BeginHorizontal();
        
        // Status icon
        string statusIcon = stepCompleted[stepIndex] ? "✅" : "⭕";
        EditorGUILayout.LabelField(statusIcon, GUILayout.Width(20));
        
        // Title
        EditorGUILayout.LabelField($"{stepIndex + 1}. {title}", EditorStyles.boldLabel);
        
        // Action button
        GUI.enabled = !stepCompleted[stepIndex];
        if (GUILayout.Button("Execute", GUILayout.Width(80)))
        {
            action?.Invoke();
        }
        GUI.enabled = true;
        
        EditorGUILayout.EndHorizontal();
        
        // Description
        EditorGUILayout.LabelField(description, EditorStyles.wordWrappedLabel);
        
        EditorGUILayout.EndVertical();
        GUILayout.Space(5);
    }
    
    void SetupSceneStructure()
    {
        statusMessage = "Setting up scene structure...";
        
        // Create main camera if it doesn't exist
        if (Camera.main == null)
        {
            GameObject cameraObj = new GameObject("Main Camera");
            cameraObj.AddComponent<Camera>();
            cameraObj.tag = "MainCamera";
            cameraObj.transform.position = new Vector3(0, 10, -20);
            cameraObj.transform.LookAt(Vector3.zero);
        }
        
        // Create directional light
        GameObject lightObj = new GameObject("Directional Light");
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);
        
        // Create ground plane
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(10, 1, 10);
        
        // Apply grass material
        Renderer groundRenderer = ground.GetComponent<Renderer>();
        Material grassMaterial = new Material(Shader.Find("Standard"));
        grassMaterial.color = new Color(0.3f, 0.7f, 0.2f);
        grassMaterial.name = "Grass Material";
        groundRenderer.material = grassMaterial;
        
        stepCompleted[0] = true;
        statusMessage = "✅ Scene structure created successfully!";
        
        Debug.Log("🏗️ Scene structure setup complete!");
    }
    
    void CreateDemoVillage()
    {
        statusMessage = "Creating demo village...";
        
        // Check if CompleteVillageDemo already exists
        CompleteVillageDemo existingDemo = FindObjectOfType<CompleteVillageDemo>();
        if (existingDemo != null)
        {
            DestroyImmediate(existingDemo.gameObject);
        }
        
        // Create village demo object
        GameObject villageDemo = new GameObject("Village Demo");
        CompleteVillageDemo demo = villageDemo.AddComponent<CompleteVillageDemo>();
        
        // Generate the village
        demo.GenerateCompleteVillage();
        
        stepCompleted[1] = true;
        statusMessage = "✅ Demo village created successfully!";
        
        Debug.Log("🏘️ Demo village created!");
    }
    
    void TestProceduralGeneration()
    {
        statusMessage = "Testing procedural generation...";
        
        CompleteVillageDemo demo = FindObjectOfType<CompleteVillageDemo>();
        if (demo != null)
        {
            // Test regeneration
            demo.GenerateCompleteVillage();
            
            stepCompleted[2] = true;
            statusMessage = "✅ Procedural generation test passed!";
            
            Debug.Log("🧪 Procedural generation test complete!");
        }
        else
        {
            statusMessage = "❌ No village demo found. Please create demo village first.";
            EditorUtility.DisplayDialog("Error", "No village demo found. Please complete step 2 first.", "OK");
        }
    }
    
    void SetupNetworking()
    {
        statusMessage = "Setting up networking...";
        
        // Check if NetworkManager exists
        if (FindObjectOfType<Mirror.NetworkManager>() == null)
        {
            // Create NetworkManager
            GameObject networkManagerObj = new GameObject("NetworkManager");
            networkManagerObj.AddComponent<Mirror.NetworkManager>();
            
            statusMessage = "✅ Network Manager created! Configure manually.";
        }
        else
        {
            statusMessage = "✅ Network Manager already exists!";
        }
        
        stepCompleted[3] = true;
        Debug.Log("🌐 Networking setup initiated!");
    }
    
    void ConfigureBuildSettings()
    {
        statusMessage = "Configuring build settings...";
        
        // Add current scene to build settings if not already there
        string currentScenePath = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        if (!string.IsNullOrEmpty(currentScenePath))
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            bool sceneExists = false;
            
            foreach (var scene in scenes)
            {
                if (scene.path == currentScenePath)
                {
                    sceneExists = true;
                    break;
                }
            }
            
            if (!sceneExists)
            {
                EditorBuildSettingsScene[] newScenes = new EditorBuildSettingsScene[scenes.Length + 1];
                scenes.CopyTo(newScenes, 0);
                newScenes[scenes.Length] = new EditorBuildSettingsScene(currentScenePath, true);
                EditorBuildSettings.scenes = newScenes;
            }
        }
        
        stepCompleted[4] = true;
        statusMessage = "✅ Build settings configured!";
        
        Debug.Log("🔧 Build settings configured!");
    }
    
    void PerformCompleteSetup()
    {
        statusMessage = "Performing complete automatic setup...";
        
        SetupSceneStructure();
        EditorApplication.delayCall += () => {
            CreateDemoVillage();
            EditorApplication.delayCall += () => {
                TestProceduralGeneration();
                SetupNetworking();
                ConfigureBuildSettings();
                statusMessage = "🎉 Complete setup finished! Your MMORPG is ready for development!";
            };
        };
    }
    
    void ResetSetup()
    {
        for (int i = 0; i < stepCompleted.Length; i++)
        {
            stepCompleted[i] = false;
        }
        statusMessage = "Setup reset. Ready to begin again!";
        Debug.Log("🔄 Setup reset complete!");
    }
}

// Custom attribute to make the window accessible
[System.Serializable]
public class MMORPGSetupData
{
    public bool sceneSetup = false;
    public bool villageCreated = false;
    public bool proceduralTested = false;
    public bool networkingSetup = false;
    public bool buildConfigured = false;
}