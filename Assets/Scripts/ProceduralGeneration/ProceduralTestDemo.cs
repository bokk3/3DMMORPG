using UnityEngine;

public class ProceduralTestDemo : MonoBehaviour
{
    [Header("Demo Configuration")]
    public bool autoGenerateOnStart = true;
    public float regenerationInterval = 10f; // Auto-regenerate every 10 seconds
    
    [Header("Components")]
    public ProceduralMaterialGenerator materialGenerator;
    public ProceduralVillage villageGenerator;
    
    [Header("Camera Control")]
    public Camera demoCamera;
    public float cameraHeight = 15f;
    public float cameraDistance = 30f;
    public float rotationSpeed = 5f;
    
    private float lastRegenerationTime;
    private bool isRotatingCamera = true;
    
    void Start()
    {
        SetupDemo();
        
        if (autoGenerateOnStart)
        {
            GenerateCompleteDemo();
        }
    }
    
    void Update()
    {
        HandleCameraMovement();
        HandleAutoRegeneration();
        HandleInput();
    }
    
    private void SetupDemo()
    {
        // Find or create required components
        if (materialGenerator == null)
        {
            materialGenerator = FindObjectOfType<ProceduralMaterialGenerator>();
            if (materialGenerator == null)
            {
                GameObject matGenObj = new GameObject("Material Generator");
                materialGenerator = matGenObj.AddComponent<ProceduralMaterialGenerator>();
            }
        }
        
        if (villageGenerator == null)
        {
            villageGenerator = FindObjectOfType<ProceduralVillage>();
            if (villageGenerator == null)
            {
                GameObject villageObj = new GameObject("Procedural Village");
                villageGenerator = villageObj.AddComponent<ProceduralVillage>();
            }
        }
        
        // Setup camera
        if (demoCamera == null)
        {
            demoCamera = Camera.main;
            if (demoCamera == null)
            {
                GameObject camObj = new GameObject("Demo Camera");
                demoCamera = camObj.AddComponent<Camera>();
            }
        }
        
        PositionCamera();
        lastRegenerationTime = Time.time;
    }
    
    private void GenerateCompleteDemo()
    {
        Debug.Log("🏗️ Generating Procedural MMORPG Demo...");
        
        // Step 1: Generate materials
        materialGenerator.GenerateAllMaterials();
        
        // Step 2: Setup village parameters with generated materials
        SetupVillageWithGeneratedMaterials();
        
        // Step 3: Generate village
        villageGenerator.GenerateVillage();
        
        Debug.Log("✅ Procedural demo generation complete!");
        
        // Create some individual buildings for comparison
        CreateDemoBuildings();
    }
    
    private void SetupVillageWithGeneratedMaterials()
    {
        var villageParams = villageGenerator.GetParameters();
        
        // Use generated materials
        villageParams.grassMaterial = materialGenerator.GetRandomTerrainMaterial();
        villageParams.roadMaterial = materialGenerator.GetRandomStoneMaterial();
        
        // Create building presets using generated materials
        CreateBuildingPresets(villageParams);
        
        villageGenerator.SetParameters(villageParams);
    }
    
