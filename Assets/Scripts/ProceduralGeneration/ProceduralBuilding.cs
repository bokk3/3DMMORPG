using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class BuildingParameters
{
    [Header("Base Dimensions")]
    public float width = 4f;
    public float depth = 4f;
    public float wallHeight = 3f;
    public float roofHeight = 2f;
    
    [Header("Architectural Features")]
    public int doorCount = 1;
    public int windowCount = 2;
    public bool hasChimney = true;
    public bool hasBalcony = false;
    public bool hasSecondFloor = false;
    
    [Header("Roof Style")]
    public enum RoofType { Peaked, Flat, Gambrel, Hip }
    public RoofType roofType = RoofType.Peaked;
    
    [Header("Building Style")]
    public enum BuildingStyle { Medieval, Modern, Fantasy, Rustic }
    public BuildingStyle buildingStyle = BuildingStyle.Medieval;
    
    [Header("Materials")]
    public Material wallMaterial;
    public Material roofMaterial;
    public Material doorMaterial;
    public Material windowMaterial;
    
    [Header("Randomization")]
    [Range(0f, 1f)]
    public float randomizationStrength = 0.2f;
    
    // Constructor with defaults
    public BuildingParameters()
    {
        // Create default materials if not assigned
        CreateDefaultMaterials();
    }
    
    private void CreateDefaultMaterials()
    {
        if (wallMaterial == null)
        {
            wallMaterial = new Material(Shader.Find("Standard"));
            wallMaterial.color = new Color(0.8f, 0.7f, 0.6f); // Stone color
        }
        
        if (roofMaterial == null)
        {
            roofMaterial = new Material(Shader.Find("Standard"));
            roofMaterial.color = new Color(0.6f, 0.3f, 0.2f); // Red roof tiles
        }
        
        if (doorMaterial == null)
        {
            doorMaterial = new Material(Shader.Find("Standard"));
            doorMaterial.color = new Color(0.4f, 0.2f, 0.1f); // Dark wood
        }
        
        if (windowMaterial == null)
        {
            windowMaterial = new Material(Shader.Find("Standard"));
            windowMaterial.color = new Color(0.7f, 0.9f, 1f, 0.3f); // Glass-like
            windowMaterial.SetFloat("_Mode", 3); // Transparent
            windowMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            windowMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            windowMaterial.SetInt("_ZWrite", 0);
            windowMaterial.DisableKeyword("_ALPHATEST_ON");
            windowMaterial.EnableKeyword("_ALPHABLEND_ON");
            windowMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            windowMaterial.renderQueue = 3000;
        }
    }
}

public class ProceduralBuilding : MonoBehaviour
{
    [SerializeField] private BuildingParameters parameters = new BuildingParameters();
    [SerializeField] private int randomSeed = -1;
    
    private System.Random random;
    private List<GameObject> generatedComponents = new List<GameObject>();
    
    void Start()
    {
        if (Application.isPlaying)
        {
            GenerateBuilding();
        }
    }
    
    public void GenerateBuilding()
    {
        InitializeRandom();
        ClearExistingBuilding();
        
        // Apply randomization to parameters
        BuildingParameters workingParams = RandomizeParameters(parameters);
        
        // Generate building components
        CreateFoundation(workingParams);
        CreateWalls(workingParams);
        CreateRoof(workingParams);
        CreateDoors(workingParams);
        CreateWindows(workingParams);
        
        // Optional features
        if (workingParams.hasChimney)
            CreateChimney(workingParams);
            
        if (workingParams.hasBalcony)
            CreateBalcony(workingParams);
            
        if (workingParams.hasSecondFloor)
            CreateSecondFloor(workingParams);
            
        // Add finishing touches
        AddArchitecturalDetails(workingParams);
    }
    
    private void InitializeRandom()
    {
        int seed = randomSeed == -1 ? System.Environment.TickCount : randomSeed;
        random = new System.Random(seed);
    }
    
