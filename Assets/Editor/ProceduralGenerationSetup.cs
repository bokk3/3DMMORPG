using UnityEngine;
using UnityEditor;

public class ProceduralGenerationSetup
{
    [MenuItem("Tools/Procedural Generation/Setup Demo Scene")]
    public static void SetupDemoScene()
    {
        // Create or find the demo controller
        GameObject demoController = GameObject.Find("Procedural Demo Controller");
        if (demoController == null)
        {
            demoController = new GameObject("Procedural Demo Controller");
        }
        
        // Add the demo component if not present
        ProceduralTestDemo demo = demoController.GetComponent<ProceduralTestDemo>();
        if (demo == null)
        {
            demo = demoController.AddComponent<ProceduralTestDemo>();
        }
        
        // Add material generator if not present
        ProceduralMaterialGenerator matGen = demoController.GetComponent<ProceduralMaterialGenerator>();
        if (matGen == null)
        {
            matGen = demoController.AddComponent<ProceduralMaterialGenerator>();
        }
        
        // Add village generator if not present
        ProceduralVillage village = demoController.GetComponent<ProceduralVillage>();
        if (village == null)
        {
            village = demoController.AddComponent<ProceduralVillage>();
        }
        
        // Set up camera if needed
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Main Camera");
            mainCam = camObj.AddComponent<Camera>();
            camObj.tag = "MainCamera";
        }
        
        // Position camera for good view
        mainCam.transform.position = new Vector3(0, 15, -30);
        mainCam.transform.LookAt(Vector3.zero);
        
        // Set up lighting
        Light mainLight = FindObjectOfType<Light>();
        if (mainLight == null)
        {
            GameObject lightObj = new GameObject("Directional Light");
            mainLight = lightObj.AddComponent<Light>();
            mainLight.type = LightType.Directional;
        }
        
        mainLight.transform.position = new Vector3(0, 10, 0);
        mainLight.transform.rotation = Quaternion.Euler(50, -30, 0);
        mainLight.intensity = 1.5f;
        
        // Select the demo controller for easy access
        Selection.activeGameObject = demoController;
        
        Debug.Log("✅ Procedural Generation Demo Scene Setup Complete!");
        Debug.Log("🎮 Hit Play to see your procedural village generate!");
        
        EditorUtility.DisplayDialog("Setup Complete!", 
            "Procedural Generation Demo Scene is ready!\n\n" +
            "• Procedural Demo Controller created\n" +
            "• Camera positioned for best view\n" +
            "• Lighting configured\n\n" +
            "Hit PLAY to test your procedural village generation!", "Start Testing!");
    }
    
    [MenuItem("Tools/Procedural Generation/Quick Test Village")]
    public static void QuickTestVillage()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Not in Play Mode", 
                "Please enter Play Mode first, then use this option to regenerate the village.", "OK");
            return;
        }
        
        ProceduralTestDemo demo = FindObjectOfType<ProceduralTestDemo>();
        if (demo != null)
        {
            demo.RegenerateEverything();
            Debug.Log("🔄 Village regenerated!");
        }
        else
        {
            Debug.LogWarning("No Procedural Test Demo found in scene!");
        }
    }
    
    [MenuItem("Tools/Procedural Generation/Generate Materials Only")]
    public static void GenerateMaterialsOnly()
    {
        ProceduralMaterialGenerator matGen = FindObjectOfType<ProceduralMaterialGenerator>();
        if (matGen == null)
        {
            GameObject obj = new GameObject("Material Generator");
            matGen = obj.AddComponent<ProceduralMaterialGenerator>();
        }
        
        matGen.GenerateAllMaterials();
        Debug.Log("🎨 Procedural materials generated!");
        
        EditorUtility.DisplayDialog("Materials Generated!", 
            $"Successfully generated:\n" +
            $"• {matGen.generatedStoneMaterials.Count} stone materials\n" +
            $"• {matGen.generatedWoodMaterials.Count} wood materials\n" +
            $"• {matGen.generatedTerrainMaterials.Count} terrain materials\n" +
            $"• {matGen.generatedBasicMaterials.Count} basic materials", "Great!");
    }
    
    [MenuItem("Tools/Procedural Generation/Help & Troubleshooting")]
    public static void ShowHelp()
    {
        string helpText = "🏰 PROCEDURAL GENERATION HELP\n\n" +
            "QUICK START:\n" +
            "1. Use 'Setup Demo Scene' to prepare everything\n" +
            "2. Hit Play button to test\n" +
            "3. Press R in play mode to regenerate\n\n" +
            "CONTROLS IN PLAY MODE:\n" +
            "• R - Regenerate everything\n" +
            "• Space - Toggle camera rotation\n" +
            "• C - Reset camera position\n" +
            "• WASD - Manual camera movement\n\n" +
            "TROUBLESHOOTING:\n" +
            "• Pink materials = Shader compilation failed\n" +
            "• Missing scripts = Check file locations\n" +
            "• No village = Check Console for errors\n\n" +
            "EXPECTED RESULTS:\n" +
            "• 8-15 medieval buildings\n" +
            "• Roads and central square\n" +
            "• Props and decorations\n" +
            "• Smooth performance 60+ FPS";
            
        EditorUtility.DisplayDialog("Procedural Generation Help", helpText, "Got it!");
    }
}