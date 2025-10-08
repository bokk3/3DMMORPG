using UnityEngine;

public class SimpleProceduralDemo : MonoBehaviour
{
    [Header("Demo Settings")]
    public bool generateOnStart = true;
    
    void Start()
    {
        if (generateOnStart)
        {
            GenerateSimpleVillage();
        }
    }
    
    void Update()
    {
        // Press R to regenerate
        if (Input.GetKeyDown(KeyCode.R))
        {
            RegenerateVillage();
        }
    }
    
    public void GenerateSimpleVillage()
    {
        // Clear existing objects
        ClearVillage();
        
        // Create terrain
        CreateTerrain();
        
        // Create some simple buildings
        CreateSimpleBuildings();
        
        // Create central square
        CreateCentralSquare();
        
        Debug.Log("✅ Simple village generated! Press R to regenerate.");
    }
    
    public void RegenerateVillage()
    {
        GenerateSimpleVillage();
        Debug.Log("🔄 Village regenerated!");
    }
    
    private void ClearVillage()
    {
        // Remove all children
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            if (Application.isPlaying)
                Destroy(transform.GetChild(i).gameObject);
            else
                DestroyImmediate(transform.GetChild(i).gameObject);
        }
    }
    
    private void CreateTerrain()
    {
        GameObject terrain = GameObject.CreatePrimitive(PrimitiveType.Plane);
        terrain.name = "Village Terrain";
        terrain.transform.parent = transform;
        terrain.transform.localPosition = Vector3.zero;
        terrain.transform.localScale = Vector3.one * 5f;
        
        // Green grass material
        Material grassMat = new Material(Shader.Find("Standard"));
        grassMat.color = new Color(0.3f, 0.6f, 0.2f);
        terrain.GetComponent<MeshRenderer>().material = grassMat;
    }
    
    private void CreateSimpleBuildings()
    {
        // Create 6 buildings in a circle
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 60f * Mathf.Deg2Rad;
            Vector3 position = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 15f;
            
            CreateSimpleBuilding(position, i);
        }
    }
    
    private void CreateSimpleBuilding(Vector3 position, int index)
    {
        GameObject building = new GameObject($"Building_{index}");
        building.transform.parent = transform;
        building.transform.localPosition = position;
        building.transform.localRotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
        
        // Create walls
        GameObject walls = GameObject.CreatePrimitive(PrimitiveType.Cube);
        walls.name = "Walls";
        walls.transform.parent = building.transform;
        walls.transform.localPosition = Vector3.up * 1.5f;
        walls.transform.localScale = new Vector3(4f, 3f, 4f);
        
        // Stone material
        Material stoneMat = new Material(Shader.Find("Standard"));
        stoneMat.color = new Color(0.7f, 0.7f, 0.7f);
        walls.GetComponent<MeshRenderer>().material = stoneMat;
        
        // Create roof
        GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        roof.name = "Roof";
        roof.transform.parent = building.transform;
        roof.transform.localPosition = Vector3.up * 3.2f;
        roof.transform.localScale = new Vector3(4.5f, 0.4f, 4.5f);
        
        // Red roof material
        Material roofMat = new Material(Shader.Find("Standard"));
        roofMat.color = new Color(0.6f, 0.3f, 0.2f);
        roof.GetComponent<MeshRenderer>().material = roofMat;
        
        // Create door
        GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "Door";
        door.transform.parent = building.transform;
        door.transform.localPosition = new Vector3(0, 1f, 2.1f);
        door.transform.localScale = new Vector3(0.8f, 2f, 0.1f);
        
        // Brown door material
        Material doorMat = new Material(Shader.Find("Standard"));
        doorMat.color = new Color(0.4f, 0.2f, 0.1f);
        door.GetComponent<MeshRenderer>().material = doorMat;
        
        // Create window
        GameObject window = GameObject.CreatePrimitive(PrimitiveType.Cube);
        window.name = "Window";
        window.transform.parent = building.transform;
        window.transform.localPosition = new Vector3(1.5f, 1.5f, 2.1f);
        window.transform.localScale = new Vector3(0.8f, 0.8f, 0.1f);
        
        // Blue window material
        Material windowMat = new Material(Shader.Find("Standard"));
        windowMat.color = new Color(0.7f, 0.9f, 1f, 0.5f);
        window.GetComponent<MeshRenderer>().material = windowMat;
    }
    
    private void CreateCentralSquare()
    {
        // Central square
        GameObject square = GameObject.CreatePrimitive(PrimitiveType.Cube);
        square.name = "Central Square";
        square.transform.parent = transform;
        square.transform.localPosition = Vector3.zero;
        square.transform.localScale = new Vector3(8f, 0.1f, 8f);
        
        // Gray cobblestone material
        Material cobbleMat = new Material(Shader.Find("Standard"));
        cobbleMat.color = new Color(0.6f, 0.6f, 0.6f);
        square.GetComponent<MeshRenderer>().material = cobbleMat;
        
        // Village well
        GameObject well = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        well.name = "Village Well";
        well.transform.parent = transform;
        well.transform.localPosition = Vector3.up * 0.5f;
        well.transform.localScale = new Vector3(1f, 1f, 1f);
        
        // Stone well material
        Material wellMat = new Material(Shader.Find("Standard"));
        wellMat.color = new Color(0.5f, 0.5f, 0.5f);
        well.GetComponent<MeshRenderer>().material = wellMat;
    }
    
    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 200, 100));
        GUILayout.BeginVertical("box");
        
        GUILayout.Label("🏰 Simple Village Demo");
        
        if (GUILayout.Button("🔄 Regenerate (R)"))
        {
            RegenerateVillage();
        }
        
        GUILayout.EndVertical();
        GUILayout.EndArea();
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(SimpleProceduralDemo))]
public class SimpleProceduralDemoEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        SimpleProceduralDemo demo = (SimpleProceduralDemo)target;
        
        UnityEditor.EditorGUILayout.Space();
        
        if (GUILayout.Button("Generate Village"))
        {
            demo.GenerateSimpleVillage();
        }
        
        if (GUILayout.Button("Regenerate Village"))
        {
            demo.RegenerateVillage(); 
        }
    }
}
#endif