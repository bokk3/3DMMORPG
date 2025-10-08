using UnityEngine;
using System.Collections.Generic;

public class ProceduralMaterialGenerator : MonoBehaviour
{
    [Header("Shader References")]
    public Shader medievalStoneShader;
    public Shader medievalWoodShader;
    public Shader terrainGrassShader;
    public Shader standardShader;
    
    [Header("Generation Settings")]
    public bool generateOnStart = true;
    public bool createMaterialAssets = false;
    
    [Header("Material Collections")]
    public List<Material> generatedStoneMaterials = new List<Material>();
    public List<Material> generatedWoodMaterials = new List<Material>();
    public List<Material> generatedTerrainMaterials = new List<Material>();
    public List<Material> generatedBasicMaterials = new List<Material>();
    
    void Start()
    {
        if (generateOnStart)
        {
            GenerateAllMaterials();
        }
    }
    
    public void GenerateAllMaterials()
    {
        LoadShaders();
        ClearExistingMaterials();
        
        GenerateStoneMaterials();
        GenerateWoodMaterials();
        GenerateTerrainMaterials();
        GenerateBasicMaterials();
        
        Debug.Log($"Generated materials: {generatedStoneMaterials.Count} stone, " +
                 $"{generatedWoodMaterials.Count} wood, {generatedTerrainMaterials.Count} terrain, " +
                 $"{generatedBasicMaterials.Count} basic");
    }
    
    private void LoadShaders()
    {
        if (medievalStoneShader == null)
            medievalStoneShader = Shader.Find("Procedural/Medieval_Stone");
            
        if (medievalWoodShader == null)
            medievalWoodShader = Shader.Find("Procedural/Medieval_Wood");
            
        if (terrainGrassShader == null)
            terrainGrassShader = Shader.Find("Procedural/Terrain_Grass");
            
        if (standardShader == null)
            standardShader = Shader.Find("Standard");
    }
    
    private void ClearExistingMaterials()
    {
        generatedStoneMaterials.Clear();
        generatedWoodMaterials.Clear();
        generatedTerrainMaterials.Clear();
        generatedBasicMaterials.Clear();
    }
    
    private void GenerateStoneMaterials()
    {
        if (medievalStoneShader == null)
        {
            Debug.LogWarning("Medieval Stone shader not found! Creating basic stone materials instead.");
            GenerateBasicStoneMaterials();
            return;
        }
        
        // Generate 6 different stone variations
        Color[] stoneBaseColors = {
            new Color(0.7f, 0.7f, 0.7f), // Light gray
            new Color(0.6f, 0.6f, 0.55f), // Warm gray
            new Color(0.5f, 0.5f, 0.5f), // Medium gray
            new Color(0.8f, 0.75f, 0.7f), // Limestone
            new Color(0.4f, 0.4f, 0.45f), // Dark stone
            new Color(0.6f, 0.55f, 0.5f)  // Brownish stone
        };
        
        for (int i = 0; i < stoneBaseColors.Length; i++)
        {
            Material stoneMat = new Material(medievalStoneShader);
            stoneMat.name = $"Procedural_Stone_{i}";
            
            Color mortarColor = stoneBaseColors[i] * 0.8f; // Darker mortar
            
            stoneMat.SetColor("_BaseColor", stoneBaseColors[i]);
            stoneMat.SetColor("_SecondColor", mortarColor);
            stoneMat.SetFloat("_StoneSize", Random.Range(0.3f, 0.8f));
            stoneMat.SetFloat("_MortarWidth", Random.Range(0.03f, 0.08f));
            stoneMat.SetFloat("_Roughness", Random.Range(0.7f, 0.9f));
            stoneMat.SetFloat("_NormalStrength", Random.Range(0.5f, 1.5f));
            stoneMat.SetFloat("_NoiseScale", Random.Range(8f, 15f));
            
            generatedStoneMaterials.Add(stoneMat);
            
            #if UNITY_EDITOR
            if (createMaterialAssets)
            {
                UnityEditor.AssetDatabase.CreateAsset(stoneMat, $"Assets/Materials/Generated_Stone_{i}.mat");
            }
            #endif
        }
    }
    
