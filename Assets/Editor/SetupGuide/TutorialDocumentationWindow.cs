using UnityEngine;
using UnityEditor;

public class TutorialDocumentationWindow : EditorWindow
{
    private Vector2 scrollPosition;
    private int selectedTutorial = 0;
    private string[] tutorialTitles = {
        "Getting Started",
        "Procedural Generation",
        "Networking Setup", 
        "Building System",
        "Troubleshooting"
    };
    
    [MenuItem("MMORPG/Documentation")]
    public static void ShowWindow()
    {
        TutorialDocumentationWindow window = GetWindow<TutorialDocumentationWindow>("MMORPG Documentation");
        window.minSize = new Vector2(600, 500);
        window.Show();
    }
    
    void OnGUI()
    {
        EditorGUILayout.BeginHorizontal();
        
        // Left sidebar - Tutorial list
        EditorGUILayout.BeginVertical(GUILayout.Width(200));
        EditorGUILayout.LabelField("📚 Tutorials", EditorStyles.boldLabel);
        
        for (int i = 0; i < tutorialTitles.Length; i++)
        {
            if (GUILayout.Toggle(selectedTutorial == i, tutorialTitles[i], "Button"))
            {
                selectedTutorial = i;
            }
        }
        
        EditorGUILayout.EndVertical();
        
        // Right content area
        EditorGUILayout.BeginVertical();
        
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        
        switch (selectedTutorial)
        {
            case 0: DrawGettingStarted(); break;
            case 1: DrawProceduralGeneration(); break;
            case 2: DrawNetworkingSetup(); break;
            case 3: DrawBuildingSystem(); break;
            case 4: DrawTroubleshooting(); break;
        }
        
        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
        
        EditorGUILayout.EndHorizontal();
    }
    