    private void CreateBuildingPresets(VillageParameters villageParams)
    {
        // Create 4 different building presets
        BuildingParameters[] presets = new BuildingParameters[4];
        
        // Medieval House
        presets[0] = new BuildingParameters();
        presets[0].buildingStyle = BuildingParameters.BuildingStyle.Medieval;
        presets[0].roofType = BuildingParameters.RoofType.Peaked;
        presets[0].wallMaterial = materialGenerator.GetRandomStoneMaterial();
        presets[0].roofMaterial = materialGenerator.GetRandomWoodMaterial();
        presets[0].doorMaterial = materialGenerator.GetDoorMaterial();
        presets[0].windowMaterial = materialGenerator.GetWindowMaterial();
        presets[0].hasChimney = true;
        
        // Tavern (larger building)
        presets[1] = new BuildingParameters();
        presets[1].buildingStyle = BuildingParameters.BuildingStyle.Medieval;
        presets[1].roofType = BuildingParameters.RoofType.Hip;
        presets[1].width = 6f;
        presets[1].depth = 6f;
        presets[1].wallHeight = 4f;
        presets[1].wallMaterial = materialGenerator.GetRandomStoneMaterial();
        presets[1].roofMaterial = materialGenerator.GetRandomWoodMaterial();
        presets[1].doorMaterial = materialGenerator.GetDoorMaterial();
        presets[1].windowMaterial = materialGenerator.GetWindowMaterial();
        presets[1].hasSecondFloor = true;
        presets[1].windowCount = 4;
        
        // Shop
        presets[2] = new BuildingParameters();
        presets[2].buildingStyle = BuildingParameters.BuildingStyle.Medieval;
        presets[2].roofType = BuildingParameters.RoofType.Flat;
        presets[2].width = 5f;
        presets[2].depth = 4f;
        presets[2].wallMaterial = materialGenerator.GetRandomWoodMaterial();
        presets[2].roofMaterial = materialGenerator.GetRandomStoneMaterial();
        presets[2].doorMaterial = materialGenerator.GetDoorMaterial();
        presets[2].windowMaterial = materialGenerator.GetWindowMaterial();
        presets[2].windowCount = 3;
        
        // Fantasy House
        presets[3] = new BuildingParameters();
        presets[3].buildingStyle = BuildingParameters.BuildingStyle.Fantasy;
        presets[3].roofType = BuildingParameters.RoofType.Peaked;
        presets[3].wallMaterial = materialGenerator.GetRandomStoneMaterial();
        presets[3].roofMaterial = materialGenerator.GetRandomWoodMaterial();
        presets[3].doorMaterial = materialGenerator.GetDoorMaterial();
        presets[3].windowMaterial = materialGenerator.GetWindowMaterial();
        presets[3].hasBalcony = true;
        presets[3].hasChimney = true;
        
        villageParams.buildingPresets = presets;
    }
    
