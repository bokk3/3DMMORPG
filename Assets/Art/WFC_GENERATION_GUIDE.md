# 🌊 Wave Function Collapse for MMORPG Assets

## 🎯 **OVERVIEW: PATTERN-BASED GENERATION**

Wave Function Collapse (WFC) is an advanced procedural generation technique that creates complex, coherent structures by following simple adjacency rules.

---

## 🏗️ **HOW IT WORKS**

### **Core Concept**
1. **Define tile patterns** with connection rules
2. **Algorithm places tiles** while respecting rules
3. **Results in coherent structures** that follow architectural logic

### **For MMORPG Applications**
- **Building Interiors**: Rooms that make logical sense
- **Dungeon Layouts**: Corridors and chambers with proper connections
- **City Districts**: Streets and buildings with realistic layouts
- **Terrain Features**: Hills, valleys, and waterways that flow naturally

---

## 🏠 **BUILDING INTERIOR GENERATOR**

```csharp
using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class TileRule
{
    public GameObject tilePrefab;
    public string tileName;
    
    [Header("Connections (North, East, South, West)")]
    public string[] connections = new string[4];
    
    [Header("Constraints")]
    public bool isCorner = false;
    public bool isWall = false;
    public bool isFloor = true;
    public float weight = 1f; // Probability weight
}

public class WFCBuildingGenerator : MonoBehaviour
{
    [Header("Grid Settings")]
    public int gridWidth = 10;
    public int gridHeight = 10;
    public float tileSize = 2f;
    
    [Header("Tile Rules")]
    public TileRule[] tileRules;
    
    [Header("Generation")]
    public int maxIterations = 1000;
    public bool visualizeGeneration = false;
    
    private TileRule[,] grid;
    private List<TileRule>[,] possibilities;
    private System.Random random;
    
    public void GenerateBuilding(int seed = -1)
    {
        if (seed == -1) seed = System.Environment.TickCount;
        random = new System.Random(seed);
        
        InitializeGrid();
        
        for (int iteration = 0; iteration < maxIterations; iteration++)
        {
            if (IsComplete())
                break;
                
            Vector2Int cellToCollapse = FindLowestEntropyCell();
            if (cellToCollapse.x == -1)
                break;
                
            CollapseCell(cellToCollapse);
            Propagate(cellToCollapse);
            
            if (visualizeGeneration)
            {
                CreateVisualization();
                System.Threading.Thread.Sleep(100);
            }
        }
        
        CreateFinalStructure();
    }
    
    private void InitializeGrid()
    {
        grid = new TileRule[gridWidth, gridHeight];
        possibilities = new List<TileRule>[gridWidth, gridHeight];
        
        // Initialize all possibilities
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                possibilities[x, y] = new List<TileRule>(tileRules);
            }
        }
        
        // Set border constraints (walls)
        SetBorderConstraints();
    }
    
    private void SetBorderConstraints()
    {
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                bool isBorder = (x == 0 || x == gridWidth - 1 || y == 0 || y == gridHeight - 1);
                
                if (isBorder)
                {
                    // Only allow wall tiles on borders
                    possibilities[x, y].RemoveAll(rule => !rule.isWall);
                }
                else
                {
                    // Interior can be floors or furniture
                    possibilities[x, y].RemoveAll(rule => rule.isWall && !rule.isFloor);
                }
            }
        }
    }
    
    private Vector2Int FindLowestEntropyCell()
    {
        int minEntropy = int.MaxValue;
        List<Vector2Int> candidates = new List<Vector2Int>();
        
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                if (grid[x, y] != null) continue; // Already collapsed
                
                int entropy = possibilities[x, y].Count;
                
                if (entropy < minEntropy && entropy > 0)
                {
                    minEntropy = entropy;
                    candidates.Clear();
                    candidates.Add(new Vector2Int(x, y));
                }
                else if (entropy == minEntropy)
                {
                    candidates.Add(new Vector2Int(x, y));
                }
            }
        }
        
        if (candidates.Count == 0)
            return new Vector2Int(-1, -1);
            
        return candidates[random.Next(candidates.Count)];
    }
    
    private void CollapseCell(Vector2Int cell)
    {
        List<TileRule> options = possibilities[cell.x, cell.y];
        
        if (options.Count == 0)
        {
            Debug.LogError($"No valid options for cell {cell}");
            return;
        }
        
        // Weighted random selection
        float totalWeight = 0f;
        foreach (var option in options)
            totalWeight += option.weight;
            
        float randomValue = (float)random.NextDouble() * totalWeight;
        float currentWeight = 0f;
        
        foreach (var option in options)
        {
            currentWeight += option.weight;
            if (randomValue <= currentWeight)
            {
                grid[cell.x, cell.y] = option;
                break;
            }
        }
    }
    
    private void Propagate(Vector2Int startCell)
    {
        Queue<Vector2Int> propagationQueue = new Queue<Vector2Int>();
        propagationQueue.Enqueue(startCell);
        
        Vector2Int[] directions = {
            new Vector2Int(0, 1),  // North
            new Vector2Int(1, 0),  // East
            new Vector2Int(0, -1), // South
            new Vector2Int(-1, 0)  // West
        };
        
        while (propagationQueue.Count > 0)
        {
            Vector2Int current = propagationQueue.Dequeue();
            
            for (int dir = 0; dir < 4; dir++)
            {
                Vector2Int neighbor = current + directions[dir];
                
                if (!IsValidCell(neighbor) || grid[neighbor.x, neighbor.y] != null)
                    continue;
                    
                List<TileRule> validOptions = new List<TileRule>();
                
                foreach (var option in possibilities[neighbor.x, neighbor.y])
                {
                    if (IsValidConnection(current, neighbor, option, dir))
                    {
                        validOptions.Add(option);
                    }
                }
                
                if (validOptions.Count < possibilities[neighbor.x, neighbor.y].Count)
                {
                    possibilities[neighbor.x, neighbor.y] = validOptions;
                    propagationQueue.Enqueue(neighbor);
                }
            }
        }
    }
    
    private bool IsValidConnection(Vector2Int from, Vector2Int to, TileRule toRule, int direction)
    {
        TileRule fromRule = grid[from.x, from.y];
        if (fromRule == null) return true;
        
        // Check if connection strings match
        string fromConnection = fromRule.connections[direction];
        string toConnection = toRule.connections[(direction + 2) % 4]; // Opposite direction
        
        return fromConnection == toConnection;
    }
    
    private bool IsValidCell(Vector2Int cell)
    {
        return cell.x >= 0 && cell.x < gridWidth && cell.y >= 0 && cell.y < gridHeight;
    }
    
    private bool IsComplete()
    {
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                if (grid[x, y] == null)
                    return false;
            }
        }
        return true;
    }
    
    private void CreateFinalStructure()
    {
        // Clear existing structure
        foreach (Transform child in transform)
        {
            DestroyImmediate(child.gameObject);
        }
        
        // Instantiate final tiles
        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                if (grid[x, y] != null && grid[x, y].tilePrefab != null)
                {
                    Vector3 position = new Vector3(x * tileSize, 0, y * tileSize);
                    GameObject tile = Instantiate(grid[x, y].tilePrefab, position, Quaternion.identity, transform);
                    tile.name = $"{grid[x, y].tileName}_{x}_{y}";
                }
            }
        }
    }
    
    private void CreateVisualization()
    {
        // Optional: Create temporary visualization for debugging
        // This would show the generation process step by step
    }
}

#if UNITY_EDITOR
[UnityEditor.CustomEditor(typeof(WFCBuildingGenerator))]
public class WFCBuildingGeneratorEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        WFCBuildingGenerator generator = (WFCBuildingGenerator)target;
        
        if (GUILayout.Button("Generate Building"))
        {
            generator.GenerateBuilding();
        }
        
        if (GUILayout.Button("Generate with Random Seed"))
        {
            generator.GenerateBuilding(UnityEngine.Random.Range(0, 10000));
        }
    }
}
#endif
```