    private void ClearExistingBuilding()
    {
        // Destroy all previously generated components
        foreach (GameObject component in generatedComponents)
        {
            if (component != null)
            {
                if (Application.isPlaying)
                    Destroy(component);
                else
                    DestroyImmediate(component);
            }
        }
        generatedComponents.Clear();
        
        // Also clear direct children (for editor use)
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }
    }
    
    private BuildingParameters RandomizeParameters(BuildingParameters baseParams)
    {
        BuildingParameters randomized = new BuildingParameters();
        
        // Copy base values
        randomized.wallMaterial = baseParams.wallMaterial;
        randomized.roofMaterial = baseParams.roofMaterial;
        randomized.doorMaterial = baseParams.doorMaterial;
        randomized.windowMaterial = baseParams.windowMaterial;
        randomized.buildingStyle = baseParams.buildingStyle;
        randomized.roofType = baseParams.roofType;
        
        // Apply randomization
        float strength = baseParams.randomizationStrength;
        
        randomized.width = baseParams.width * (1f + RandomRange(-strength, strength));
        randomized.depth = baseParams.depth * (1f + RandomRange(-strength, strength));
        randomized.wallHeight = baseParams.wallHeight * (1f + RandomRange(-strength * 0.5f, strength * 0.5f));
        randomized.roofHeight = baseParams.roofHeight * (1f + RandomRange(-strength * 0.3f, strength * 0.3f));
        
        // Randomize features
        randomized.doorCount = Mathf.Max(1, baseParams.doorCount + (random.NextDouble() < strength ? (random.NextDouble() < 0.5 ? -1 : 1) : 0));
        randomized.windowCount = Mathf.Max(0, baseParams.windowCount + (random.NextDouble() < strength ? RandomInt(-2, 3) : 0));
        
        randomized.hasChimney = random.NextDouble() < (baseParams.hasChimney ? 0.8f : 0.3f);
        randomized.hasBalcony = random.NextDouble() < (baseParams.hasBalcony ? 0.7f : 0.2f);
        randomized.hasSecondFloor = random.NextDouble() < (baseParams.hasSecondFloor ? 0.8f : 0.1f);
        
        return randomized;
    }
    
    private void CreateFoundation(BuildingParameters param)
    {
        GameObject foundation = GameObject.CreatePrimitive(PrimitiveType.Cube);
        foundation.name = "Foundation";
        foundation.transform.parent = transform;
        foundation.transform.localPosition = new Vector3(0, -0.2f, 0);
        foundation.transform.localScale = new Vector3(param.width + 0.5f, 0.4f, param.depth + 0.5f);
        
        // Foundation material (darker stone)
        Material foundationMat = new Material(param.wallMaterial);
        foundationMat.color = param.wallMaterial.color * 0.7f;
        foundation.GetComponent<MeshRenderer>().material = foundationMat;
        
        generatedComponents.Add(foundation);
    }
    
    private void CreateWalls(BuildingParameters param)
    {
        GameObject walls = new GameObject("Walls");
        walls.transform.parent = transform;
        
        MeshFilter meshFilter = walls.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = walls.AddComponent<MeshRenderer>();
        
        meshFilter.mesh = GenerateWallMesh(param);
        meshRenderer.material = param.wallMaterial;
        
        generatedComponents.Add(walls);
    }
    
    private Mesh GenerateWallMesh(BuildingParameters param)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Procedural Walls";
        
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        List<Vector2> uvs = new List<Vector2>();
        
        float halfWidth = param.width / 2f;
        float halfDepth = param.depth / 2f;
        float height = param.wallHeight;
        
        // Front wall
        AddWallQuad(vertices, triangles, uvs,
            new Vector3(-halfWidth, 0, halfDepth),
            new Vector3(halfWidth, 0, halfDepth),
            new Vector3(halfWidth, height, halfDepth),
            new Vector3(-halfWidth, height, halfDepth));
        
        // Back wall
        AddWallQuad(vertices, triangles, uvs,
            new Vector3(halfWidth, 0, -halfDepth),
            new Vector3(-halfWidth, 0, -halfDepth),
            new Vector3(-halfWidth, height, -halfDepth),
            new Vector3(halfWidth, height, -halfDepth));
        
        // Left wall
        AddWallQuad(vertices, triangles, uvs,
            new Vector3(-halfWidth, 0, -halfDepth),
            new Vector3(-halfWidth, 0, halfDepth),
            new Vector3(-halfWidth, height, halfDepth),
            new Vector3(-halfWidth, height, -halfDepth));
        
        // Right wall
        AddWallQuad(vertices, triangles, uvs,
            new Vector3(halfWidth, 0, halfDepth),
            new Vector3(halfWidth, 0, -halfDepth),
            new Vector3(halfWidth, height, -halfDepth),
            new Vector3(halfWidth, height, halfDepth));
        
        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        
        return mesh;
    }
    
    private void AddWallQuad(List<Vector3> vertices, List<int> triangles, List<Vector2> uvs,
        Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3)
    {
        int startIndex = vertices.Count;
        
        vertices.Add(v0);
        vertices.Add(v1);
        vertices.Add(v2);
        vertices.Add(v3);
        
        // First triangle
        triangles.Add(startIndex);
        triangles.Add(startIndex + 2);
        triangles.Add(startIndex + 1);
        
        // Second triangle
        triangles.Add(startIndex);
        triangles.Add(startIndex + 3);
        triangles.Add(startIndex + 2);
        
        // UVs
        uvs.Add(new Vector2(0, 0));
        uvs.Add(new Vector2(1, 0));
        uvs.Add(new Vector2(1, 1));
        uvs.Add(new Vector2(0, 1));
    }
    
    private void CreateRoof(BuildingParameters param)
    {
        GameObject roof = new GameObject("Roof");
        roof.transform.parent = transform;
        
        MeshFilter meshFilter = roof.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = roof.AddComponent<MeshRenderer>();
        
        switch (param.roofType)
        {
            case BuildingParameters.RoofType.Peaked:
                meshFilter.mesh = GeneratePeakedRoof(param);
                break;
            case BuildingParameters.RoofType.Flat:
                meshFilter.mesh = GenerateFlatRoof(param);
                break;
            case BuildingParameters.RoofType.Hip:
                meshFilter.mesh = GenerateHipRoof(param);
                break;
            default:
                meshFilter.mesh = GeneratePeakedRoof(param);
                break;
        }
        
        meshRenderer.material = param.roofMaterial;
        generatedComponents.Add(roof);
    }
    
    private Mesh GeneratePeakedRoof(BuildingParameters param)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Peaked Roof";
        
        float halfWidth = param.width / 2f;
        float halfDepth = param.depth / 2f;
        float baseHeight = param.wallHeight;
        float peakHeight = baseHeight + param.roofHeight;
        
        Vector3[] vertices = {
            // Roof peak
            new Vector3(0, peakHeight, 0),
            
            // Base corners
            new Vector3(-halfWidth, baseHeight, -halfDepth),
            new Vector3(halfWidth, baseHeight, -halfDepth),
            new Vector3(halfWidth, baseHeight, halfDepth),
            new Vector3(-halfWidth, baseHeight, halfDepth),
        };
        
        int[] triangles = {
            // Front triangle
            0, 4, 3,
            // Back triangle
            0, 1, 2,
            // Left triangle
            0, 2, 3,
            // Right triangle
            0, 4, 1,
        };
        
        Vector2[] uvs = {
            new Vector2(0.5f, 1f), // Peak
            new Vector2(0f, 0f),   // Corners
            new Vector2(1f, 0f),
            new Vector2(1f, 0f),
            new Vector2(0f, 0f),
        };
        
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.RecalculateNormals();
        
        return mesh;
    }
    
    private Mesh GenerateFlatRoof(BuildingParameters param)
    {
        Mesh mesh = new Mesh();
        mesh.name = "Flat Roof";
        
        float halfWidth = param.width / 2f;
        float halfDepth = param.depth / 2f;
        float height = param.wallHeight + 0.2f;
        
        Vector3[] vertices = {
            new Vector3(-halfWidth, height, -halfDepth),
            new Vector3(halfWidth, height, -halfDepth),
            new Vector3(halfWidth, height, halfDepth),
            new Vector3(-halfWidth, height, halfDepth),
        };
        
        int[] triangles = {
            0, 2, 1,
            0, 3, 2
        };
        
        Vector2[] uvs = {
            new Vector2(0, 0),
            new Vector2(1, 0),
            new Vector2(1, 1),
            new Vector2(0, 1),
        };
        
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.uv = uvs;
        mesh.RecalculateNormals();
        
        return mesh;
    }
    
    private Mesh GenerateHipRoof(BuildingParameters param)
    {
        // Similar to peaked but with four triangular faces
        Mesh mesh = new Mesh();
        mesh.name = "Hip Roof";
        
        float halfWidth = param.width / 2f;
        float halfDepth = param.depth / 2f;
        float baseHeight = param.wallHeight;
        float peakHeight = baseHeight + param.roofHeight;
        
        // Create a hip roof with a flat center and sloping sides
        Vector3[] vertices = {
            // Center rectangle (flat top)
            new Vector3(-halfWidth * 0.3f, peakHeight, -halfDepth * 0.3f),
            new Vector3(halfWidth * 0.3f, peakHeight, -halfDepth * 0.3f),
            new Vector3(halfWidth * 0.3f, peakHeight, halfDepth * 0.3f),
            new Vector3(-halfWidth * 0.3f, peakHeight, halfDepth * 0.3f),
            
            // Base corners
            new Vector3(-halfWidth, baseHeight, -halfDepth),
            new Vector3(halfWidth, baseHeight, -halfDepth),
            new Vector3(halfWidth, baseHeight, halfDepth),
            new Vector3(-halfWidth, baseHeight, halfDepth),
        };
        
        List<int> triangles = new List<int>();
        
        // Front slope
        triangles.AddRange(new int[] { 0, 5, 1, 0, 4, 5 });
        // Right slope
        triangles.AddRange(new int[] { 1, 6, 2, 1, 5, 6 });
        // Back slope
        triangles.AddRange(new int[] { 2, 7, 3, 2, 6, 7 });
        // Left slope
        triangles.AddRange(new int[] { 3, 4, 0, 3, 7, 4 });
        
        mesh.vertices = vertices;
        mesh.triangles = triangles.ToArray();
        mesh.RecalculateNormals();
        
        return mesh;
    }
    
    private void CreateDoors(BuildingParameters param)
    {
        for (int i = 0; i < param.doorCount; i++)
        {
            GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = $"Door_{i}";
            door.transform.parent = transform;
            
            // Position door on front wall
            float xOffset = (i - (param.doorCount - 1) * 0.5f) * (param.width / param.doorCount) * 0.5f;
            door.transform.localPosition = new Vector3(xOffset, 1f, param.depth / 2f + 0.01f);
            door.transform.localScale = new Vector3(0.8f, 2f, 0.1f);
            
            door.GetComponent<MeshRenderer>().material = param.doorMaterial;
            
            // Add door handle
            GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            handle.name = "Door Handle";
            handle.transform.parent = door.transform;
            handle.transform.localPosition = new Vector3(0.3f, 0f, 0.6f);
            handle.transform.localScale = Vector3.one * 0.1f;
            
            Material handleMat = new Material(Shader.Find("Standard"));
            handleMat.color = new Color(0.8f, 0.7f, 0.2f); // Brass color
            handleMat.metallic = 0.8f;
            handle.GetComponent<MeshRenderer>().material = handleMat;
            
            generatedComponents.Add(door);
        }
    }
    
    private void CreateWindows(BuildingParameters param)
    {
        int windowsPerWall = Mathf.CeilToInt(param.windowCount / 4f);
        int windowIndex = 0;
        
        // Place windows on each wall
        Vector3[] wallDirections = {
            Vector3.forward,  // Front
            Vector3.back,     // Back
            Vector3.left,     // Left
            Vector3.right     // Right
        };
        
        Vector3[] wallPositions = {
            new Vector3(0, 0, param.depth / 2f),     // Front
            new Vector3(0, 0, -param.depth / 2f),    // Back  
            new Vector3(-param.width / 2f, 0, 0),    // Left
            new Vector3(param.width / 2f, 0, 0)      // Right
        };
        
        for (int wall = 0; wall < 4 && windowIndex < param.windowCount; wall++)
        {
            int windowsThisWall = Mathf.Min(windowsPerWall, param.windowCount - windowIndex);
            
            for (int w = 0; w < windowsThisWall; w++)
            {
                GameObject window = GameObject.CreatePrimitive(PrimitiveType.Cube);
                window.name = $"Window_{windowIndex}";
                window.transform.parent = transform;
                
                Vector3 basePos = wallPositions[wall];
                Vector3 offset = Vector3.zero;
                
                if (wall == 0 || wall == 1) // Front/Back walls
                {
                    offset.x = (w - (windowsThisWall - 1) * 0.5f) * (param.width / windowsThisWall) * 0.6f;
                    basePos += wallDirections[wall] * 0.01f;
                }
                else // Left/Right walls
                {
                    offset.z = (w - (windowsThisWall - 1) * 0.5f) * (param.depth / windowsThisWall) * 0.6f;
                    basePos += wallDirections[wall] * 0.01f;
                }
                
                window.transform.localPosition = basePos + offset + Vector3.up * (param.wallHeight * 0.6f);
                
                if (wall == 0 || wall == 1)
                    window.transform.localScale = new Vector3(1f, 1f, 0.1f);
                else
                    window.transform.localScale = new Vector3(0.1f, 1f, 1f);
                
                window.GetComponent<MeshRenderer>().material = param.windowMaterial;
                
                // Add window frame
                CreateWindowFrame(window, param);
                
                generatedComponents.Add(window);
                windowIndex++;
            }
        }
    }
    
    private void CreateWindowFrame(GameObject window, BuildingParameters param)
    {
        GameObject frame = new GameObject("Window Frame");
        frame.transform.parent = window.transform;
        frame.transform.localPosition = Vector3.zero;
        
        // Create frame material
        Material frameMat = new Material(Shader.Find("Standard"));
        frameMat.color = param.doorMaterial.color;
        
        // Create frame pieces (simplified)
        for (int i = 0; i < 4; i++)
        {
            GameObject framePiece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            framePiece.transform.parent = frame.transform;
            framePiece.GetComponent<MeshRenderer>().material = frameMat;
            
            float frameThickness = 0.05f;
            Vector3 scale = Vector3.one;
            Vector3 position = Vector3.zero;
            
            switch (i)
            {
                case 0: // Top
                    scale = new Vector3(1.2f, frameThickness, frameThickness);
                    position = new Vector3(0, 0.5f + frameThickness, 0);
                    break;
                case 1: // Bottom
                    scale = new Vector3(1.2f, frameThickness, frameThickness);
                    position = new Vector3(0, -0.5f - frameThickness, 0);
                    break;
                case 2: // Left
                    scale = new Vector3(frameThickness, 1f, frameThickness);
                    position = new Vector3(-0.5f - frameThickness, 0, 0);
                    break;
                case 3: // Right
                    scale = new Vector3(frameThickness, 1f, frameThickness);
                    position = new Vector3(0.5f + frameThickness, 0, 0);
                    break;
            }
            
            framePiece.transform.localScale = scale;
            framePiece.transform.localPosition = position;
        }
    }
    
    private void CreateChimney(BuildingParameters param)
    {
        GameObject chimney = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        chimney.name = "Chimney";
        chimney.transform.parent = transform;
        
        float xPos = param.width * RandomRange(-0.3f, 0.3f);
        float zPos = param.depth * RandomRange(-0.3f, 0.3f);
        
        chimney.transform.localPosition = new Vector3(
            xPos,
            param.wallHeight + param.roofHeight * 0.5f + 0.5f,
            zPos
        );
        chimney.transform.localScale = new Vector3(0.3f, 1f, 0.3f);
        
        // Stone material for chimney
        Material stoneMaterial = new Material(Shader.Find("Standard"));
        stoneMaterial.color = new Color(0.4f, 0.4f, 0.4f);
        chimney.GetComponent<MeshRenderer>().material = stoneMaterial;
        
        generatedComponents.Add(chimney);
    }
    
    private void CreateBalcony(BuildingParameters param)
    {
        GameObject balcony = new GameObject("Balcony");
        balcony.transform.parent = transform;
        
        // Balcony platform
        GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
        platform.name = "Balcony Platform";
        platform.transform.parent = balcony.transform;
        platform.transform.localPosition = new Vector3(0, param.wallHeight * 0.7f, param.depth / 2f + 0.5f);
        platform.transform.localScale = new Vector3(2f, 0.1f, 1f);
        platform.GetComponent<MeshRenderer>().material = param.wallMaterial;
        
        // Balcony railing
        for (int i = 0; i < 5; i++)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = $"Railing_{i}";
            rail.transform.parent = balcony.transform;
            
            float xPos = (i - 2) * 0.4f;
            rail.transform.localPosition = platform.transform.localPosition + new Vector3(xPos, 0.3f, 0.4f);
            rail.transform.localScale = new Vector3(0.05f, 0.6f, 0.05f);
            rail.GetComponent<MeshRenderer>().material = param.doorMaterial;
        }
        
        // Top rail
        GameObject topRail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        topRail.name = "Top Rail";
        topRail.transform.parent = balcony.transform;
        topRail.transform.localPosition = platform.transform.localPosition + new Vector3(0, 0.3f, 0.4f);
        topRail.transform.localScale = new Vector3(2f, 0.05f, 0.05f);
        topRail.GetComponent<MeshRenderer>().material = param.doorMaterial;
        
        generatedComponents.Add(balcony);
    }
    
    private void CreateSecondFloor(BuildingParameters param)
    {
        // Create a slightly smaller second floor
        GameObject secondFloor = new GameObject("Second Floor");
        secondFloor.transform.parent = transform;
        
        float secondFloorHeight = param.wallHeight;
        float floorHeight = param.wallHeight + 0.2f;
        
        // Floor platform
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Second Floor Platform";
        floor.transform.parent = secondFloor.transform;
        floor.transform.localPosition = new Vector3(0, floorHeight, 0);
        floor.transform.localScale = new Vector3(param.width * 0.8f, 0.2f, param.depth * 0.8f);
        floor.GetComponent<MeshRenderer>().material = param.wallMaterial;
        
        // Second floor walls (smaller)
        GameObject walls = new GameObject("Second Floor Walls");
        walls.transform.parent = secondFloor.transform;
        walls.transform.localPosition = new Vector3(0, floorHeight + secondFloorHeight * 0.5f, 0);
        walls.transform.localScale = new Vector3(param.width * 0.8f, secondFloorHeight * 0.8f, param.depth * 0.8f);
        
        MeshFilter meshFilter = walls.AddComponent<MeshFilter>();
        MeshRenderer meshRenderer = walls.AddComponent<MeshRenderer>();
        
        // Use a simple cube for second floor walls
        meshFilter.mesh = GenerateSimpleWallMesh(param.width * 0.8f, param.depth * 0.8f, secondFloorHeight * 0.8f);
        meshRenderer.material = param.wallMaterial;
        
        // Add some second floor windows
        CreateSecondFloorWindows(secondFloor, param, floorHeight + secondFloorHeight * 0.5f);
        
        generatedComponents.Add(secondFloor);
    }
    
    private Mesh GenerateSimpleWallMesh(float width, float depth, float height)
    {
        // Create a simple hollow cube mesh
        Mesh mesh = new Mesh();
        mesh.name = "Simple Walls";
        
        // This is a simplified version - in a full implementation,
        // you'd create proper hollow walls with door/window cutouts
        GameObject tempCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Mesh cubeMesh = tempCube.GetComponent<MeshFilter>().sharedMesh;
        
        // Copy the cube mesh
        mesh.vertices = cubeMesh.vertices;
        mesh.triangles = cubeMesh.triangles;
        mesh.uv = cubeMesh.uv;
        mesh.normals = cubeMesh.normals;
        
        if (Application.isPlaying)
            Destroy(tempCube);
        else
            DestroyImmediate(tempCube);
        
        return mesh;
    }
    
    private void CreateSecondFloorWindows(GameObject parent, BuildingParameters param, float yPosition)
    {
        // Add a couple of small windows to the second floor
        for (int i = 0; i < 2; i++)
        {
            GameObject window = GameObject.CreatePrimitive(PrimitiveType.Cube);
            window.name = $"SecondFloor_Window_{i}";
            window.transform.parent = parent.transform;
            
            float xPos = (i == 0) ? -param.width * 0.25f : param.width * 0.25f;
            window.transform.localPosition = new Vector3(xPos, yPosition, param.depth * 0.4f + 0.01f);
            window.transform.localScale = new Vector3(0.6f, 0.6f, 0.1f);
            
            window.GetComponent<MeshRenderer>().material = param.windowMaterial;
        }
    }
    
    private void AddArchitecturalDetails(BuildingParameters param)
    {
        // Add some decorative elements based on building style
        switch (param.buildingStyle)
        {
            case BuildingParameters.BuildingStyle.Medieval:
                AddMedievalDetails(param);
                break;
            case BuildingParameters.BuildingStyle.Fantasy:
                AddFantasyDetails(param);
                break;
            // Add more styles as needed
        }
    }
    
    private void AddMedievalDetails(BuildingParameters param)
    {
        // Add some medieval architectural details
        
        // Corner supports
        for (int i = 0; i < 4; i++)
        {
            GameObject support = GameObject.CreatePrimitive(PrimitiveType.Cube);
            support.name = $"Corner_Support_{i}";
            support.transform.parent = transform;
            
            Vector3 cornerPos = Vector3.zero;
            switch (i)
            {
                case 0: cornerPos = new Vector3(-param.width / 2f, param.wallHeight / 2f, param.depth / 2f); break;
                case 1: cornerPos = new Vector3(param.width / 2f, param.wallHeight / 2f, param.depth / 2f); break;
                case 2: cornerPos = new Vector3(param.width / 2f, param.wallHeight / 2f, -param.depth / 2f); break;
                case 3: cornerPos = new Vector3(-param.width / 2f, param.wallHeight / 2f, -param.depth / 2f); break;
            }
            
            support.transform.localPosition = cornerPos;
            support.transform.localScale = new Vector3(0.2f, param.wallHeight, 0.2f);
            
            // Darker wood material
            Material supportMat = new Material(param.doorMaterial);
            supportMat.color = param.doorMaterial.color * 0.8f;
            support.GetComponent<MeshRenderer>().material = supportMat;
            
            generatedComponents.Add(support);
        }
    }
    
    private void AddFantasyDetails(BuildingParameters param)
    {
        // Add fantasy elements like glowing crystals or magical effects
        
        if (random.NextDouble() < 0.5f)
        {
            GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crystal.name = "Magic Crystal";
            crystal.transform.parent = transform;
            crystal.transform.localPosition = new Vector3(0, param.wallHeight + param.roofHeight + 0.5f, 0);
            crystal.transform.localScale = Vector3.one * 0.3f;
            
            // Glowing crystal material
            Material crystalMat = new Material(Shader.Find("Standard"));
            crystalMat.color = new Color(0.5f, 0.8f, 1f, 0.8f);
            crystalMat.SetFloat("_Mode", 3); // Transparent
            crystalMat.EnableKeyword("_EMISSION");
            crystalMat.SetColor("_EmissionColor", new Color(0.3f, 0.6f, 1f));
            crystal.GetComponent<MeshRenderer>().material = crystalMat;
            
            generatedComponents.Add(crystal);
        }
    }
    
    // Utility methods
    private float RandomRange(float min, float max)
    {
        return (float)(random.NextDouble() * (max - min) + min);
    }
    
    private int RandomInt(int min, int max)
    {
        return random.Next(min, max);
    }
    
    // Public methods for external control
    public void SetRandomSeed(int seed)
    {
        randomSeed = seed;
    }
    
    public BuildingParameters GetParameters()
    {
        return parameters;
    }
    
    public void SetParameters(BuildingParameters newParams)
    {
        parameters = newParams;
    }
    
    public void RandomizeBuilding()
    {
        randomSeed = System.Environment.TickCount;
        GenerateBuilding();
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(ProceduralBuilding))]
public class ProceduralBuildingEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        ProceduralBuilding building = (ProceduralBuilding)target;
        
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.LabelField("Building Generation", UnityEditor.EditorStyles.boldLabel);
        
        if (GUILayout.Button("Generate Building"))
        {
            building.GenerateBuilding();
        }
        
        if (GUILayout.Button("Randomize Building"))
        {
            building.RandomizeBuilding();
        }
        
        UnityEditor.EditorGUILayout.Space();
        
        if (GUILayout.Button("Set Medieval Style"))
        {
            var parameters = building.GetParameters();
            parameters.buildingStyle = BuildingParameters.BuildingStyle.Medieval;
            parameters.roofType = BuildingParameters.RoofType.Peaked;
            parameters.hasChimney = true;
            building.SetParameters(parameters);
            building.GenerateBuilding();
        }
        
        if (GUILayout.Button("Set Fantasy Style"))
        {
            var parameters = building.GetParameters();
            parameters.buildingStyle = BuildingParameters.BuildingStyle.Fantasy;
            parameters.roofType = BuildingParameters.RoofType.Hip;
            parameters.hasBalcony = true;
            building.SetParameters(parameters);
            building.GenerateBuilding();
        }
    }
}
#endif