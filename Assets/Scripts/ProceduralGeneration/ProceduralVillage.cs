using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class VillageParameters
{
    [Header("Village Layout")]
    public float villageRadius = 25f;
    public int minBuildings = 8;
    public int maxBuildings = 15;
    public float minBuildingDistance = 4f;
    public bool generateCentralSquare = true;
    public float centralSquareSize = 8f;
    
    [Header("Road System")]
    public bool generateRoads = true;
    public float roadWidth = 2f;
    public Material roadMaterial;
    
    [Header("Props and Decoration")]
    public int lampPostCount = 5;
    public int wellCount = 1;
    public int treeCount = 10;
    public int barrelCount = 8;
    public int crateCount = 6;
    
    [Header("Terrain")]
    public bool generateTerrain = true;
    public float terrainSize = 60f;
    public Material grassMaterial;
    
    [Header("Building Styles")]
    public BuildingParameters[] buildingPresets;
    
    [Header("Randomization")]
    public int villageSeed = -1;
    [Range(0f, 1f)]
    public float buildingVariation = 0.3f;
}

public class ProceduralVillage : MonoBehaviour
{
    [SerializeField] private VillageParameters parameters = new VillageParameters();
    
    private System.Random random;
    private List<Vector3> buildingPositions = new List<Vector3>();
    private List<GameObject> generatedObjects = new List<GameObject>();
    
    void Start()
    {
        if (Application.isPlaying)
        {
            GenerateVillage();
        }
    }
    
    public void GenerateVillage()
    {
        InitializeRandom();
        ClearExistingVillage();
        
        // Generate village components in order
        if (parameters.generateTerrain)
            CreateTerrain();
            
        if (parameters.generateCentralSquare)
            CreateCentralSquare();
            
        PlaceBuildings();
        
        if (parameters.generateRoads)
            CreateRoadNetwork();
            
        AddVillageProps();
        AddVegetation();
        
        Debug.Log($"Generated village with {buildingPositions.Count} buildings");
    }
    
    private void InitializeRandom()
    {
        int seed = parameters.villageSeed == -1 ? System.Environment.TickCount : parameters.villageSeed;
        random = new System.Random(seed);
    }
    
    private void ClearExistingVillage()
    {
        // Clear previously generated objects
        foreach (GameObject obj in generatedObjects)
        {
            if (obj != null)
            {
                if (Application.isPlaying)
                    Destroy(obj);
                else
                    DestroyImmediate(obj);
            }
        }
        generatedObjects.Clear();
        
        // Clear direct children
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }
        