---

## 🏰 **DUNGEON GENERATOR USING WFC**

```csharp
using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class DungeonTile
{
    public GameObject prefab;
    public string name;
    
    [Header("Connections (NSEW)")]
    public bool[] openings = new bool[4]; // North, South, East, West
    
    [Header("Type")]
    public bool isEntrance = false;
    public bool isExit = false;
    public bool isTreasureRoom = false;
    public bool isBossRoom = false;
    public float spawnWeight = 1f;
}

public class DungeonWFCGenerator : MonoBehaviour
{
    [Header("Dungeon Parameters")]
    public int dungeonWidth = 15;
    public int dungeonHeight = 15;
    public int minRooms = 5;
    public int maxRooms = 12;
    
    [Header("Tile Set")]
    public DungeonTile[] dungeonTiles;
    
    [Header("Special Rooms")]
    public GameObject entrancePrefab;
    public GameObject exitPrefab;
    public GameObject treasureRoomPrefab;
    public GameObject bossRoomPrefab;
    
    private DungeonTile[,] dungeonGrid;
    private bool[,] isRoom;
    private List<Vector2Int> roomPositions;
    
    public void GenerateDungeon()
    {
        InitializeDungeon();
        GenerateRoomLayout();
        ConnectRooms();
        FillCorridors();
        PlaceSpecialRooms();
        InstantiateFinalDungeon();
    }
    
    private void InitializeDungeon()
    {
        dungeonGrid = new DungeonTile[dungeonWidth, dungeonHeight];
        isRoom = new bool[dungeonWidth, dungeonHeight];
        roomPositions = new List<Vector2Int>();
        
        // Clear existing dungeon
        foreach (Transform child in transform)
        {
            DestroyImmediate(child.gameObject);
        }
    }
    
    private void GenerateRoomLayout()
    {
        int roomCount = Random.Range(minRooms, maxRooms + 1);
        
        for (int i = 0; i < roomCount; i++)
        {
            Vector2Int roomPos = FindValidRoomPosition();
            if (roomPos.x != -1)
            {
                Vector2Int roomSize = new Vector2Int(
                    Random.Range(2, 5),
                    Random.Range(2, 5)
                );
                
                CreateRoom(roomPos, roomSize);
            }
        }
    }
    
    private Vector2Int FindValidRoomPosition()
    {
        int attempts = 100;
        
        for (int i = 0; i < attempts; i++)
        {
            int x = Random.Range(1, dungeonWidth - 4);
            int y = Random.Range(1, dungeonHeight - 4);
            
            Vector2Int size = new Vector2Int(Random.Range(2, 5), Random.Range(2, 5));
            
            if (CanPlaceRoom(new Vector2Int(x, y), size))
            {
                return new Vector2Int(x, y);
            }
        }
        
        return new Vector2Int(-1, -1);
    }
    
    private bool CanPlaceRoom(Vector2Int position, Vector2Int size)
    {
        // Check if room fits in dungeon bounds
        if (position.x + size.x >= dungeonWidth || position.y + size.y >= dungeonHeight)
            return false;
            
        // Check for overlap with existing rooms (with padding)
        for (int x = position.x - 1; x <= position.x + size.x; x++)
        {
            for (int y = position.y - 1; y <= position.y + size.y; y++)
            {
                if (x >= 0 && x < dungeonWidth && y >= 0 && y < dungeonHeight)
                {
                    if (isRoom[x, y])
                        return false;
                }
            }
        }
        
        return true;
    }
    
    private void CreateRoom(Vector2Int position, Vector2Int size)
    {
        for (int x = position.x; x < position.x + size.x; x++)
        {
            for (int y = position.y; y < position.y + size.y; y++)
            {
                isRoom[x, y] = true;
            }
        }
        
        // Add room center to list
        Vector2Int center = new Vector2Int(
            position.x + size.x / 2,
            position.y + size.y / 2
        );
        roomPositions.Add(center);
    }
    
    private void ConnectRooms()
    {
        // Connect each room to nearest room with L-shaped corridors
        for (int i = 0; i < roomPositions.Count - 1; i++)
        {
            Vector2Int roomA = roomPositions[i];
            Vector2Int roomB = roomPositions[i + 1];
            
            CreateLShapedCorridor(roomA, roomB);
        }
        
        // Connect first and last room to create loops
        if (roomPositions.Count > 2)
        {
            CreateLShapedCorridor(roomPositions[0], roomPositions[roomPositions.Count - 1]);
        }
    }
    
    private void CreateLShapedCorridor(Vector2Int start, Vector2Int end)
    {
        Vector2Int current = start;
        Vector2Int target = end;
        
        // Move horizontally first
        while (current.x != target.x)
        {
            current.x += (target.x > current.x) ? 1 : -1;
            if (!isRoom[current.x, current.y])
            {
                isRoom[current.x, current.y] = true;
            }
        }
        
        // Then move vertically
        while (current.y != target.y)
        {
            current.y += (target.y > current.y) ? 1 : -1;
            if (!isRoom[current.x, current.y])
            {
                isRoom[current.x, current.y] = true;
            }
        }
    }
    
    private void FillCorridors()
    {
        // Use WFC to fill in appropriate corridor tiles
        for (int x = 0; x < dungeonWidth; x++)
        {
            for (int y = 0; y < dungeonHeight; y++)
            {
                if (isRoom[x, y] && dungeonGrid[x, y] == null)
                {
                    DungeonTile appropriateTile = FindBestTileForPosition(x, y);
                    dungeonGrid[x, y] = appropriateTile;
                }
            }
        }
    }
    
    private DungeonTile FindBestTileForPosition(int x, int y)
    {
        bool[] requiredOpenings = new bool[4];
        
        // North
        requiredOpenings[0] = (y + 1 < dungeonHeight && isRoom[x, y + 1]);
        // South  
        requiredOpenings[1] = (y - 1 >= 0 && isRoom[x, y - 1]);
        // East
        requiredOpenings[2] = (x + 1 < dungeonWidth && isRoom[x + 1, y]);
        // West
        requiredOpenings[3] = (x - 1 >= 0 && isRoom[x - 1, y]);
        
        List<DungeonTile> validTiles = new List<DungeonTile>();
        
        foreach (var tile in dungeonTiles)
        {
            bool isValid = true;
            for (int i = 0; i < 4; i++)
            {
                if (requiredOpenings[i] && !tile.openings[i])
                {
                    isValid = false;
                    break;
                }
            }
            
            if (isValid)
                validTiles.Add(tile);
        }
        
        if (validTiles.Count == 0)
            return dungeonTiles[0]; // Fallback
            
        // Weighted selection
        float totalWeight = 0f;
        foreach (var tile in validTiles)
            totalWeight += tile.spawnWeight;
            
        float randomValue = Random.Range(0f, totalWeight);
        float currentWeight = 0f;
        
        foreach (var tile in validTiles)
        {
            currentWeight += tile.spawnWeight;
            if (randomValue <= currentWeight)
                return tile;
        }
        
        return validTiles[0];
    }
    
    private void PlaceSpecialRooms()
    {
        if (roomPositions.Count < 2) return;
        
        // Entrance at first room
        Vector2Int entrance = roomPositions[0];
        dungeonGrid[entrance.x, entrance.y] = new DungeonTile { prefab = entrancePrefab, name = "Entrance" };
        
        // Exit at last room
        Vector2Int exit = roomPositions[roomPositions.Count - 1];
        dungeonGrid[exit.x, exit.y] = new DungeonTile { prefab = exitPrefab, name = "Exit" };
        
        // Random treasure and boss rooms
        if (roomPositions.Count > 3)
        {
            Vector2Int treasurePos = roomPositions[Random.Range(1, roomPositions.Count - 1)];
            dungeonGrid[treasurePos.x, treasurePos.y] = new DungeonTile { prefab = treasureRoomPrefab, name = "Treasure" };
        }
        
        if (roomPositions.Count > 4)
        {
            Vector2Int bossPos = roomPositions[Random.Range(1, roomPositions.Count - 1)];
            if (bossPos != dungeonGrid[treasurePos.x, treasurePos.y])
            {
                dungeonGrid[bossPos.x, bossPos.y] = new DungeonTile { prefab = bossRoomPrefab, name = "Boss" };
            }
        }
    }
    
    private void InstantiateFinalDungeon()
    {
        for (int x = 0; x < dungeonWidth; x++)
        {
            for (int y = 0; y < dungeonHeight; y++)
            {
                if (dungeonGrid[x, y] != null && dungeonGrid[x, y].prefab != null)
                {
                    Vector3 position = new Vector3(x * 4f, 0, y * 4f);
                    GameObject tile = Instantiate(dungeonGrid[x, y].prefab, position, Quaternion.identity, transform);
                    tile.name = $"{dungeonGrid[x, y].name}_{x}_{y}";
                }
            }
        }
    }
}
```

This WFC approach creates coherent, logical dungeons that feel hand-crafted but are infinitely variable!

---

## 🎯 **RECOMMENDATION**

For your MMORPG, I'd suggest starting with the **basic procedural building generation** first, then adding WFC for dungeons and interiors later. The procedural approach gives you:

1. **Immediate results** - Working village in hours
2. **Infinite content** - Never run out of areas to explore  
3. **Perfect for MMORPGs** - Generate new zones on demand
4. **No art skills needed** - Pure programming
5. **Performance optimized** - Exact poly counts

**Want to pivot to procedural generation instead of manual Blender work?** 🤖🏰