    private void GenerateBasicStoneMaterials()
    {
        // Fallback stone materials using standard shader
        Color[] stoneColors = {
            new Color(0.7f, 0.7f, 0.7f),
            new Color(0.6f, 0.6f, 0.55f),
            new Color(0.5f, 0.5f, 0.5f),
            new Color(0.8f, 0.75f, 0.7f),
            new Color(0.4f, 0.4f, 0.45f),
            new Color(0.6f, 0.55f, 0.5f)
        };
        
        for (int i = 0; i < stoneColors.Length; i++)
        {
            Material stoneMat = new Material(standardShader);
            stoneMat.name = $"Basic_Stone_{i}";
            stoneMat.color = stoneColors[i];
            stoneMat.SetFloat("_Metallic", 0f);
            stoneMat.SetFloat("_Glossiness", Random.Range(0.1f, 0.3f));
            
            generatedStoneMaterials.Add(stoneMat);
        }
    }
    
    private void GenerateWoodMaterials()
    {
        if (medievalWoodShader == null)
        {
            Debug.LogWarning("Medieval Wood shader not found! Creating basic wood materials instead.");
            GenerateBasicWoodMaterials();
            return;
        }
        
        // Generate different wood types
        WoodType[] woodTypes = {
            new WoodType("Oak", new Color(0.6f, 0.4f, 0.2f), new Color(0.4f, 0.25f, 0.1f)),
            new WoodType("Pine", new Color(0.8f, 0.6f, 0.3f), new Color(0.6f, 0.4f, 0.2f)),
            new WoodType("Walnut", new Color(0.5f, 0.3f, 0.2f), new Color(0.3f, 0.2f, 0.1f)),
            new WoodType("Cherry", new Color(0.7f, 0.4f, 0.3f), new Color(0.5f, 0.3f, 0.2f)),
            new WoodType("Mahogany", new Color(0.6f, 0.3f, 0.2f), new Color(0.4f, 0.2f, 0.1f)),
            new WoodType("Birch", new Color(0.9f, 0.8f, 0.6f), new Color(0.7f, 0.6f, 0.4f))
        };
        
        foreach (WoodType woodType in woodTypes)
        {
            Material woodMat = new Material(medievalWoodShader);
            woodMat.name = $"Procedural_Wood_{woodType.name}";
            
            woodMat.SetColor("_WoodColor1", woodType.lightColor);
            woodMat.SetColor("_WoodColor2", woodType.darkColor);
            woodMat.SetFloat("_RingFrequency", Random.Range(10f, 25f));
            woodMat.SetFloat("_RingVariation", Random.Range(0.2f, 0.5f));
            woodMat.SetFloat("_GrainScale", Random.Range(30f, 70f));
            woodMat.SetFloat("_GrainStrength", Random.Range(0.2f, 0.4f));
            woodMat.SetFloat("_Roughness", Random.Range(0.6f, 0.8f));
            woodMat.SetFloat("_NormalStrength", Random.Range(0.5f, 1.2f));
            
            generatedWoodMaterials.Add(woodMat);
            
            #if UNITY_EDITOR
            if (createMaterialAssets)
            {
                UnityEditor.AssetDatabase.CreateAsset(woodMat, $"Assets/Materials/Generated_Wood_{woodType.name}.mat");
            }
            #endif
        }
    }
    
