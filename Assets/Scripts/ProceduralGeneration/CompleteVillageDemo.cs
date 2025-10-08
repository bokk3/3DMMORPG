using UnityEngine;
using System.Collections.Generic;

public class CompleteVillageDemo : MonoBehaviour
{
    [Header("Village Settings")]
    public int buildingsCount = 12;
    public float villageRadius = 20f;
    public bool generateRoads = true;
    public bool generateProps = true;
    
    [Header("Building Settings")]
    public float buildingWidth = 4f;
    public float buildingDepth = 4f;
    public float buildingHeight = 3f;
    public float roofHeight = 2f;
    
    [Header("Colors")]
    public Color[] wallColors = { 
        new Color(0.8f, 0.7f, 0.6f), // Beige
        new Color(0.7f, 0.5f, 0.4f), // Brown
        new Color(0.9f, 0.8f, 0.7f), // Light stone
        new Color(0.6f, 0.6f, 0.7f)  // Gray stone
    };
    public Color[] roofColors = {
        new Color(0.6f, 0.3f, 0.2f), // Dark red
        new Color(0.4f, 0.3f, 0.2f), // Dark brown
        new Color(0.5f, 0.4f, 0.3f), // Medium brown
        new Color(0.3f, 0.4f, 0.3f)  // Dark green
    };
    
    private List<GameObject> generatedObjects = new List<GameObject>();
    
    void Start()
    {
        GenerateCompleteVillage();
    }
    
    [ContextMenu("Generate Village")]
    public void GenerateCompleteVillage()
    {
        Debug.Log("🏘️ Generating Complete Village...");
        
        // Clear previous village
        ClearVillage();
        
        // Generate ground
        GenerateGround();
        
        // Generate central square
        GenerateCentralSquare();
        
        // Generate buildings in a circle
        GenerateBuildings();
        
        // Generate roads
        if (generateRoads)
            GenerateRoads();
        
        // Generate props
        if (generateProps)
            GenerateProps();
        
        // Setup camera
        SetupCamera();
        
        Debug.Log($"✅ Village generated with {generatedObjects.Count} objects!");
    }
    
    private void ClearVillage()
    {
        foreach (GameObject obj in generatedObjects)
        {
            if (obj != null)
                DestroyImmediate(obj);
        }
        generatedObjects.Clear();
    }
    
    private void GenerateGround()
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Village_Ground";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(6f, 1f, 6f);
        
        // Create grass material
        Renderer groundRenderer = ground.GetComponent<Renderer>();
        Material grassMat = new Material(Shader.Find("Standard"));
        grassMat.color = new Color(0.3f, 0.7f, 0.2f); // Grass green
        grassMat.mainTextureScale = new Vector2(10f, 10f);
        groundRenderer.material = grassMat;
        