    private void CreateDemoBuildings()
    {
        // Create a few standalone buildings to showcase different styles
        Vector3[] positions = {
            new Vector3(-40, 0, 0),
            new Vector3(-40, 0, 10),
            new Vector3(-40, 0, 20),
            new Vector3(-40, 0, 30)
        };
        
        string[] buildingNames = { "Demo_Medieval", "Demo_Fantasy", "Demo_Rustic", "Demo_Modern" };
        BuildingParameters.BuildingStyle[] styles = {
            BuildingParameters.BuildingStyle.Medieval,
            BuildingParameters.BuildingStyle.Fantasy,
            BuildingParameters.BuildingStyle.Rustic,
            BuildingParameters.BuildingStyle.Modern
        };
        
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject buildingObj = new GameObject(buildingNames[i]);
            buildingObj.transform.position = positions[i];
            
            ProceduralBuilding building = buildingObj.AddComponent<ProceduralBuilding>();
            
            BuildingParameters param = new BuildingParameters();
            param.buildingStyle = styles[i];
            param.wallMaterial = materialGenerator.GetRandomStoneMaterial();
            param.roofMaterial = materialGenerator.GetRandomWoodMaterial();
            param.doorMaterial = materialGenerator.GetDoorMaterial();
            param.windowMaterial = materialGenerator.GetWindowMaterial();
            param.randomizationStrength = 0.3f;
            
            building.SetParameters(param);
            building.GenerateBuilding();
        }
    }
    
    private void HandleCameraMovement()
    {
        if (isRotatingCamera && demoCamera != null)
        {
            // Rotate camera around the village
            demoCamera.transform.RotateAround(Vector3.zero, Vector3.up, rotationSpeed * Time.deltaTime);
        }
    }
    
    private void HandleAutoRegeneration()
    {
        if (regenerationInterval > 0 && Time.time - lastRegenerationTime > regenerationInterval)
        {
            Debug.Log("🔄 Auto-regenerating village...");
            villageGenerator.RandomizeVillage();
            lastRegenerationTime = Time.time;
        }
    }
    
    private void HandleInput()
    {
        // Keyboard controls
        if (Input.GetKeyDown(KeyCode.R))
        {
            Debug.Log("🔄 Manual regeneration triggered");
            GenerateCompleteDemo();
        }
        
        if (Input.GetKeyDown(KeyCode.Space))
        {
            isRotatingCamera = !isRotatingCamera;
            Debug.Log($"Camera rotation: {(isRotatingCamera ? "ON" : "OFF")}");
        }
        
        if (Input.GetKeyDown(KeyCode.C))
        {
            PositionCamera();
            Debug.Log("📷 Camera reset to default position");
        }
        
        // Manual camera controls when rotation is off
        if (!isRotatingCamera)
        {
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");
            
            if (Mathf.Abs(horizontal) > 0.1f || Mathf.Abs(vertical) > 0.1f)
            {
                Vector3 movement = new Vector3(horizontal, 0, vertical) * 10f * Time.deltaTime;
                demoCamera.transform.Translate(movement, Space.World);
            }
        }
    }
    
    private void PositionCamera()
    {
        if (demoCamera != null)
        {
            Vector3 cameraPos = new Vector3(0, cameraHeight, -cameraDistance);
            demoCamera.transform.position = cameraPos;
            demoCamera.transform.LookAt(Vector3.zero);
        }
    }
    
    // Public methods for UI/external control
    public void RegenerateVillage()
    {
        villageGenerator.RandomizeVillage();
    }
    
    public void RegenerateEverything()
    {
        GenerateCompleteDemo();
    }
    
    public void ToggleCameraRotation()
    {
        isRotatingCamera = !isRotatingCamera;
    }
    
    public void SetAutoRegenerationInterval(float interval)
    {
        regenerationInterval = interval;
    }
    
    void OnGUI()
    {
        // Simple on-screen controls
        GUILayout.BeginArea(new Rect(10, 10, 300, 200));
        GUILayout.BeginVertical("box");
        
        GUILayout.Label("🏰 Procedural MMORPG Demo", new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold });
        GUILayout.Space(10);
        
        if (GUILayout.Button("🔄 Regenerate Everything (R)"))
        {
            GenerateCompleteDemo();
        }
        
        if (GUILayout.Button("🏘️ Regenerate Village Only"))
        {
            villageGenerator.RandomizeVillage();
        }
        
        if (GUILayout.Button($"📷 Camera Rotation: {(isRotatingCamera ? "ON" : "OFF")} (Space)"))
        {
            ToggleCameraRotation();
        }
        
        if (GUILayout.Button("📷 Reset Camera (C)"))
        {
            PositionCamera();
        }
        
        GUILayout.Space(10);
        GUILayout.Label($"Auto-Regen: {regenerationInterval:F1}s");
        regenerationInterval = GUILayout.HorizontalSlider(regenerationInterval, 0f, 30f);
        
        GUILayout.Space(10);
        if (villageGenerator != null)
        {
            GUILayout.Label($"Buildings: {villageGenerator.GetBuildingPositions().Count}");
        }
        
        GUILayout.EndVertical();
        GUILayout.EndArea();
        
        // Instructions in bottom right
        GUILayout.BeginArea(new Rect(Screen.width - 250, Screen.height - 150, 240, 140));
        GUILayout.BeginVertical("box");
        
        GUILayout.Label("🎮 Controls:", new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold });
        GUILayout.Label("R - Regenerate everything");
        GUILayout.Label("Space - Toggle camera rotation");
        GUILayout.Label("C - Reset camera position");
        GUILayout.Label("WASD - Move camera (when rotation off)");
        
        GUILayout.EndVertical();
        GUILayout.EndArea();
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(ProceduralTestDemo))]
public class ProceduralTestDemoEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        ProceduralTestDemo demo = (ProceduralTestDemo)target;
        
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.LabelField("Demo Controls", UnityEditor.EditorStyles.boldLabel);
        
        if (GUILayout.Button("🏗️ Generate Complete Demo"))
        {
            demo.RegenerateEverything();
        }
        
        UnityEditor.EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("🏘️ Regenerate Village"))
        {
            demo.RegenerateVillage();
        }
        
        if (GUILayout.Button("📷 Toggle Camera"))
        {
            demo.ToggleCameraRotation();
        }
        UnityEditor.EditorGUILayout.EndHorizontal();
        
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.HelpBox("This demo showcases the complete procedural generation system:\n\n" +
            "• Procedural buildings with infinite variations\n" +
            "• Procedural village layouts with roads and props\n" +
            "• Generated materials using custom shaders\n" +
            "• Real-time regeneration capabilities\n\n" +
            "Perfect for MMORPGs - generate new content on demand!", UnityEditor.MessageType.Info);
    }
}
#endif