    void DrawGettingStarted()
    {
        EditorGUILayout.LabelField("🚀 Getting Started", EditorStyles.largeLabel);
        GUILayout.Space(10);
        
        EditorGUILayout.HelpBox("Welcome to the 3D MMORPG Procedural Generation System!", MessageType.Info);
        
        EditorGUILayout.LabelField("📋 Quick Start Steps:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("1. Use MMORPG > Setup Guide to run the automated setup");
        EditorGUILayout.LabelField("2. Create an empty GameObject in your scene");
        EditorGUILayout.LabelField("3. Add the 'CompleteVillageDemo' component");
        EditorGUILayout.LabelField("4. Click 'Generate Complete Village' in the Inspector");
        EditorGUILayout.LabelField("5. Press Play to see the village with interactive controls");
        
        GUILayout.Space(10);
        
        EditorGUILayout.LabelField("✨ What You Get:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("• Complete procedural village with 12+ buildings");
        EditorGUILayout.LabelField("• Road networks connecting all structures");
        EditorGUILayout.LabelField("• Central square with village well");
        EditorGUILayout.LabelField("• Props: lamp posts, barrels, crates, trees");
        EditorGUILayout.LabelField("• Real-time regeneration capabilities");
        EditorGUILayout.LabelField("• Camera controls and GUI interface");
        
        GUILayout.Space(10);
        
        if (GUILayout.Button("🏗️ Open Setup Guide"))
        {
            MMORPGSetupWindow.ShowWindow();
        }
    }
    
    void DrawProceduralGeneration()
    {
        EditorGUILayout.LabelField("🏗️ Procedural Generation System", EditorStyles.largeLabel);
        GUILayout.Space(10);
        
        EditorGUILayout.HelpBox("Our procedural generation system creates infinite variations of medieval villages using Unity primitives.", MessageType.Info);
        
        EditorGUILayout.LabelField("🏘️ Village Components:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("• Buildings: Unique houses with roofs, doors, windows");
        EditorGUILayout.LabelField("• Roads: Connecting pathways between structures");
        EditorGUILayout.LabelField("• Central Square: Village meeting area with well");
        EditorGUILayout.LabelField("• Props: Decorative elements (barrels, crates, lamps)");
        EditorGUILayout.LabelField("• Environment: Trees and natural elements");
        
        GUILayout.Space(10);
        
        EditorGUILayout.LabelField("⚙️ Customization Options:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("• Building Count: 8-20 buildings per village");
        EditorGUILayout.LabelField("• Village Radius: Adjustable size (15-30 units)");
        EditorGUILayout.LabelField("• Building Variations: Random sizes, colors, features");
        EditorGUILayout.LabelField("• Material Colors: Procedural wall and roof colors");
        EditorGUILayout.LabelField("• Props Toggle: Enable/disable decorative elements");
        
        GUILayout.Space(10);
        
        EditorGUILayout.LabelField("🎮 Runtime Controls:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("• R Key: Regenerate entire village");
        EditorGUILayout.LabelField("• Space: Toggle camera rotation");
        EditorGUILayout.LabelField("• C Key: Reset camera position");
        EditorGUILayout.LabelField("• WASD: Manual camera movement");
        EditorGUILayout.LabelField("• GUI Buttons: On-screen regeneration controls");
    }
    
    void DrawNetworkingSetup()
    {
        EditorGUILayout.LabelField("🌐 Networking Setup", EditorStyles.largeLabel);
        GUILayout.Space(10);
        
        EditorGUILayout.HelpBox("The project includes Mirror Networking for multiplayer functionality.", MessageType.Info);
        
        EditorGUILayout.LabelField("📦 Required Packages:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("• Mirror Networking (89.8.2+)");
        EditorGUILayout.LabelField("• Unity Netcode (if needed)");
        EditorGUILayout.LabelField("• Unity Transport Package");
        
        GUILayout.Space(10);
        
        EditorGUILayout.LabelField("🔧 Setup Steps:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("1. Ensure Mirror is installed via Package Manager");
        EditorGUILayout.LabelField("2. Create NetworkManager GameObject in scene");
        EditorGUILayout.LabelField("3. Configure transport components (KCP/Telepathy)");
        EditorGUILayout.LabelField("4. Set up player prefab with NetworkIdentity");
        EditorGUILayout.LabelField("5. Configure spawn points and network settings");
        
        GUILayout.Space(10);
        
        if (GUILayout.Button("📖 Open Mirror Documentation"))
        {
            Application.OpenURL("https://mirror-networking.gitbook.io/docs/");
        }
    }
    
    void DrawBuildingSystem()
    {
        EditorGUILayout.LabelField("🏠 Building System", EditorStyles.largeLabel);
        GUILayout.Space(10);
        
        EditorGUILayout.HelpBox("The building system generates unique medieval structures using Unity primitives.", MessageType.Info);
        
        EditorGUILayout.LabelField("🧱 Building Features:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("• Procedural Walls: Variable height and thickness");
        EditorGUILayout.LabelField("• Roof Systems: Peaked, flat, and hip roof styles");
        EditorGUILayout.LabelField("• Door Generation: Automatic door placement");
        EditorGUILayout.LabelField("• Window Systems: Multiple windows per building");
        EditorGUILayout.LabelField("• Chimneys: Random chimney generation");
        EditorGUILayout.LabelField("• Material Variation: Multiple color schemes");
        
        GUILayout.Space(10);
        
        EditorGUILayout.LabelField("📐 Technical Details:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("• All buildings use Unity primitive shapes");
        EditorGUILayout.LabelField("• No external 3D models required");
        EditorGUILayout.LabelField("• Materials use Unity Standard shader");
        EditorGUILayout.LabelField("• Fully procedural - infinite variations");
        EditorGUILayout.LabelField("• Runtime generation and regeneration");
        EditorGUILayout.LabelField("• Optimized for performance");
        
        GUILayout.Space(10);
        
        EditorGUILayout.LabelField("⚡ Performance Notes:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("• Buildings are batched automatically");
        EditorGUILayout.LabelField("• Materials are shared where possible");
        EditorGUILayout.LabelField("• Mesh generation is optimized");
        EditorGUILayout.LabelField("• No complex shaders - Standard only");
    }
    
    void DrawTroubleshooting()
    {
        EditorGUILayout.LabelField("🔧 Troubleshooting", EditorStyles.largeLabel);
        GUILayout.Space(10);
        
        EditorGUILayout.HelpBox("Common issues and solutions for the MMORPG system.", MessageType.Warning);
        
        EditorGUILayout.LabelField("❓ Only Seeing 4 Boxes?", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("SOLUTION: Use CompleteVillageDemo instead of ProceduralTestDemo");
        EditorGUILayout.LabelField("• Create empty GameObject");
        EditorGUILayout.LabelField("• Add 'CompleteVillageDemo' component");
        EditorGUILayout.LabelField("• Click 'Generate Complete Village'");
        
        GUILayout.Space(10);
        
        EditorGUILayout.LabelField("❓ Scripts Not Appearing in Add Component?", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("SOLUTION: Check compilation errors");
        EditorGUILayout.LabelField("• Open Console window (Window > General > Console)");
        EditorGUILayout.LabelField("• Fix any compilation errors shown");
        EditorGUILayout.LabelField("• Wait for scripts to recompile");
        EditorGUILayout.LabelField("• Use CompleteVillageDemo - it has no dependencies");
        
        GUILayout.Space(10);
        
        EditorGUILayout.LabelField("❓ Mirror Networking Issues?", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("SOLUTION: Verify package installation");
        EditorGUILayout.LabelField("• Window > Package Manager");
        EditorGUILayout.LabelField("• Check Mirror Networking is installed");
        EditorGUILayout.LabelField("• Update to latest version if needed");
        
        GUILayout.Space(10);
        
        EditorGUILayout.LabelField("❓ Performance Issues?", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("SOLUTION: Reduce village complexity");
        EditorGUILayout.LabelField("• Lower building count (8-12 instead of 20)");
        EditorGUILayout.LabelField("• Disable auto-regeneration");
        EditorGUILayout.LabelField("• Reduce prop generation");
        
        GUILayout.Space(10);
        
        if (GUILayout.Button("🔍 Open Console Window"))
        {
            EditorWindow.GetWindow(System.Type.GetType("UnityEditor.ConsoleWindow,UnityEditor"));
        }
        
        if (GUILayout.Button("📦 Open Package Manager"))
        {
            EditorApplication.ExecuteMenuItem("Window/Package Manager");
        }
    }
}