        generatedObjects.Add(ground);
    }
    
    private void GenerateCentralSquare()
    {
        // Central square platform
        GameObject square = GameObject.CreatePrimitive(PrimitiveType.Cube);
        square.name = "Central_Square";
        square.transform.position = new Vector3(0, 0.05f, 0);
        square.transform.localScale = new Vector3(8f, 0.1f, 8f);
        
        // Square material
        Renderer squareRenderer = square.GetComponent<Renderer>();
        Material stoneMat = new Material(Shader.Find("Standard"));
        stoneMat.color = new Color(0.7f, 0.7f, 0.8f); // Light stone
        squareRenderer.material = stoneMat;
        
        generatedObjects.Add(square);
        
        // Village well in center
        GenerateWell();
    }
    
    private void GenerateWell()
    {
        // Well base
        GameObject wellBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        wellBase.name = "Village_Well_Base";
        wellBase.transform.position = new Vector3(0, 0.5f, 0);
        wellBase.transform.localScale = new Vector3(1.5f, 1f, 1.5f);
        
        // Well material
        Renderer wellRenderer = wellBase.GetComponent<Renderer>();
        Material wellMat = new Material(Shader.Find("Standard"));
        wellMat.color = new Color(0.5f, 0.5f, 0.6f); // Dark stone
        wellRenderer.material = wellMat;
        
        generatedObjects.Add(wellBase);
        
        // Well roof support
        GameObject wellSupport1 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wellSupport1.name = "Well_Support_1";
        wellSupport1.transform.position = new Vector3(0.8f, 1.5f, 0);
        wellSupport1.transform.localScale = new Vector3(0.1f, 2f, 0.1f);
        wellSupport1.GetComponent<Renderer>().material = wellMat;
        generatedObjects.Add(wellSupport1);
        
        GameObject wellSupport2 = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wellSupport2.name = "Well_Support_2";
        wellSupport2.transform.position = new Vector3(-0.8f, 1.5f, 0);
        wellSupport2.transform.localScale = new Vector3(0.1f, 2f, 0.1f);
        wellSupport2.GetComponent<Renderer>().material = wellMat;
        generatedObjects.Add(wellSupport2);
        
        // Well roof
        GameObject wellRoof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wellRoof.name = "Well_Roof";
        wellRoof.transform.position = new Vector3(0, 2.5f, 0);
        wellRoof.transform.localScale = new Vector3(2f, 0.2f, 1f);
        
        Material roofMat = new Material(Shader.Find("Standard"));
        roofMat.color = roofColors[Random.Range(0, roofColors.Length)];
        wellRoof.GetComponent<Renderer>().material = roofMat;
        generatedObjects.Add(wellRoof);
    }
    
    private void GenerateBuildings()
    {
        float angleStep = 360f / buildingsCount;
        
        for (int i = 0; i < buildingsCount; i++)
        {
            float angle = i * angleStep * Mathf.Deg2Rad;
            Vector3 position = new Vector3(
                Mathf.Cos(angle) * villageRadius,
                0,
                Mathf.Sin(angle) * villageRadius
            );
            
            GenerateBuilding(position, i);
        }
    }
    
    private void GenerateBuilding(Vector3 position, int buildingIndex)
    {
        // Building variations
        float widthVar = buildingWidth + Random.Range(-0.5f, 1f);
        float depthVar = buildingDepth + Random.Range(-0.5f, 1f);
        float heightVar = buildingHeight + Random.Range(-0.5f, 1f);
        
        // Main building body
        GameObject building = GameObject.CreatePrimitive(PrimitiveType.Cube);
        building.name = $"Building_{buildingIndex + 1}";
        building.transform.position = position + Vector3.up * (heightVar / 2);
        building.transform.localScale = new Vector3(widthVar, heightVar, depthVar);
        
        // Random rotation
        building.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
        
        // Wall material
        Renderer buildingRenderer = building.GetComponent<Renderer>();
        Material wallMat = new Material(Shader.Find("Standard"));
        wallMat.color = wallColors[Random.Range(0, wallColors.Length)];
        buildingRenderer.material = wallMat;
        
        generatedObjects.Add(building);
        
        // Roof
        GenerateRoof(position, widthVar, depthVar, heightVar, building.transform.rotation);
        
        // Door
        GenerateDoor(position, widthVar, depthVar, heightVar, building.transform.rotation);
        
        // Windows
        GenerateWindows(position, widthVar, depthVar, heightVar, building.transform.rotation);
        
        // Random chimney
        if (Random.Range(0f, 1f) > 0.5f)
        {
            GenerateChimney(position, widthVar, depthVar, heightVar, building.transform.rotation);
        }
    }
    
    private void GenerateRoof(Vector3 buildingPos, float width, float depth, float height, Quaternion rotation)
    {
        GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roof.name = "Roof";
        roof.transform.position = buildingPos + Vector3.up * (height + roofHeight / 2);
        roof.transform.localScale = new Vector3(width + 0.2f, roofHeight, depth + 0.2f);
        roof.transform.rotation = rotation;
        
        // Roof material
        Renderer roofRenderer = roof.GetComponent<Renderer>();
        Material roofMat = new Material(Shader.Find("Standard"));
        roofMat.color = roofColors[Random.Range(0, roofColors.Length)];
        roofRenderer.material = roofMat;
        
        generatedObjects.Add(roof);
    }
    
    private void GenerateDoor(Vector3 buildingPos, float width, float depth, float height, Quaternion rotation)
    {
        GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "Door";
        
        Vector3 doorOffset = rotation * new Vector3(0, 0, depth / 2 + 0.01f);
        door.transform.position = buildingPos + doorOffset + Vector3.up * 0.8f;
        door.transform.localScale = new Vector3(0.8f, 1.6f, 0.1f);
        door.transform.rotation = rotation;
        
        // Door material
        Renderer doorRenderer = door.GetComponent<Renderer>();
        Material doorMat = new Material(Shader.Find("Standard"));
        doorMat.color = new Color(0.4f, 0.2f, 0.1f); // Dark brown
        doorRenderer.material = doorMat;
        
        generatedObjects.Add(door);
    }
    
    private void GenerateWindows(Vector3 buildingPos, float width, float depth, float height, Quaternion rotation)
    {
        int windowCount = Random.Range(1, 4);
        
        for (int i = 0; i < windowCount; i++)
        {
            GameObject window = GameObject.CreatePrimitive(PrimitiveType.Cube);
            window.name = $"Window_{i + 1}";
            
            Vector3 windowOffset;
            if (i % 2 == 0)
            {
                // Side window
                windowOffset = rotation * new Vector3(width / 2 + 0.01f, 0, Random.Range(-depth / 3, depth / 3));
            }
            else
            {
                // Front window (not on door side)
                windowOffset = rotation * new Vector3(Random.Range(-width / 3, width / 3), 0, -depth / 2 - 0.01f);
            }
            
            window.transform.position = buildingPos + windowOffset + Vector3.up * (height * 0.6f);
            window.transform.localScale = new Vector3(0.6f, 0.6f, 0.1f);
            window.transform.rotation = rotation;
            
            // Window material
            Renderer windowRenderer = window.GetComponent<Renderer>();
            Material windowMat = new Material(Shader.Find("Standard"));
            windowMat.color = new Color(0.7f, 0.9f, 1f, 0.3f); // Light blue glass
            windowMat.SetFloat("_Mode", 3); // Transparent mode
            windowMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            windowMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            windowMat.SetInt("_ZWrite", 0);
            windowMat.DisableKeyword("_ALPHATEST_ON");
            windowMat.EnableKeyword("_ALPHABLEND_ON");
            windowMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            windowMat.renderQueue = 3000;
            windowRenderer.material = windowMat;
            
            generatedObjects.Add(window);
        }
    }
    
    private void GenerateChimney(Vector3 buildingPos, float width, float depth, float height, Quaternion rotation)
    {
        GameObject chimney = GameObject.CreatePrimitive(PrimitiveType.Cube);
        chimney.name = "Chimney";
        
        Vector3 chimneyOffset = rotation * new Vector3(
            Random.Range(-width / 3, width / 3),
            0,
            Random.Range(-depth / 3, depth / 3)
        );
        
        chimney.transform.position = buildingPos + chimneyOffset + Vector3.up * (height + roofHeight + 0.5f);
        chimney.transform.localScale = new Vector3(0.4f, 1f, 0.4f);
        chimney.transform.rotation = rotation;
        
        // Chimney material
        Renderer chimneyRenderer = chimney.GetComponent<Renderer>();
        Material chimneyMat = new Material(Shader.Find("Standard"));
        chimneyMat.color = new Color(0.3f, 0.3f, 0.3f); // Dark gray
        chimneyRenderer.material = chimneyMat;
        
        generatedObjects.Add(chimney);
    }
    
    private void GenerateRoads()
    {
        // Main roads from center to each building
        for (int i = 0; i < buildingsCount; i++)
        {
            float angle = i * (360f / buildingsCount) * Mathf.Deg2Rad;
            Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            
            // Road segments from center to building
            for (float dist = 4f; dist < villageRadius - 2f; dist += 2f)
            {
                GameObject roadSegment = GameObject.CreatePrimitive(PrimitiveType.Cube);
                roadSegment.name = $"Road_Segment_{i}_{(int)dist}";
                roadSegment.transform.position = direction * dist + Vector3.up * 0.02f;
                roadSegment.transform.localScale = new Vector3(1.5f, 0.05f, 2f);
                roadSegment.transform.LookAt(roadSegment.transform.position + direction);
                
                // Road material
                Renderer roadRenderer = roadSegment.GetComponent<Renderer>();
                Material roadMat = new Material(Shader.Find("Standard"));
                roadMat.color = new Color(0.4f, 0.4f, 0.3f); // Dirt road
                roadRenderer.material = roadMat;
                
                generatedObjects.Add(roadSegment);
            }
        }
        
        // Circular road around the village
        int circleSegments = 24;
        for (int i = 0; i < circleSegments; i++)
        {
            float angle = i * (360f / circleSegments) * Mathf.Deg2Rad;
            Vector3 position = new Vector3(
                Mathf.Cos(angle) * (villageRadius - 5f),
                0.02f,
                Mathf.Sin(angle) * (villageRadius - 5f)
            );
            
            GameObject circleRoad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            circleRoad.name = $"Circle_Road_{i}";
            circleRoad.transform.position = position;
            circleRoad.transform.localScale = new Vector3(2f, 0.05f, 2f);
            
            // Road material
            Renderer roadRenderer = circleRoad.GetComponent<Renderer>();
            Material roadMat = new Material(Shader.Find("Standard"));
            roadMat.color = new Color(0.4f, 0.4f, 0.3f); // Dirt road
            roadRenderer.material = roadMat;
            
            generatedObjects.Add(circleRoad);
        }
    }
    
    private void GenerateProps()
    {
        // Lamp posts around the central square
        for (int i = 0; i < 4; i++)
        {
            float angle = i * 90f * Mathf.Deg2Rad;
            Vector3 lampPos = new Vector3(Mathf.Cos(angle) * 5f, 0, Mathf.Sin(angle) * 5f);
            GenerateLampPost(lampPos);
        }
        
        // Random barrels and crates around buildings
        for (int i = 0; i < 8; i++)
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float distance = Random.Range(villageRadius + 2f, villageRadius + 8f);
            Vector3 propPos = new Vector3(
                Mathf.Cos(angle) * distance,
                0,
                Mathf.Sin(angle) * distance
            );
            
            if (Random.Range(0f, 1f) > 0.5f)
                GenerateBarrel(propPos);
            else
                GenerateCrate(propPos);
        }
        
        // Trees around the perimeter
        for (int i = 0; i < 16; i++)
        {
            float angle = i * (360f / 16f) * Mathf.Deg2Rad;
            float distance = villageRadius + Random.Range(10f, 15f);
            Vector3 treePos = new Vector3(
                Mathf.Cos(angle) * distance,
                0,
                Mathf.Sin(angle) * distance
            );
            GenerateTree(treePos);
        }
    }
    
    private void GenerateLampPost(Vector3 position)
    {
        // Lamp post pole
        GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name = "Lamp_Post_Pole";
        pole.transform.position = position + Vector3.up * 2f;
        pole.transform.localScale = new Vector3(0.1f, 4f, 0.1f);
        
        Renderer poleRenderer = pole.GetComponent<Renderer>();
        Material poleMat = new Material(Shader.Find("Standard"));
        poleMat.color = new Color(0.2f, 0.2f, 0.2f); // Dark metal
        poleRenderer.material = poleMat;
        
        generatedObjects.Add(pole);
        
        // Lamp
        GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lamp.name = "Lamp";
        lamp.transform.position = position + Vector3.up * 4.2f;
        lamp.transform.localScale = Vector3.one * 0.3f;
        
        Renderer lampRenderer = lamp.GetComponent<Renderer>();
        Material lampMat = new Material(Shader.Find("Standard"));
        lampMat.color = Color.yellow;
        lampMat.EnableKeyword("_EMISSION");
        lampMat.SetColor("_EmissionColor", Color.yellow * 0.5f);
        lampRenderer.material = lampMat;
        
        generatedObjects.Add(lamp);
    }
    
    private void GenerateBarrel(Vector3 position)
    {
        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel.name = "Barrel";
        barrel.transform.position = position + Vector3.up * 0.5f;
        barrel.transform.localScale = new Vector3(0.6f, 1f, 0.6f);
        
        Renderer barrelRenderer = barrel.GetComponent<Renderer>();
        Material barrelMat = new Material(Shader.Find("Standard"));
        barrelMat.color = new Color(0.4f, 0.2f, 0.1f); // Brown wood
        barrelRenderer.material = barrelMat;
        
        generatedObjects.Add(barrel);
    }
    
    private void GenerateCrate(Vector3 position)
    {
        GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        crate.name = "Crate";
        crate.transform.position = position + Vector3.up * 0.4f;
        crate.transform.localScale = Vector3.one * 0.8f;
        crate.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
        
        Renderer crateRenderer = crate.GetComponent<Renderer>();
        Material crateMat = new Material(Shader.Find("Standard"));
        crateMat.color = new Color(0.6f, 0.4f, 0.2f); // Light wood
        crateRenderer.material = crateMat;
        
        generatedObjects.Add(crate);
    }
    
    private void GenerateTree(Vector3 position)
    {
        // Tree trunk
        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Tree_Trunk";
        trunk.transform.position = position + Vector3.up * 1.5f;
        trunk.transform.localScale = new Vector3(0.3f, 3f, 0.3f);
        
        Renderer trunkRenderer = trunk.GetComponent<Renderer>();
        Material trunkMat = new Material(Shader.Find("Standard"));
        trunkMat.color = new Color(0.3f, 0.2f, 0.1f); // Dark brown
        trunkRenderer.material = trunkMat;
        
        generatedObjects.Add(trunk);
        
        // Tree leaves
        GameObject leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        leaves.name = "Tree_Leaves";
        leaves.transform.position = position + Vector3.up * 4f;
        leaves.transform.localScale = Vector3.one * 2.5f;
        
        Renderer leavesRenderer = leaves.GetComponent<Renderer>();
        Material leavesMat = new Material(Shader.Find("Standard"));
        leavesMat.color = new Color(0.2f, 0.6f, 0.2f); // Green
        leavesRenderer.material = leavesMat;
        
        generatedObjects.Add(leaves);
    }
    
    private void SetupCamera()
    {
        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            GameObject camObj = new GameObject("Village Camera");
            mainCam = camObj.AddComponent<Camera>();
        }
        
        mainCam.transform.position = new Vector3(0, 25f, -30f);
        mainCam.transform.LookAt(Vector3.zero);
        
        Debug.Log("📷 Camera positioned to view village");
    }
    
    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 250, 150));
        GUILayout.BeginVertical("box");
        
        GUILayout.Label("🏘️ Complete Village Demo", new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold });
        GUILayout.Space(5);
        
        if (GUILayout.Button("🔄 Regenerate Village"))
        {
            GenerateCompleteVillage();
        }
        
        if (GUILayout.Button("🗑️ Clear Village"))
        {
            ClearVillage();
        }
        
        GUILayout.Space(10);
        GUILayout.Label($"Objects: {generatedObjects.Count}");
        GUILayout.Label($"Buildings: {buildingsCount}");
        
        GUILayout.EndVertical();
        GUILayout.EndArea();
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(CompleteVillageDemo))]
public class CompleteVillageDemoEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        CompleteVillageDemo demo = (CompleteVillageDemo)target;
        
        UnityEditor.EditorGUILayout.Space();
        
        if (GUILayout.Button("🏘️ Generate Complete Village"))
        {
            demo.GenerateCompleteVillage();
        }
        
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.HelpBox("This script generates a complete village with:\n\n" +
            "• 12 unique buildings with roofs, doors, windows, chimneys\n" +
            "• Central square with village well\n" +
            "• Road network connecting all buildings\n" +
            "• Props: lamp posts, barrels, crates\n" +
            "• Trees around the perimeter\n\n" +
            "Everything is generated using Unity primitives - no external dependencies!", UnityEditor.MessageType.Info);
    }
}
#endif