    private void GenerateBasicWoodMaterials()
    {
        // Fallback wood materials using standard shader
        Color[] woodColors = {
            new Color(0.6f, 0.4f, 0.2f), // Oak
            new Color(0.8f, 0.6f, 0.3f), // Pine
            new Color(0.5f, 0.3f, 0.2f), // Walnut
            new Color(0.7f, 0.4f, 0.3f), // Cherry
            new Color(0.6f, 0.3f, 0.2f), // Mahogany
            new Color(0.9f, 0.8f, 0.6f)  // Birch
        };
        
        string[] woodNames = { "Oak", "Pine", "Walnut", "Cherry", "Mahogany", "Birch" };
        
        for (int i = 0; i < woodColors.Length; i++)
        {
            Material woodMat = new Material(standardShader);
            woodMat.name = $"Basic_Wood_{woodNames[i]}";
            woodMat.color = woodColors[i];
            woodMat.SetFloat("_Metallic", 0f);
            woodMat.SetFloat("_Glossiness", Random.Range(0.2f, 0.4f));
            
            generatedWoodMaterials.Add(woodMat);
        }
    }
    
    private void GenerateTerrainMaterials()
    {
        if (terrainGrassShader == null)
        {
            Debug.LogWarning("Terrain Grass shader not found! Creating basic terrain materials instead.");
            GenerateBasicTerrainMaterials();
            return;
        }
        
        // Generate different terrain types
        TerrainType[] terrainTypes = {
            new TerrainType("Lush Grass", new Color(0.3f, 0.6f, 0.2f), new Color(0.4f, 0.3f, 0.2f), new Color(0.6f, 0.6f, 0.6f)),
            new TerrainType("Dry Grass", new Color(0.5f, 0.6f, 0.3f), new Color(0.5f, 0.4f, 0.3f), new Color(0.7f, 0.7f, 0.6f)),
            new TerrainType("Forest Floor", new Color(0.2f, 0.4f, 0.1f), new Color(0.3f, 0.2f, 0.1f), new Color(0.5f, 0.5f, 0.5f)),
            new TerrainType("Mountain Grass", new Color(0.3f, 0.5f, 0.2f), new Color(0.4f, 0.4f, 0.4f), new Color(0.6f, 0.6f, 0.7f))
        };
        
        foreach (TerrainType terrainType in terrainTypes)
        {
            Material terrainMat = new Material(terrainGrassShader);
            terrainMat.name = $"Procedural_Terrain_{terrainType.name}";
            
            terrainMat.SetColor("_GrassColor", terrainType.grassColor);
            terrainMat.SetColor("_DirtColor", terrainType.dirtColor);
            terrainMat.SetColor("_StoneColor", terrainType.stoneColor);
            terrainMat.SetFloat("_NoiseScale", Random.Range(0.5f, 2.0f));
            terrainMat.SetFloat("_HeightVariation", Random.Range(1.0f, 3.0f));
            terrainMat.SetFloat("_SlopeThreshold", Random.Range(0.2f, 0.4f));
            terrainMat.SetFloat("_Roughness", Random.Range(0.7f, 0.9f));
            terrainMat.SetFloat("_WindSpeed", Random.Range(0.5f, 2.0f));
            terrainMat.SetFloat("_WindStrength", Random.Range(0.1f, 0.4f));
            
            generatedTerrainMaterials.Add(terrainMat);
            
            #if UNITY_EDITOR
            if (createMaterialAssets)
            {
                UnityEditor.AssetDatabase.CreateAsset(terrainMat, $"Assets/Materials/Generated_Terrain_{terrainType.name}.mat");
            }
            #endif
        }
    }
    
    private void GenerateBasicTerrainMaterials()
    {
        // Fallback terrain materials using standard shader
        Color[] terrainColors = {
            new Color(0.3f, 0.6f, 0.2f), // Lush grass
            new Color(0.5f, 0.6f, 0.3f), // Dry grass
            new Color(0.2f, 0.4f, 0.1f), // Forest
            new Color(0.3f, 0.5f, 0.2f)  // Mountain
        };
        
        string[] terrainNames = { "Lush_Grass", "Dry_Grass", "Forest_Floor", "Mountain_Grass" };
        
        for (int i = 0; i < terrainColors.Length; i++)
        {
            Material terrainMat = new Material(standardShader);
            terrainMat.name = $"Basic_Terrain_{terrainNames[i]}";
            terrainMat.color = terrainColors[i];
            terrainMat.SetFloat("_Metallic", 0f);
            terrainMat.SetFloat("_Glossiness", Random.Range(0.1f, 0.3f));
            
            generatedTerrainMaterials.Add(terrainMat);
        }
    }
    
