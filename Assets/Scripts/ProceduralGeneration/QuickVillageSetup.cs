using UnityEngine;

[System.Serializable]
public class QuickVillageSetup : MonoBehaviour
{
    [Header("🚀 Quick Setup - Click Generate!")]
    [Space(10)]
    
    [Header("Village Settings")]
    public int numberOfBuildings = 12;
    public float villageSize = 20f;
    [Space(5)]
    
    [Header("Building Colors")]
    public Color[] wallColors = {
        new Color(0.8f, 0.7f, 0.6f), // Beige stone
        new Color(0.7f, 0.5f, 0.4f), // Brown brick
        new Color(0.9f, 0.8f, 0.7f), // Light stone
        new Color(0.6f, 0.6f, 0.7f)  // Gray stone
    };
    
    public Color[] roofColors = {
        new Color(0.6f, 0.3f, 0.2f), // Dark red tiles
        new Color(0.4f, 0.3f, 0.2f), // Dark brown wood
        new Color(0.5f, 0.4f, 0.3f), // Medium brown
        new Color(0.3f, 0.4f, 0.3f)  // Dark green
    };
    
    [Space(10)]
    [Header("🎮 Controls")]
    [TextArea(3, 5)]
    public string controls = "R - Regenerate Village\nSpace - Toggle Camera Rotation\nC - Reset Camera\nWASD - Move Camera (when rotation off)";
    
    private CompleteVillageDemo villageDemo;
    
    void Start()
    {
        // Automatically set up the village demo if it doesn't exist
        if (villageDemo == null)
        {
            SetupVillageDemo();
        }
    }
    
    [ContextMenu("🏘️ Generate Village Now!")]
    public void GenerateVillageNow()
    {
        Debug.Log("🏗️ Starting Quick Village Generation...");
        
        if (villageDemo == null)
        {
            SetupVillageDemo();
        }
        
        // Apply settings
        villageDemo.buildingsCount = numberOfBuildings;
        villageDemo.villageRadius = villageSize;
        villageDemo.wallColors = wallColors;
        villageDemo.roofColors = roofColors;
        
        // Generate!
        villageDemo.GenerateCompleteVillage();
        
        Debug.Log("✅ Village Generated Successfully!");
        Debug.Log("🎮 Press R to regenerate, Space to toggle camera rotation");
    }
    
    [ContextMenu("🔄 Regenerate Village")]
    public void RegenerateVillage()
    {
        if (villageDemo != null)
        {
            villageDemo.GenerateCompleteVillage();
            Debug.Log("🔄 Village Regenerated!");
        }
        else
        {
            GenerateVillageNow();
        }
    }
    
    [ContextMenu("🗑️ Clear Village")]
    public void ClearVillage()
    {
        // Find all generated objects and remove them
        GameObject[] allObjects = FindObjectsOfType<GameObject>();
        foreach (GameObject obj in allObjects)
        {
            if (obj.name.Contains("Building_") || 
                obj.name.Contains("Village_") || 
                obj.name.Contains("Road_") ||
                obj.name.Contains("Lamp_") ||
                obj.name.Contains("Barrel") ||
                obj.name.Contains("Crate") ||
                obj.name.Contains("Tree_") ||
                obj.name.Contains("Central_") ||
                obj.name.Contains("Well_") ||
                obj.name.Contains("Circle_"))
            {
                DestroyImmediate(obj);
            }
        }
        Debug.Log("🗑️ Village Cleared!");
    }
    
    private void SetupVillageDemo()
    {
        // Check if CompleteVillageDemo already exists on this object
        villageDemo = GetComponent<CompleteVillageDemo>();
        
        if (villageDemo == null)
        {
            // Add CompleteVillageDemo component
            villageDemo = gameObject.AddComponent<CompleteVillageDemo>();
            Debug.Log("✅ CompleteVillageDemo component added!");
        }
        
        // Setup camera if needed
        SetupCamera();
    }
    
    private void SetupCamera()
    {
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Village Camera");
            mainCam = camObj.AddComponent<Camera>();
            camObj.tag = "MainCamera";
        }
        
        // Position camera to view village
        mainCam.transform.position = new Vector3(0, 25f, -30f);
        mainCam.transform.LookAt(Vector3.zero);
        
        // Add light if needed
        if (FindObjectOfType<Light>() == null)
        {
            GameObject lightObj = new GameObject("Village Light");
            Light light = lightObj.AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50, -30, 0);
            light.intensity = 1.2f;
        }
    }
    
    void Update()
    {
        // Quick keyboard shortcuts
        if (Input.GetKeyDown(KeyCode.R))
        {
            RegenerateVillage();
        }
        
        if (Input.GetKeyDown(KeyCode.Delete))
        {
            ClearVillage();
        }
    }
    
    void OnGUI()
    {
        // Simple on-screen info
        GUI.Box(new Rect(10, 10, 200, 60), "🏘️ Quick Village Setup\nR - Regenerate\nDel - Clear");
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(QuickVillageSetup))]
public class QuickVillageSetupEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        QuickVillageSetup setup = (QuickVillageSetup)target;
        
        UnityEditor.EditorGUILayout.Space();
        
        // Big obvious button
        GUI.backgroundColor = Color.green;
        if (GUILayout.Button("🏘️ GENERATE VILLAGE NOW!", GUILayout.Height(40)))
        {
            setup.GenerateVillageNow();
        }
        GUI.backgroundColor = Color.white;
        
        UnityEditor.EditorGUILayout.Space();
        
        UnityEditor.EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("🔄 Regenerate"))
        {
            setup.RegenerateVillage();
        }
        
        if (GUILayout.Button("🗑️ Clear"))
        {
            setup.ClearVillage();
        }
        UnityEditor.EditorGUILayout.EndHorizontal();
        
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.HelpBox("SIMPLE SETUP:\n1. Click 'GENERATE VILLAGE NOW!'\n2. Press Play to see camera controls\n3. Press R to regenerate anytime\n\nThis creates a complete medieval village with buildings, roads, well, and props!", UnityEditor.MessageType.Info);
    }
}
#endif