        buildingPositions.Clear();
    }
    
    private void CreateTerrain()
    {
        GameObject terrain = GameObject.CreatePrimitive(PrimitiveType.Plane);
        terrain.name = "Village Terrain";
        terrain.transform.parent = transform;
        terrain.transform.localPosition = Vector3.zero;
        terrain.transform.localScale = Vector3.one * (parameters.terrainSize / 10f);
        
        // Apply grass material or create default
        if (parameters.grassMaterial != null)
        {
            terrain.GetComponent<MeshRenderer>().material = parameters.grassMaterial;
        }
        else
        {
            Material grassMat = new Material(Shader.Find("Standard"));
            grassMat.color = new Color(0.3f, 0.6f, 0.2f);
            terrain.GetComponent<MeshRenderer>().material = grassMat;
        }
        
        generatedObjects.Add(terrain);
    }
    
    private void CreateCentralSquare()
    {
        GameObject square = GameObject.CreatePrimitive(PrimitiveType.Cube);
        square.name = "Central Square";
        square.transform.parent = transform;
        square.transform.localPosition = Vector3.zero;
        square.transform.localScale = new Vector3(parameters.centralSquareSize, 0.1f, parameters.centralSquareSize);
        
        // Cobblestone material
        Material cobbleMaterial = parameters.roadMaterial;
        if (cobbleMaterial == null)
        {
            cobbleMaterial = new Material(Shader.Find("Standard"));
            cobbleMaterial.color = new Color(0.6f, 0.6f, 0.6f);
        }
        square.GetComponent<MeshRenderer>().material = cobbleMaterial;
        
        // Add village well in center
        CreateVillageWell(Vector3.zero);
        
        generatedObjects.Add(square);
    }
    
    private void CreateVillageWell(Vector3 position)
    {
        GameObject well = new GameObject("Village Well");
        well.transform.parent = transform;
        well.transform.localPosition = position;
        
        // Well base
        GameObject wellBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        wellBase.name = "Well Base";
        wellBase.transform.parent = well.transform;
        wellBase.transform.localPosition = Vector3.up * 0.3f;
        wellBase.transform.localScale = new Vector3(1.5f, 0.6f, 1.5f);
        
        // Stone material
        Material stoneMat = new Material(Shader.Find("Standard"));
        stoneMat.color = new Color(0.5f, 0.5f, 0.5f);
        wellBase.GetComponent<MeshRenderer>().material = stoneMat;
        
        // Well roof support posts
        for (int i = 0; i < 4; i++)
        {
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            post.name = $"Well Post {i}";
            post.transform.parent = well.transform;
            
            float angle = i * 90f * Mathf.Deg2Rad;
            Vector3 postPos = new Vector3(Mathf.Cos(angle), 1.5f, Mathf.Sin(angle)) * 0.8f;
            post.transform.localPosition = postPos;
            post.transform.localScale = new Vector3(0.1f, 3f, 0.1f);
            
            // Wood material
            Material woodMat = new Material(Shader.Find("Standard"));
            woodMat.color = new Color(0.4f, 0.2f, 0.1f);
            post.GetComponent<MeshRenderer>().material = woodMat;
        }
        
        // Well roof
        GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roof.name = "Well Roof";
        roof.transform.parent = well.transform;
        roof.transform.localPosition = Vector3.up * 3f;
        roof.transform.localScale = new Vector3(2.2f, 0.2f, 2.2f);
        
        Material roofMat = new Material(Shader.Find("Standard"));
        roofMat.color = new Color(0.6f, 0.3f, 0.2f);
        roof.GetComponent<MeshRenderer>().material = roofMat;
        
        generatedObjects.Add(well);
    }
    
    private void PlaceBuildings()
    {
        int buildingCount = random.Next(parameters.minBuildings, parameters.maxBuildings + 1);
        
        for (int i = 0; i < buildingCount; i++)
        {
            Vector3 position = FindValidBuildingPosition();
            if (position != Vector3.zero)
            {
                CreateBuildingAtPosition(position, i);
                buildingPositions.Add(position);
            }
        }
    }
    
    private Vector3 FindValidBuildingPosition()
    {
        int maxAttempts = 100;
        
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            // Generate position in village radius but outside central square
            Vector2 randomPoint = Random.insideUnitCircle * parameters.villageRadius;
            Vector3 position = new Vector3(randomPoint.x, 0, randomPoint.y);
            
            // Ensure minimum distance from center (central square)
            float distanceFromCenter = Vector3.Distance(position, Vector3.zero);
            if (distanceFromCenter < (parameters.centralSquareSize / 2f + 3f))
                continue;
                
            // Check distance from other buildings
            bool validPosition = true;
            foreach (Vector3 existingPos in buildingPositions)
            {
                if (Vector3.Distance(position, existingPos) < parameters.minBuildingDistance)
                {
                    validPosition = false;
                    break;
                }
            }
            
            if (validPosition)
                return position;
        }
        
        return Vector3.zero; // Failed to find valid position
    }
    
    private void CreateBuildingAtPosition(Vector3 position, int buildingIndex)
    {
        GameObject buildingObj = new GameObject($"Village_Building_{buildingIndex}");
        buildingObj.transform.parent = transform;
        buildingObj.transform.localPosition = position;
        
        // Add ProceduralBuilding component
        ProceduralBuilding building = buildingObj.AddComponent<ProceduralBuilding>();
        
        // Select random building preset or create varied parameters
        BuildingParameters buildingParams = GetBuildingParameters(buildingIndex);
        building.SetParameters(buildingParams);
        
        // Random rotation
        buildingObj.transform.localRotation = Quaternion.Euler(0, random.Next(0, 4) * 90f, 0);
        
        // Generate the building
        building.GenerateBuilding();
        
        generatedObjects.Add(buildingObj);
    }
    
    private BuildingParameters GetBuildingParameters(int buildingIndex)
    {
        BuildingParameters param;
        
        // Use preset if available, otherwise create default
        if (parameters.buildingPresets != null && parameters.buildingPresets.Length > 0)
        {
            param = parameters.buildingPresets[random.Next(parameters.buildingPresets.Length)];
        }
        else
        {
            param = new BuildingParameters();
        }
        
        // Apply variation
        if (parameters.buildingVariation > 0)
        {
            param.width *= (1f + RandomRange(-parameters.buildingVariation, parameters.buildingVariation));
            param.depth *= (1f + RandomRange(-parameters.buildingVariation, parameters.buildingVariation));
            param.wallHeight *= (1f + RandomRange(-parameters.buildingVariation * 0.5f, parameters.buildingVariation * 0.5f));
            
            // Randomly assign features
            param.hasChimney = random.NextDouble() < 0.7f;
            param.hasBalcony = random.NextDouble() < 0.3f;
            param.hasSecondFloor = random.NextDouble() < 0.2f;
            
            param.windowCount = random.Next(1, 6);
            param.doorCount = random.Next(1, 3);
            
            // Vary roof type
            if (random.NextDouble() < 0.3f)
            {
                System.Array roofTypes = System.Enum.GetValues(typeof(BuildingParameters.RoofType));
                param.roofType = (BuildingParameters.RoofType)roofTypes.GetValue(random.Next(roofTypes.Length));
            }
        }
        
        return param;
    }
    
    private void CreateRoadNetwork()
    {
        // Create main roads from central square to each building
        Vector3 centerPos = Vector3.zero;
        
        foreach (Vector3 buildingPos in buildingPositions)
        {
            CreateRoad(centerPos, buildingPos);
        }
        
        // Create some connecting roads between nearby buildings
        CreateConnectingRoads();
    }
    
    private void CreateRoad(Vector3 start, Vector3 end)
    {
        Vector3 direction = (end - start);
        float distance = direction.magnitude;
        direction.Normalize();
        
        // Create road segments
        int segments = Mathf.CeilToInt(distance / 2f); // 2 unit segments
        
        for (int i = 0; i < segments; i++)
        {
            GameObject roadSegment = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roadSegment.name = "Road Segment";
            roadSegment.transform.parent = transform;
            
            Vector3 segmentPos = start + direction * (i * 2f + 1f);
            segmentPos.y = 0.02f; // Slightly above ground
            roadSegment.transform.localPosition = segmentPos;
            
            roadSegment.transform.LookAt(end);
            roadSegment.transform.localScale = new Vector3(parameters.roadWidth, 0.04f, 2f);
            
            // Apply road material
            if (parameters.roadMaterial != null)
            {
                roadSegment.GetComponent<MeshRenderer>().material = parameters.roadMaterial;
            }
            else
            {
                Material dirtMat = new Material(Shader.Find("Standard"));
                dirtMat.color = new Color(0.6f, 0.4f, 0.2f);
                roadSegment.GetComponent<MeshRenderer>().material = dirtMat;
            }
            
            generatedObjects.Add(roadSegment);
        }
    }
    
    private void CreateConnectingRoads()
    {
        // Connect nearby buildings with secondary roads
        for (int i = 0; i < buildingPositions.Count; i++)
        {
            for (int j = i + 1; j < buildingPositions.Count; j++)
            {
                float distance = Vector3.Distance(buildingPositions[i], buildingPositions[j]);
                
                // Only connect buildings that are reasonably close
                if (distance < parameters.villageRadius * 0.4f && random.NextDouble() < 0.3f)
                {
                    CreateRoad(buildingPositions[i], buildingPositions[j]);
                }
            }
        }
    }
    
    private void AddVillageProps()
    {
        // Add lamp posts along roads
        AddLampPosts();
        
        // Add barrels and crates near buildings
        AddContainers();
        
        // Add decorative elements
        AddDecorations();
    }
    
    private void AddLampPosts()
    {
        for (int i = 0; i < parameters.lampPostCount; i++)
        {
            Vector3 position = GetRandomPositionNearRoad();
            if (position != Vector3.zero)
            {
                CreateLampPost(position);
            }
        }
    }
    
    private Vector3 GetRandomPositionNearRoad()
    {
        // Find a position near a building but not too close
        if (buildingPositions.Count == 0) return Vector3.zero;
        
        Vector3 buildingPos = buildingPositions[random.Next(buildingPositions.Count)];
        Vector2 randomOffset = Random.insideUnitCircle * 3f;
        
        Vector3 position = buildingPos + new Vector3(randomOffset.x, 0, randomOffset.y);
        
        // Make sure it's not too close to any building
        foreach (Vector3 bPos in buildingPositions)
        {
            if (Vector3.Distance(position, bPos) < 2f)
                return Vector3.zero;
        }
        
        return position;
    }
    
    private void CreateLampPost(Vector3 position)
    {
        GameObject lampPost = new GameObject("Lamp Post");
        lampPost.transform.parent = transform;
        lampPost.transform.localPosition = position;
        
        // Post
        GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        post.name = "Post";
        post.transform.parent = lampPost.transform;
        post.transform.localPosition = Vector3.up * 2f;
        post.transform.localScale = new Vector3(0.1f, 4f, 0.1f);
        
        Material postMat = new Material(Shader.Find("Standard"));
        postMat.color = new Color(0.3f, 0.3f, 0.3f);
        post.GetComponent<MeshRenderer>().material = postMat;
        
        // Lantern
        GameObject lantern = GameObject.CreatePrimitive(PrimitiveType.Cube);
        lantern.name = "Lantern";
        lantern.transform.parent = lampPost.transform;
        lantern.transform.localPosition = Vector3.up * 3.8f;
        lantern.transform.localScale = new Vector3(0.3f, 0.4f, 0.3f);
        
        Material lanternMat = new Material(Shader.Find("Standard"));
        lanternMat.color = new Color(1f, 0.8f, 0.6f);
        lanternMat.EnableKeyword("_EMISSION");
        lanternMat.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.4f) * 0.5f);
        lantern.GetComponent<MeshRenderer>().material = lanternMat;
        
        // Add light component for nighttime illumination
        Light light = lantern.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.8f, 0.6f);
        light.intensity = 2f;
        light.range = 8f;
        
        generatedObjects.Add(lampPost);
    }
    
    private void AddContainers()
    {
        // Add barrels
        for (int i = 0; i < parameters.barrelCount; i++)
        {
            Vector3 position = GetRandomPositionNearBuilding();
            if (position != Vector3.zero)
            {
                CreateBarrel(position);
            }
        }
        
        // Add crates
        for (int i = 0; i < parameters.crateCount; i++)
        {
            Vector3 position = GetRandomPositionNearBuilding();
            if (position != Vector3.zero)
            {
                CreateCrate(position);
            }
        }
    }
    
    private Vector3 GetRandomPositionNearBuilding()
    {
        if (buildingPositions.Count == 0) return Vector3.zero;
        
        Vector3 buildingPos = buildingPositions[random.Next(buildingPositions.Count)];
        Vector2 randomOffset = Random.insideUnitCircle * 2.5f;
        
        return buildingPos + new Vector3(randomOffset.x, 0, randomOffset.y);
    }
    
    private void CreateBarrel(Vector3 position)
    {
        GameObject barrel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        barrel.name = "Barrel";
        barrel.transform.parent = transform;
        barrel.transform.localPosition = position + Vector3.up * 0.5f;
        barrel.transform.localScale = new Vector3(0.6f, 1f, 0.6f);
        barrel.transform.localRotation = Quaternion.Euler(0, random.Next(0, 360), 0);
        
        Material barrelMat = new Material(Shader.Find("Standard"));
        barrelMat.color = new Color(0.4f, 0.2f, 0.1f);
        barrel.GetComponent<MeshRenderer>().material = barrelMat;
        
        generatedObjects.Add(barrel);
    }
    
    private void CreateCrate(Vector3 position)
    {
        GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        crate.name = "Crate";
        crate.transform.parent = transform;
        crate.transform.localPosition = position + Vector3.up * 0.4f;
        crate.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
        crate.transform.localRotation = Quaternion.Euler(0, random.Next(0, 360), RandomRange(-5f, 5f));
        
        Material crateMat = new Material(Shader.Find("Standard"));
        crateMat.color = new Color(0.5f, 0.3f, 0.2f);
        crate.GetComponent<MeshRenderer>().material = crateMat;
        
        generatedObjects.Add(crate);
    }
    
    private void AddDecorations()
    {
        // Add some random decorative elements
        int decorationCount = random.Next(3, 8);
        
        for (int i = 0; i < decorationCount; i++)
        {
            Vector3 position = GetRandomDecorationPosition();
            if (position != Vector3.zero)
            {
                CreateRandomDecoration(position);
            }
        }
    }
    
    private Vector3 GetRandomDecorationPosition()
    {
        // Random position in village area
        Vector2 randomPoint = Random.insideUnitCircle * parameters.villageRadius * 0.8f;
        Vector3 position = new Vector3(randomPoint.x, 0, randomPoint.y);
        
        // Make sure it's not too close to buildings
        foreach (Vector3 buildingPos in buildingPositions)
        {
            if (Vector3.Distance(position, buildingPos) < 2.5f)
                return Vector3.zero;
        }
        
        return position;
    }
    
    private void CreateRandomDecoration(Vector3 position)
    {
        int decorationType = random.Next(0, 3);
        
        switch (decorationType)
        {
            case 0: // Stone
                CreateStone(position);
                break;
            case 1: // Flower patch
                CreateFlowerPatch(position);
                break;
            case 2: // Small fence
                CreateFence(position);
                break;
        }
    }
    
    private void CreateStone(Vector3 position)
    {
        GameObject stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        stone.name = "Decorative Stone";
        stone.transform.parent = transform;
        stone.transform.localPosition = position;
        stone.transform.localScale = Vector3.one * RandomRange(0.3f, 0.8f);
        
        Material stoneMat = new Material(Shader.Find("Standard"));
        stoneMat.color = new Color(0.6f, 0.6f, 0.6f);
        stone.GetComponent<MeshRenderer>().material = stoneMat;
        
        generatedObjects.Add(stone);
    }
    
    private void CreateFlowerPatch(Vector3 position)
    {
        GameObject flowerPatch = new GameObject("Flower Patch");
        flowerPatch.transform.parent = transform;
        flowerPatch.transform.localPosition = position;
        
        // Create several small flowers
        for (int i = 0; i < 5; i++)
        {
            GameObject flower = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flower.name = "Flower";
            flower.transform.parent = flowerPatch.transform;
            
            Vector2 offset = Random.insideUnitCircle * 0.5f;
            flower.transform.localPosition = new Vector3(offset.x, 0.1f, offset.y);
            flower.transform.localScale = Vector3.one * 0.1f;
            
            // Random flower colors
            Material flowerMat = new Material(Shader.Find("Standard"));
            Color[] flowerColors = {
                Color.red, Color.yellow, Color.blue, Color.magenta, Color.white
            };
            flowerMat.color = flowerColors[random.Next(flowerColors.Length)];
            flower.GetComponent<MeshRenderer>().material = flowerMat;
        }
        
        generatedObjects.Add(flowerPatch);
    }
    
    private void CreateFence(Vector3 position)
    {
        GameObject fence = new GameObject("Decorative Fence");
        fence.transform.parent = transform;
        fence.transform.localPosition = position;
        
        // Create fence posts
        for (int i = 0; i < 3; i++)
        {
            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Fence Post";
            post.transform.parent = fence.transform;
            post.transform.localPosition = new Vector3(i * 0.8f - 0.8f, 0.5f, 0);
            post.transform.localScale = new Vector3(0.1f, 1f, 0.1f);
            
            Material woodMat = new Material(Shader.Find("Standard"));
            woodMat.color = new Color(0.4f, 0.2f, 0.1f);
            post.GetComponent<MeshRenderer>().material = woodMat;
        }
        
        // Fence rails
        for (int i = 0; i < 2; i++)
        {
            GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rail.name = "Fence Rail";
            rail.transform.parent = fence.transform;
            rail.transform.localPosition = new Vector3(-0.4f, 0.3f + i * 0.4f, 0);
            rail.transform.localScale = new Vector3(1.6f, 0.05f, 0.05f);
            
            Material woodMat = new Material(Shader.Find("Standard"));
            woodMat.color = new Color(0.4f, 0.2f, 0.1f);
            rail.GetComponent<MeshRenderer>().material = woodMat;
        }
        
        generatedObjects.Add(fence);
    }
    
    private void AddVegetation()
    {
        // Add trees around the village perimeter
        for (int i = 0; i < parameters.treeCount; i++)
        {
            Vector3 position = GetTreePosition();
            if (position != Vector3.zero)
            {
                CreateSimpleTree(position);
            }
        }
    }
    
    private Vector3 GetTreePosition()
    {
        // Place trees around the village perimeter
        Vector2 randomDirection = Random.insideUnitCircle.normalized;
        float distance = RandomRange(parameters.villageRadius * 0.7f, parameters.villageRadius * 1.2f);
        
        Vector3 position = new Vector3(randomDirection.x, 0, randomDirection.y) * distance;
        
        return position;
    }
    
    private void CreateSimpleTree(Vector3 position)
    {
        GameObject tree = new GameObject("Tree");
        tree.transform.parent = transform;
        tree.transform.localPosition = position;
        
        // Trunk
        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.parent = tree.transform;
        trunk.transform.localPosition = Vector3.up * 1.5f;
        trunk.transform.localScale = new Vector3(0.3f, 3f, 0.3f);
        
        Material trunkMat = new Material(Shader.Find("Standard"));
        trunkMat.color = new Color(0.3f, 0.2f, 0.1f);
        trunk.GetComponent<MeshRenderer>().material = trunkMat;
        
        // Foliage
        GameObject foliage = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        foliage.name = "Foliage";
        foliage.transform.parent = tree.transform;
        foliage.transform.localPosition = Vector3.up * 4f;
        foliage.transform.localScale = Vector3.one * RandomRange(2f, 3.5f);
        
        Material leafMat = new Material(Shader.Find("Standard"));
        leafMat.color = new Color(0.2f, 0.6f, 0.3f);
        foliage.GetComponent<MeshRenderer>().material = leafMat;
        
        generatedObjects.Add(tree);
    }
    
    // Utility methods
    private float RandomRange(float min, float max)
    {
        return (float)(random.NextDouble() * (max - min) + min);
    }
    
    // Public methods
    public void SetVillageSeed(int seed)
    {
        parameters.villageSeed = seed;
    }
    
    public VillageParameters GetParameters()
    {
        return parameters;
    }
    
    public void SetParameters(VillageParameters newParams)
    {
        parameters = newParams;
    }
    
    public void RandomizeVillage()
    {
        parameters.villageSeed = System.Environment.TickCount;
        GenerateVillage();
    }
    
    public List<Vector3> GetBuildingPositions()
    {
        return new List<Vector3>(buildingPositions);
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(ProceduralVillage))]
public class ProceduralVillageEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        ProceduralVillage village = (ProceduralVillage)target;
        
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.LabelField("Village Generation", UnityEditor.EditorStyles.boldLabel);
        
        if (GUILayout.Button("Generate Village"))
        {
            village.GenerateVillage();
        }
        
        if (GUILayout.Button("Randomize Village"))
        {
            village.RandomizeVillage();
        }
        
        UnityEditor.EditorGUILayout.Space();
        
        if (GUILayout.Button("Small Village"))
        {
            var parameters = village.GetParameters();
            parameters.minBuildings = 5;
            parameters.maxBuildings = 8;
            parameters.villageRadius = 18f;
            village.SetParameters(parameters);
            village.GenerateVillage();
        }
        
        if (GUILayout.Button("Large Village"))
        {
            var parameters = village.GetParameters();
            parameters.minBuildings = 12;
            parameters.maxBuildings = 20;
            parameters.villageRadius = 35f;
            village.SetParameters(parameters);
            village.GenerateVillage();
        }
        
        UnityEditor.EditorGUILayout.Space();
        UnityEditor.EditorGUILayout.LabelField($"Current Buildings: {village.GetBuildingPositions().Count}");
    }
}
#endif