    private void GenerateBasicMaterials()
    {
        // Generate utility materials for doors, windows, etc.
        GenerateDoorMaterials();
        GenerateWindowMaterials();
        GenerateMetalMaterials();
        GenerateFabricMaterials();
    }
    
    private void GenerateDoorMaterials()
    {
        Color[] doorColors = {
            new Color(0.4f, 0.2f, 0.1f), // Dark wood
            new Color(0.5f, 0.3f, 0.15f), // Medium wood
            new Color(0.3f, 0.15f, 0.08f), // Very dark wood
            new Color(0.6f, 0.4f, 0.2f)   // Light wood
        };
        
        for (int i = 0; i < doorColors.Length; i++)
        {
            Material doorMat = new Material(standardShader);
            doorMat.name = $"Door_Material_{i}";
            doorMat.color = doorColors[i];
            doorMat.SetFloat("_Metallic", 0f);
            doorMat.SetFloat("_Glossiness", 0.3f);
            
            generatedBasicMaterials.Add(doorMat);
        }
    }
    
    private void GenerateWindowMaterials()
    {
        // Transparent window materials
        Material windowMat = new Material(standardShader);
        windowMat.name = "Window_Glass";
        windowMat.color = new Color(0.7f, 0.9f, 1f, 0.3f);
        windowMat.SetFloat("_Mode", 3); // Transparent
        windowMat.SetFloat("_Metallic", 0f);
        windowMat.SetFloat("_Glossiness", 0.9f);
        
        // Setup transparency
        windowMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        windowMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        windowMat.SetInt("_ZWrite", 0);
        windowMat.DisableKeyword("_ALPHATEST_ON");
        windowMat.EnableKeyword("_ALPHABLEND_ON");
        windowMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        windowMat.renderQueue = 3000;
        
        generatedBasicMaterials.Add(windowMat);
    }
    
    private void GenerateMetalMaterials()
    {
        MetalType[] metalTypes = {
            new MetalType("Iron", new Color(0.6f, 0.6f, 0.6f), 0.8f, 0.2f),
            new MetalType("Brass", new Color(0.8f, 0.7f, 0.2f), 0.9f, 0.6f),
            new MetalType("Copper", new Color(0.8f, 0.4f, 0.2f), 0.9f, 0.4f),
            new MetalType("Silver", new Color(0.9f, 0.9f, 0.9f), 0.95f, 0.8f)
        };
        
        foreach (MetalType metalType in metalTypes)
        {
            Material metalMat = new Material(standardShader);
            metalMat.name = $"Metal_{metalType.name}";
            metalMat.color = metalType.color;
            metalMat.SetFloat("_Metallic", metalType.metallic);
            metalMat.SetFloat("_Glossiness", metalType.smoothness);
            
            generatedBasicMaterials.Add(metalMat);
        }
    }
    
    private void GenerateFabricMaterials()
    {
        Color[] fabricColors = {
            new Color(0.8f, 0.2f, 0.2f), // Red
            new Color(0.2f, 0.2f, 0.8f), // Blue
            new Color(0.2f, 0.6f, 0.2f), // Green
            new Color(0.6f, 0.4f, 0.8f), // Purple
            new Color(0.8f, 0.8f, 0.2f), // Yellow
            new Color(0.4f, 0.2f, 0.1f)  // Brown
        };
        
        for (int i = 0; i < fabricColors.Length; i++)
        {
            Material fabricMat = new Material(standardShader);
            fabricMat.name = $"Fabric_{i}";
            fabricMat.color = fabricColors[i];
            fabricMat.SetFloat("_Metallic", 0f);
            fabricMat.SetFloat("_Glossiness", 0.1f);
            
            generatedBasicMaterials.Add(fabricMat);
        }
    }
    
    // Public access methods
    public Material GetRandomStoneMaterial()
    {
        if (generatedStoneMaterials.Count == 0) return null;
        return generatedStoneMaterials[Random.Range(0, generatedStoneMaterials.Count)];
    }
    
    public Material GetRandomWoodMaterial()
    {
        if (generatedWoodMaterials.Count == 0) return null;
        return generatedWoodMaterials[Random.Range(0, generatedWoodMaterials.Count)];
    }
    
    public Material GetRandomTerrainMaterial()
    {
        if (generatedTerrainMaterials.Count == 0) return null;
        return generatedTerrainMaterials[Random.Range(0, generatedTerrainMaterials.Count)];
    }
    
    public Material GetDoorMaterial()
    {
        foreach (Material mat in generatedBasicMaterials)
        {
            if (mat.name.Contains("Door_Material"))
                return mat;
        }
        return null;
    }
    
    public Material GetWindowMaterial()
    {
        foreach (Material mat in generatedBasicMaterials)
        {
            if (mat.name.Contains("Window_Glass"))
                return mat;
        }
        return null;
    }
    
    public Material GetMetalMaterial(string metalType = "")
    {
        foreach (Material mat in generatedBasicMaterials)
        {
            if (mat.name.Contains("Metal_") && (string.IsNullOrEmpty(metalType) || mat.name.Contains(metalType)))
                return mat;
        }
        return null;
    }
    
    // Helper classes
    [System.Serializable]
    private class WoodType
    {
        public string name;
        public Color lightColor;
        public Color darkColor;
        
        public WoodType(string n, Color light, Color dark)
        {
            name = n;
            lightColor = light;
            darkColor = dark;
        }
    }
    
    [System.Serializable]
    private class TerrainType
    {
        public string name;
        public Color grassColor;
        public Color dirtColor;
        public Color stoneColor;
        
        public TerrainType(string n, Color grass, Color dirt, Color stone)
        {
            name = n;
            grassColor = grass;
            dirtColor = dirt;
            stoneColor = stone;
        }
    }
    
    [System.Serializable]
    private class MetalType
    {
        public string name;
        public Color color;
        public float metallic;
        public float smoothness;
        
        public MetalType(string n, Color c, float m, float s)
        {
            name = n;
            color = c;
            metallic = m;
            smoothness = s;
        }
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(ProceduralMaterialGenerator))]
public class ProceduralMaterialGeneratorEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        ProceduralMaterialGenerator generator = (ProceduralMaterialGenerator)target;
        
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.LabelField("Material Generation", UnityEditor.EditorStyles.boldLabel);
        
        if (GUILayout.Button("Generate All Materials"))
        {
            generator.GenerateAllMaterials();
        }
        
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.LabelField("Test Materials", UnityEditor.EditorStyles.boldLabel);
        
        UnityEditor.EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Test Stone"))
        {
            var mat = generator.GetRandomStoneMaterial();
            if (mat != null) Debug.Log($"Stone material: {mat.name}");
        }
        
        if (GUILayout.Button("Test Wood"))
        {
            var mat = generator.GetRandomWoodMaterial();
            if (mat != null) Debug.Log($"Wood material: {mat.name}");
        }
        
        if (GUILayout.Button("Test Terrain"))
        {
            var mat = generator.GetRandomTerrainMaterial();
            if (mat != null) Debug.Log($"Terrain material: {mat.name}");
        }
        UnityEditor.EditorGUILayout.EndHorizontal();
        
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.LabelField($"Generated Materials:", UnityEditor.EditorStyles.boldLabel);
        UnityEditor.EditorGUILayout.LabelField($"Stone: {generator.generatedStoneMaterials.Count}");
        UnityEditor.EditorGUILayout.LabelField($"Wood: {generator.generatedWoodMaterials.Count}");
        UnityEditor.EditorGUILayout.LabelField($"Terrain: {generator.generatedTerrainMaterials.Count}");
        UnityEditor.EditorGUILayout.LabelField($"Basic: {generator.generatedBasicMaterials.Count}");
    }
}
#endif