using ListExtensions;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using Unity.Burst.CompilerServices;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.Assertions;

public class TileManager : MonoBehaviour
{
    [SerializeField] private GameObject tilePrefab;
    [SerializeField] private List<HexStuff> hexTiles = new List<HexStuff>();
    [SerializeField] private List<Vector2> placeNodeVertexPositions = new List<Vector2>();
    [SerializeField] private List<GameObject> placeNodes = new List<GameObject>();
    [SerializeField] private int mapSize = 3;
    private int numOfTiles;
    [SerializeField] private List<Resource> tileResourceList = new List<Resource>();
    [SerializeField] private List<int> diceNumberList = new List<int>();

    [SerializeField] private MapInfo mapInfo;

    public float minX = 0f;
    public float maxX = 0f;
    public float minY = 0f;
    public float maxY = 0f;

    private bool hasInitialised = false;

    // this is dependent on Unity's tag system
    // DO NOT CHANGE UNLESS YOU KNOW WHAT YOU ARE DOING
    public const string PLACE_NODE = "Place Node";

    // this is used to structure our 2D elements vertically, for raycasting purposes
    // further along the array is further from the camera or "below" the ones above
    private readonly int[] Z_ORDER = new int[20] { 0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19 };

    /// <summary>
    /// Creates a new board from scratch
    /// </summary>
    public void CreateNew(ResourceGenSetting resourceGenSetting)
    {
        if (hasInitialised)
        {
            Debug.Log("Tried to create new but map is already initialised");
            return;
        }

        numOfTiles = CalculateNumTiles(mapSize);

        tileResourceList = CalculateResourceQuantities(numOfTiles);

        diceNumberList = CalculateDiceNumbers(resourceGenSetting, numOfTiles);

        int hexIndex = 0;

        int r;
        //tiles must follow constraint q + s - r = 0
        //therefore r = q + s
        for (int q = mapSize; q > -(mapSize + 1); q--)
        {
            for (int s = -mapSize; s < (mapSize + 1); s++)
            {
                r = q + s;

                //this stops the rhombus shape from happening
                if (r <= mapSize && r >= -mapSize)
                {
                    HexStuff tile = CreateTileAt(hexIndex, q, s, r);
                    hexTiles.Add(tile);

                    Vector2[] hexVertPos = CalculateVertexPositions(tile);

                    List<Vector2> remainder;

                    // fyi AddRangeUnique is a custom function made by ME, check out ListExtensions for more info
                    placeNodeVertexPositions.AddRangeUnique(hexVertPos, out remainder);
                    
                    List<Vector2> uniquePositions = new List<Vector2>(hexVertPos);

                    // just to explain a little bit about what we are doing here:
                    // Because we are using triangle colliders that either need to be rotated up or down,
                    // we need some way of knowing the hex corner index of each position of our soon-to-be
                    // triangle colliders. This is because across hexes the orientation is consistent,
                    // evens are down and odds are up. Now, when we remove the remainder values to finalise
                    // our uniquePositions, we are losing that positional information which was stored by the
                    // index positions of each entry, so we need to record that information prior to performing
                    // the removal. Then we pass that information to CreatePlaceNodes so that it can know which 
                    // way to rotate each of the triangle colliders it makes.
                    List<int> remainderIndices = uniquePositions.FindAllIndex(remainder);
                    List<int> uniqueIndices = new List<int>();
                    for (int i = 0; i < 6; i++)
                        if (!remainderIndices.Contains(i))
                            uniqueIndices.Add(i);

                    uniquePositions.RemoveAllValues(remainder);
                    placeNodes.AddRange(CreatePlaceNodes(uniquePositions, uniqueIndices));
                    
                    hexIndex++;
                }
            }
        }

        hasInitialised = true;
    }

    /// <summary>
    /// Creates from another board
    /// </summary>
    public void CopyCreate(MapInfo mapInfo)
    {
        if (hasInitialised)
        {
            Debug.Log("Tried to copy create but map is already initialised");
            return;
        }

        //tileResourceList.AddRange(mapInfo.TileResourceList);
        for (int i = 0; i < mapInfo.tileResourceList.Length; i++)
        {
            tileResourceList.Add(mapInfo.tileResourceList[i]);
        }

        diceNumberList.AddRange(mapInfo.diceNumberList);

        for (int hexIndex = 0; hexIndex < mapInfo.hexCoords.Length; hexIndex++)
        {
            hexTiles.Add(CreateTileAt(hexIndex, mapInfo.hexCoords[hexIndex].x, mapInfo.hexCoords[hexIndex].y, mapInfo.hexCoords[hexIndex].z));
        }

        hasInitialised = true;

        this.mapInfo = mapInfo;
    }

    /// <summary>
    /// Fetches all of the information about the current map and returns as a single struct
    /// </summary>
    public MapInfo GetMapInfo()
    {
        MapInfo mapInfo = new MapInfo();
        mapInfo.AddHexCoordinates(hexTiles);
        mapInfo.AddResourceList(tileResourceList);
        mapInfo.AddDiceNumberList(diceNumberList);
        mapInfo.AddPeripheralInfo(mapSize, numOfTiles);
        return mapInfo;
    }

    /// <summary>
    /// Calculates the number of tiles for a hex board
    /// </summary>
    int CalculateNumTiles(int mapSize)
    {
        int multiplier = 0;

        for (int i = 0; i <= mapSize; i++)
        {
            multiplier += i;
        }

        return (multiplier * 6) + 1;
    }

    /// <summary>
    /// Calculates the number of each resource based on the number of tiles (which is based on map size)
    /// </summary>
    List<Resource> CalculateResourceQuantities(int numOfTiles)
    {
        List<Resource> returnList = new List<Resource>();
        float randomNumber;

        float lockedWeightValue = 5f;

        //declare the weights
        float grainWeight = 20f;
        float metalWeight = 20f;
        float livestockWeight = 20f;
        float stoneWeight = 20f;
        float woodWeight = 20f;

        //declare the counting variables
        int grainCount = 0;
        int metalCount = 0;
        int livestockCount = 0;
        int stoneCount = 0;
        int woodCount = 0;

        int numLockedWeights = 0;

        //repeats whatever is inside, to the number of tiles there are to create
        for (int resource = 0; resource < numOfTiles; resource++)
        {
            randomNumber = Random.Range(0.01f, 101f);

            //got sheep
            if (randomNumber <= grainWeight)
                returnList.Add(Resource.Grain);
            //got brick
            else if (randomNumber > grainWeight && randomNumber <= metalWeight + grainWeight)
                returnList.Add(Resource.Metal);
            //got hay
            else if (randomNumber > metalWeight + grainWeight && randomNumber <= livestockWeight + metalWeight + grainWeight)
                returnList.Add(Resource.Livestock);
            //got rock
            else if (randomNumber > livestockWeight + metalWeight + grainWeight && randomNumber <= stoneWeight + livestockWeight + metalWeight + grainWeight)
                returnList.Add(Resource.Stone);
            //got wood
            else if (randomNumber > stoneWeight + livestockWeight + metalWeight + grainWeight && randomNumber <= woodWeight + stoneWeight + livestockWeight + metalWeight + grainWeight)
                returnList.Add(Resource.Wood);
            //something went wrong with the percentages if this gets called (actually no this can just be desert :O)
            else
                returnList.Add(Resource.None);

            //gets the resource count for each one
            for (int i = 0; i < returnList.Count; i++)
            {
                if (returnList[i] == Resource.Grain)
                    grainCount++;
                if (returnList[i] == Resource.Metal)
                    metalCount++;
                if (returnList[i] == Resource.Livestock)
                    livestockCount++;
                if (returnList[i] == Resource.Stone)
                    stoneCount++;
                if (returnList[i] == Resource.Wood)
                    woodCount++;
            }

            // \/ \/ \/  adjust weights based on count  \/ \/ \/

            //locks any excessive resources to a weight of 5%
            if (grainCount > metalCount || grainCount > livestockCount || grainCount > stoneCount || grainCount > woodCount)
            {
                grainWeight = lockedWeightValue;
                numLockedWeights++;
            }
            if (metalCount > grainCount || metalCount > livestockCount || metalCount > stoneCount || metalCount > woodCount)
            { 
                metalWeight = lockedWeightValue;
                numLockedWeights++;
            }
            if (livestockCount > metalCount || livestockCount > grainCount || livestockCount > stoneCount || livestockCount > woodCount)
            {
                livestockWeight = lockedWeightValue;
                numLockedWeights++;
            }
            if (stoneCount > metalCount || stoneCount > livestockCount || stoneCount > grainCount || stoneCount > woodCount)
            {
                stoneWeight = lockedWeightValue;
                numLockedWeights++;
            }
            if (woodCount > metalCount || woodCount > livestockCount || woodCount > stoneCount || woodCount > grainCount)
            {
                woodWeight = lockedWeightValue;
                numLockedWeights++;
            }


            //sets any non-excessive weights to be divided equally out of 100 (sort of)
            if (!(grainCount > metalCount || grainCount > livestockCount || grainCount > stoneCount || grainCount > woodCount))
            {
                grainWeight = (100f - (lockedWeightValue * numLockedWeights)) / (5 - numLockedWeights);
            }
            if (!(metalCount > grainCount || metalCount > livestockCount || metalCount > stoneCount || metalCount > woodCount))
            {
                metalWeight = (100f - (lockedWeightValue * numLockedWeights)) / (5 - numLockedWeights);
            }
            if (!(livestockCount > metalCount || livestockCount > grainCount || livestockCount > stoneCount || livestockCount > woodCount))
            {
                livestockWeight = (100f - (lockedWeightValue * numLockedWeights)) / (5 - numLockedWeights);
            }
            if (!(stoneCount > metalCount || stoneCount > livestockCount || stoneCount > grainCount || stoneCount > woodCount))
            {
                stoneWeight = (100f - (lockedWeightValue * numLockedWeights)) / (5 - numLockedWeights);
            }
            if (!(woodCount > metalCount || woodCount > livestockCount || woodCount > stoneCount || woodCount > grainCount))
            {
                woodWeight = (100f - (lockedWeightValue * numLockedWeights)) / (5 - numLockedWeights);
            }

            //reset the counts
            grainCount = 0;
            metalCount = 0;
            livestockCount = 0;
            stoneCount = 0;
            woodCount = 0;
            numLockedWeights = 0;
        }

        return returnList;
    }

    List<int> CalculateDiceNumbers(ResourceGenSetting resourceGenSetting, int numOfTiles)
    {
        List<int> numberList = new List<int>();

        if (resourceGenSetting == ResourceGenSetting.BALANCED)
            BalancedResourcesGen(numOfTiles, numberList);
        if (resourceGenSetting == ResourceGenSetting.HIGH)
            HighResourcesGen(numOfTiles, numberList);
        if (resourceGenSetting == ResourceGenSetting.LOW)
            LowResourcesGen(numOfTiles, numberList);
        if (resourceGenSetting == ResourceGenSetting.RANDOM)
            RandomResourcesGen(numOfTiles, numberList);

        //Debug.Log($"resourceGenSetting: {resourceGenSetting}");

        return numberList;
    }

    List<int> BalancedResourcesGen(int numOfTiles, List<int> numberList)
    {
        // Balanced algorithm explanation:
        // 
        //  we need to generate half as many 2's and 12's as every other number
        //  for every number we generate a random number,
        //     if it isn't seven
        //        if it doesn't have a quantity equal to the max quantity any other value has
        //           add that value
        for (int i = 0; i < numOfTiles; i++)
        {
            int maxValue = MaxOccuranceAcrossAllValues(numberList);
            //Debug.Log($"maxValue: {maxValue}");
            AddBalancedNumber(maxValue, numberList);
        }

        return numberList;
    }

    List<int> HighResourcesGen(int numOfTiles, List<int> numberList)
    {
        for (int i = 0; i < numOfTiles; i++)
        {
            numberList.Add(RollTwoDiceNoSeven());
        }

        return numberList;
    }

    List<int> LowResourcesGen(int numOfTiles, List<int> numberList)
    {
        for (int i = 0; i < numOfTiles; i++)
        {
            numberList.Add(RollTwoDiceNoSevenInverse());
        }

        return numberList;
    }

    List<int> RandomResourcesGen(int numOfTiles, List<int> numberList)
    {
        for (int i = 0; i < numOfTiles; i++)
        {
            numberList.Add(RandomNumberThatIsntSeven());
        }

        return numberList;
    }

    void AddBalancedNumber(int maxValue, List<int> numberList)
    {
        int rn;

        int numberListCount = numberList.Count;
        //while (numberListCount == numberList.Count)
        for (int i = 0; i < 1000; i++)
        {
            if (numberListCount != numberList.Count)
                break;
            //Debug.Log($"numberListCount: {numberListCount}\nnumberList.Count: {numberList.Count}");
            rn = RandomNumberThatIsntSeven();

            //Debug.Log($"rn: {rn}\noccurance: {OccuranceOfAValue(rn, numberList)}\nmaxValue: {maxValue}");

            if (rn != 12 && rn != 2)
            {
                if (OccuranceOfAValue(rn, numberList) < maxValue)
                {
                    //Debug.Log($"1. Adding rn {rn}!");
                    numberList.Add(rn);
                }
            }
            else
            {
                if (OccuranceOfAValue(rn, numberList) < (maxValue / 2) + 1)
                {
                    //Debug.Log($"2. Adding rn {rn}!");
                    numberList.Add(rn);
                }
            }

            if (EvenedOut(maxValue, numberList))
            {
                //Debug.Log($"Evened out at {maxValue}!");
                if (rn != 12 && rn != 2)
                {
                    //Debug.Log($"Adding rn {rn}!");
                    numberList.Add(rn);
                }
            }
        }
    }

    bool EvenedOut(int maxValue, List<int> numberList)
    {
        
        if (maxValue != 0)
        {

            /*Debug.Log($"" +
                   $"occ of 2: {OccuranceOfAValue(2, numberList) == ((maxValue / 2) + 1)} occurance: {OccuranceOfAValue(2, numberList)} maxValue: {(maxValue / 2) + 1}\n" +
                   $"occ == maxVal: {OccuranceOfAValue(3, numberList) == maxValue} occurance: {OccuranceOfAValue(3, numberList)} maxValue: {maxValue}\n" +
                   $"occ == maxVal: {OccuranceOfAValue(4, numberList) == maxValue} occurance: {OccuranceOfAValue(4, numberList)} maxValue: {maxValue}\n" +
                   $"occ == maxVal: {OccuranceOfAValue(5, numberList) == maxValue} occurance: {OccuranceOfAValue(5, numberList)} maxValue: {maxValue}\n" +
                   $"occ == maxVal: {OccuranceOfAValue(6, numberList) == maxValue} occurance: {OccuranceOfAValue(6, numberList)} maxValue: {maxValue}\n" +
                   $"occ == maxVal: {OccuranceOfAValue(8, numberList) == maxValue} occurance: {OccuranceOfAValue(8, numberList)} maxValue: {maxValue}\n" +
                   $"occ == maxVal: {OccuranceOfAValue(9, numberList) == maxValue} occurance: {OccuranceOfAValue(9, numberList)} maxValue: {maxValue}\n" +
                   $"occ of 10: {OccuranceOfAValue(10, numberList) == maxValue} occurance: {OccuranceOfAValue(10, numberList)} maxValue: {maxValue}\n" +
                   $"occ of 11: {OccuranceOfAValue(11, numberList) == maxValue} occurance: {OccuranceOfAValue(11, numberList)} maxValue: {maxValue}\n" +
                   $"occ of 12: {OccuranceOfAValue(12, numberList) == ((maxValue / 2) + 1)} occurance: {OccuranceOfAValue(12, numberList)} maxValue: {(maxValue / 2) + 1}" +
                   "");*/
            if (OccuranceOfAValue(2, numberList) == ((maxValue / 2) + 1) &&
                OccuranceOfAValue(3, numberList) == maxValue &&
                OccuranceOfAValue(4, numberList) == maxValue &&
                OccuranceOfAValue(5, numberList) == maxValue &&
                OccuranceOfAValue(6, numberList) == maxValue &&
                OccuranceOfAValue(8, numberList) == maxValue &&
                OccuranceOfAValue(9, numberList) == maxValue &&
                OccuranceOfAValue(10, numberList) == maxValue &&
                OccuranceOfAValue(11, numberList) == maxValue &&
                OccuranceOfAValue(12, numberList) == ((maxValue / 2) + 1))
            {
                return true;
            }
        }
        else
            return true;

        return false;
    }

    int MaxOccuranceAcrossAllValues(List<int> numberList)
    {
        List<int> numbersWeveChecked = new List<int>();
        int maxVal = 0;
        for (int i = 0; i < numberList.Count; i++)
        {
            if (!numbersWeveChecked.Contains(numberList[i]))
            {
                int occurance = OccuranceOfAValue(numberList[i], numberList);
                if (occurance > maxVal)
                    maxVal = occurance;
                numbersWeveChecked.Add(numberList[i]);
            }
        }

        return maxVal;
    }

    int OccuranceOfAValue(int valueToCheck, List<int> numberList)
    {
        int occurance = 0;
        for (int i = 0; i < numberList.Count; i++)
        {
            if (numberList[i] == valueToCheck)
                occurance++;
        }
        return occurance;
    }

    //RANDOM RESOURCES ALGORITHM
    int RandomNumberThatIsntSeven()
    {
        int min = 2;
        int max = 13;  //max is EXCLUSIVE 
        int result = 7;

        while (result == 7)
        {
            result = Random.Range(min, max);
        }

        return result;
    }

    //HIGH RESOURCES ALGORITHM
    int RollTwoDiceNoSeven()
    {
        int result = 7;

        while (result == 7)
            result = Random.Range(1, 6) + Random.Range(1, 6);

        return result;
    }

    //LOW RESOURCES ALGORITHM
    int RollTwoDiceNoSevenInverse()
    {
        int result = 7;

        while (result == 7)
        {
            result = Random.Range(1, 6) + Random.Range(1, 6);
            if (result < 7)
            {
                result = (((result * 10) % 12) / 2) + 2;
            }
            if (result > 7)
            {
                result = (((result * 10) % 12) / 2) + 8;
            }
        }

        return result;
    }

    /// <summary>
    /// <para> . </para>
    /// This keeps track of the bounds of the set of tiles, this is used to limit panning in game
    /// <para> . </para>
    /// </summary>
    void UpdateMinMax(GameObject tile)
    {
        if (tile.transform.position.x < minX)
            minX = tile.transform.position.x;
        if (tile.transform.position.x > maxX)
            maxX = tile.transform.position.x;
        if (tile.transform.position.y < minY)
            minY = tile.transform.position.y;
        if (tile.transform.position.y > maxY)
            maxY = tile.transform.position.y;
    }

    HexStuff CreateTileAt(int index, int q, int s, int r)
    {
        GameObject t = Instantiate(tilePrefab, transform);

        HexStuff tile = t.GetComponent<HexStuff>();

        tile.HexCoordinates = new Vector3Int(q, s, r);
        // vvv this feels a little hacky, but since the hex updates its own position ^^^ we need to override afterwards to set our Z_ORDER
        tile.transform.position = new Vector3(tile.transform.position.x, tile.transform.position.y, Z_ORDER[15]);
        tile.SetVisualHexCoords();
        tile.TileResource = tileResourceList[index];
        tile.Number = diceNumberList[index];

        UpdateMinMax(t);

        tile.TryConstructOnCornerTileManager += TryConstructOnCorner;
        tile.TryConstructOnEdgeTileManager += TryConstructOnEdge;
        tile.StartPreviewCornerTileManager += StartCornerPreview;
        tile.EndPreviewCornerTileManager += EndCornerPreview;
        tile.StartPreviewEdgeTileManager += StartEdgePreview;
        tile.EndPreviewEdgeTileManager += EndEdgePreview;

        return tile;
    }

    /// <summary>
    /// Calculates vertex positions for a hex
    /// </summary>
    /// <param name="tile">the tile whomst which corner positions will be added as vector2's</param>
    /// <returns>Always an array of size 6</returns>
    Vector2[] CalculateVertexPositions(HexStuff tile)
    {
        int numCorners = tile.HexCornerRelativePos.Length;

        Vector2[] vertexPositions = new Vector2[numCorners];
        for (int i = 0; i < numCorners; i++)
        {
            Vector2 relPos = tile.HexCornerRelativePos[i];

            // unfortunately, i use the relative and not absolute position stored in HexStuff because this code fires before the tile's own Start() so those values aren't set yet
            vertexPositions[i] = new Vector2(
                relPos.x + tile.transform.position.x,
                relPos.y + tile.transform.position.y
            );
        }
        return vertexPositions;
    }

    int vnum = 0;
    List<GameObject> CreatePlaceNodes(List<Vector2> vertexPositions, List<int> vertexHexIndices)
    {
        try
        {
            if (vertexPositions.Count != vertexHexIndices.Count)
                throw new System.Exception($"Arrays {nameof(vertexPositions)} and {nameof(vertexHexIndices)} are not of the same length!");

            List<GameObject> placeNodes = new List<GameObject>();

            for (int i = 0; i < vertexPositions.Count; i++)
            {
                GameObject placeNode =
                CreatePlaceNodeVertex(
                    vertexPositions[i].x,
                    vertexPositions[i].y,
                    vertexHexIndices[i]
                );
                placeNodes.Add(placeNode);
                vnum++;
            }

            return placeNodes;
        }
        catch(System.Exception e)
        {
            Debug.LogError(e);
            return null;
        }
    }

    GameObject CreatePlaceNodeVertex(float x, float y, int hexIndex)
    {
        PolygonCollider2D collider =
            Instantiate(
                new GameObject(),
                new Vector3(x, y, Z_ORDER[10]),
                new Quaternion(),
                transform
            ).AddComponent<PolygonCollider2D>();

        //CircleCollider2D collider =
        //        Instantiate(
        //            new GameObject(),
        //            new Vector3(x,y,0f),
        //            new Quaternion(),
        //            transform
        //        )
        //        .AddComponent<CircleCollider2D>();

        //collider.radius = 0.5f;

        // depends on the position of the vertex along the hex
        float rotation = hexIndex % 2 == 0 ? 180 : 0;
        // center here is 0,0 because we do not want it offset from the center of our polygon collider
        collider.SetPath(0, TrianglePath(new Vector2(0f, 0f), 1f, rotation * Mathf.Deg2Rad) );

        collider.isTrigger = true;
        collider.gameObject.name = $"Place Node {vnum}";
        collider.gameObject.tag = PLACE_NODE;
        collider.gameObject.AddComponent<SpriteRenderer>(); // <- this will be necessary for displaying our buildings and previews

        return collider.gameObject;
    }

    Vector2[] TrianglePath(Vector2 center, float radius, float rotation)
    {
        Vector2 point1 = new Vector2(
            center.x - radius * Mathf.Sin(rotation),
            center.y + radius * Mathf.Cos(rotation)
        );
        Vector2 point2 = new Vector2(
            center.x - radius * Mathf.Sin(rotation + 120 * Mathf.Deg2Rad),
            center.y + radius * Mathf.Cos(rotation + 120 * Mathf.Deg2Rad)
        );
        Vector2 point3 = new Vector2(
            center.x - radius * Mathf.Sin(rotation + 240 * Mathf.Deg2Rad),
            center.y + radius * Mathf.Cos(rotation + 240 * Mathf.Deg2Rad)
        );

        return new Vector2[3] { point1, point2, point3 };
    }

    HexStuff FindHextileByCoords(Vector3Int tileCoords)
    {
        HexStuff hexScript;
        for (int i = 0; i < hexTiles.Count; i++)
        {
            hexScript = hexTiles[i].GetComponent<HexStuff>();
            if (hexScript.HexCoordinates == tileCoords)
            {
                return hexScript;
            }
        }

        return null;
    }

    public int RollTwoDice()
    {
        return RollTwoDiceNoSeven();
    }

    //this method needs to be called from server only as it is accessing network manager's singleton
    public List<Resource> Pray(ulong player, int diceResult)
    {
        List<Resource> harvest = new List<Resource>();

        for (int i = 0; i < hexTiles.Count; i++)
        {
            HexStuff hexTile = hexTiles[i].GetComponent<HexStuff>();
            if (hexTile.Number == diceResult)
            {
                hexTile.Flash();

                for (int j = 0; j < hexTile.HexCorners.Length; j++)
                {
                    //add 1 resource for village
                    if (hexTile.HexCorners[j].structure == Structure.Village
                        && hexTile.HexCorners[j].ownerID == player)
                    {
                        harvest.Add(hexTile.TileResource);
                    }
                    else
                    //add 2 resources for township
                    if (hexTile.HexCorners[j].structure == Structure.Township
                        && hexTile.HexCorners[j].ownerID == player)
                    {
                        harvest.Add(hexTile.TileResource);
                        harvest.Add(hexTile.TileResource);
                    }
                }
            }
        }

        return harvest;
    }

    RaycastHit2D previousHit;
    public void TryStartBuildingPreview(RaycastHit2D hit, Buildings building, Color playerColour, ulong ownerID)
    {
        if (hit)
        {
            if (hit.transform.gameObject.tag == PLACE_NODE)
            {
                if (!previousHit)
                    previousHit = hit;

                if (hit.transform != previousHit.transform)
                {
                    PreviewStructure(hit.transform, building, playerColour, ownerID);
                    ClearPreview(previousHit.transform);

                    previousHit = hit;
                }
            }
            else if (previousHit)
            {
                ClearPreview(previousHit.transform);
                previousHit = new RaycastHit2D();
            }
        }
        else if (previousHit)
        {
            ClearPreview(previousHit.transform);
            previousHit = new RaycastHit2D();
        }

        // OLD CODE:
        //if (previousHexTile == null)
        //    previousHexTile = hexTile;
        //
        ////if its not the same hex tile
        //if (hexTile.HexCoordinates.x != previousHexTile.HexCoordinates.x || hexTile.HexCoordinates.y != previousHexTile.HexCoordinates.y || hexTile.HexCoordinates.z != previousHexTile.HexCoordinates.z)
        //{
        //    EndAllPreviews();
        //    previousHexTile = hexTile;
        //}
        //
        //hexTile.PreviewStructure(mousePos, building, playerColour, ownerID);
    }

    private void PreviewStructure(Transform placeNode, Buildings building, Color playerColour, ulong ownerID)
    {
        SpriteRenderer renderer;
        if (placeNode.TryGetComponent<SpriteRenderer>(out renderer))
        {
            renderer.sprite = building.image;
            renderer.color = new Color(playerColour.r, playerColour.g, playerColour.b, 0.5f);
        }        
    }

    private void ClearPreview(Transform placeNode)
    {
        SpriteRenderer renderer;
        if (placeNode.TryGetComponent<SpriteRenderer>(out renderer))
        {
            renderer.sprite = null;
            renderer.color = new Color(0f, 0f, 0f, 0f);
        }
    }

    //public void TryStartHexPreview(float distanceThreshold, Vector3 mousePos, Buildings building, Color playerColour, ulong ownerID)
    //{
    //    HexStuff closestHex = null;
    //    float closestDistance = 10000f;   //some arbitrarily large value for comparison's sake down below
    //    for (int i = 0; i < hexTiles.Count; i++)
    //    {
    //        float currentDistance = DistanceBetweenTwoPoints(hexTiles[i].transform.position, mousePos);
    //        if (currentDistance < distanceThreshold)
    //        {
    //            if (currentDistance < closestDistance)
    //            {
    //                closestDistance = currentDistance;
    //                closestHex = hexTiles[i].GetComponent<HexStuff>();
    //            }
    //        }
    //    }
    //
    //    //Debug.Log($"closestHex: {(closestHex == null ? "null" : "(" + closestHex.HexCoordinates.x + ", " + closestHex.HexCoordinates.y + ", " + closestHex.HexCoordinates.z + ")")}\npreviousHex: {(previousHexTile == null ? "null" : "(" + previousHexTile.HexCoordinates.x + ", " + previousHexTile.HexCoordinates.y +", " + previousHexTile.HexCoordinates.z + ")")}");
    //
    //    if (closestHex != null)
    //        StartHexPreview(closestHex, mousePos, building, playerColour, ownerID);
    //}

    public void TryPlaceStructure(float distanceThreshold, Vector3 mousePos, Buildings building, Color playerColour, ulong ownerID)
    {
        HexStuff closestHex = null;
        float closestDistance = 10000f;   //some arbitrarily large value for comparison's sake down below
        for (int i = 0; i < hexTiles.Count; i++)
        {
            float currentDistance = DistanceBetweenTwoPoints(hexTiles[i].transform.position, mousePos);
            if (currentDistance < distanceThreshold)
            {
                if (currentDistance < closestDistance)
                {
                    closestDistance = currentDistance;
                    closestHex = hexTiles[i].GetComponent<HexStuff>();
                }
            }
        }

        //Debug.Log($"closestHex: {(closestHex == null ? "null" : "(" + closestHex.HexCoordinates.x + ", " + closestHex.HexCoordinates.y + ", " + closestHex.HexCoordinates.z + ")")}\npreviousHex: {(previousHexTile == null ? "null" : "(" + previousHexTile.HexCoordinates.x + ", " + previousHexTile.HexCoordinates.y + ", " + previousHexTile.HexCoordinates.z + ")")}");

        if (closestHex != null)
            closestHex.PlaceStructure(mousePos, building, ownerID);
    }

    public void EndAllPreviews()
    {
        for (int i = 0; i < hexTiles.Count; i++)
        {
            hexTiles[i].GetComponent<HexStuff>().EndPreview();
        }
    }

    void FindNeighbouringTilesCorner(Vector3Int tileCoords, int cornerIndex, out Vector3Int neighbour1, out int neighbourCorner1, out Vector3Int neighbour2, out int neighbourCorner2)
    {
        HexStuff hexTileVictim = FindHextileByCoords(tileCoords);

        //this shit-shittery sets the position and correct corner of the adjacent hex tiles
        if (cornerIndex == 0)
        {
            //update +r+s & +r+q

            //+r+s tile
            neighbour1 = new Vector3Int(hexTileVictim.HexCoordinates.x, hexTileVictim.HexCoordinates.y + 1, hexTileVictim.HexCoordinates.z + 1);
            neighbourCorner1 = 2;

            //+r+q tile
            neighbour2 = new Vector3Int(hexTileVictim.HexCoordinates.x + 1, hexTileVictim.HexCoordinates.y, hexTileVictim.HexCoordinates.z + 1);
            neighbourCorner2 = 4;
        }
        else if (cornerIndex == 1)
        {
            //update +q+r & +q-s

            //+q+r tile
            neighbour1 = new Vector3Int(hexTileVictim.HexCoordinates.x + 1, hexTileVictim.HexCoordinates.y, hexTileVictim.HexCoordinates.z + 1);
            neighbourCorner1 = 3;

            //+q-s tile
            neighbour2 = new Vector3Int(hexTileVictim.HexCoordinates.x + 1, hexTileVictim.HexCoordinates.y - 1, hexTileVictim.HexCoordinates.z);
            neighbourCorner2 = 5;
        }
        else if (cornerIndex == 2)
        {
            //update -s+q & -s-r

            //-s+q tile
            neighbour1 = new Vector3Int(hexTileVictim.HexCoordinates.x + 1, hexTileVictim.HexCoordinates.y - 1, hexTileVictim.HexCoordinates.z);
            neighbourCorner1 = 4;

            //-s-r tile
            neighbour2 = new Vector3Int(hexTileVictim.HexCoordinates.x, hexTileVictim.HexCoordinates.y - 1, hexTileVictim.HexCoordinates.z - 1);
            neighbourCorner2 = 0;
        }
        else if (cornerIndex == 3)
        {
            //update -r-q & -r-s

            //-r-q tile
            neighbour1 = new Vector3Int(hexTileVictim.HexCoordinates.x - 1, hexTileVictim.HexCoordinates.y, hexTileVictim.HexCoordinates.z - 1);
            neighbourCorner1 = 1;

            //-r-s tile
            neighbour2 = new Vector3Int(hexTileVictim.HexCoordinates.x, hexTileVictim.HexCoordinates.y - 1, hexTileVictim.HexCoordinates.z - 1);
            neighbourCorner2 = 5;
        }
        else if (cornerIndex == 4)
        {
            //update -q-r & -q+s

            //-q-r tile
            neighbour1 = new Vector3Int(hexTileVictim.HexCoordinates.x - 1, hexTileVictim.HexCoordinates.y, hexTileVictim.HexCoordinates.z - 1);
            neighbourCorner1 = 0;

            //-q+s tile
            neighbour2 = new Vector3Int(hexTileVictim.HexCoordinates.x - 1, hexTileVictim.HexCoordinates.y + 1, hexTileVictim.HexCoordinates.z);
            neighbourCorner2 = 2;
        }
        else if (cornerIndex == 5)
        {
            //update +s-q & +s+r

            //+s-q tile
            neighbour1 = new Vector3Int(hexTileVictim.HexCoordinates.x - 1, hexTileVictim.HexCoordinates.y + 1, hexTileVictim.HexCoordinates.z);
            neighbourCorner1 = 1;

            //+s+r tile
            neighbour2 = new Vector3Int(hexTileVictim.HexCoordinates.x, hexTileVictim.HexCoordinates.y + 1, hexTileVictim.HexCoordinates.z + 1);
            neighbourCorner2 = 3;
        }
        else
        {
            Debug.Log("Error: CornerIndex not between 0 and 5 (inclusive)");
            neighbour1 = new Vector3Int();
            neighbourCorner1 = -1;
            neighbour2 = new Vector3Int();
            neighbourCorner2 = -1;
        }
    }

    void FindNeighbouringTilesEdge(Vector3Int tileCoords, int edgeIndex, out Vector3Int neighbour, out int neighbourEdge)
    {
        HexStuff hexTileVictim = FindHextileByCoords(tileCoords);

        //this shit-shittery sets the position and correct corner of the adjacent hex tiles
        if (edgeIndex == 0)
        {
            //update +r+q tile
            neighbour = new Vector3Int(hexTileVictim.HexCoordinates.x + 1, hexTileVictim.HexCoordinates.y, hexTileVictim.HexCoordinates.z + 1);
            neighbourEdge = 3;
        }
        else if (edgeIndex == 1)
        {
            //update +q-s tile
            neighbour = new Vector3Int(hexTileVictim.HexCoordinates.x + 1, hexTileVictim.HexCoordinates.y - 1, hexTileVictim.HexCoordinates.z);
            neighbourEdge = 4;
        }
        else if (edgeIndex == 2)
        {
            //update -s-r tile
            neighbour = new Vector3Int(hexTileVictim.HexCoordinates.x, hexTileVictim.HexCoordinates.y - 1, hexTileVictim.HexCoordinates.z - 1);
            neighbourEdge = 5;
        }
        else if (edgeIndex == 3)
        {
            //update -q-r tile
            neighbour = new Vector3Int(hexTileVictim.HexCoordinates.x - 1, hexTileVictim.HexCoordinates.y, hexTileVictim.HexCoordinates.z - 1);
            neighbourEdge = 0;
        }
        else if (edgeIndex == 4)
        {
            //update -q+s tile
            neighbour = new Vector3Int(hexTileVictim.HexCoordinates.x - 1, hexTileVictim.HexCoordinates.y + 1, hexTileVictim.HexCoordinates.z);
            neighbourEdge = 1;
        }
        else if (edgeIndex == 5)
        {
            //update +s+r tile
            neighbour = new Vector3Int(hexTileVictim.HexCoordinates.x, hexTileVictim.HexCoordinates.y + 1, hexTileVictim.HexCoordinates.z + 1);
            neighbourEdge = 2;
        }
        else
        {
            Debug.Log("Error: EdgeIndex not between 0 and 5 (inclusive)");
            neighbour = new Vector3Int();
            neighbourEdge = -1;
        }

    }

    void FindOppositeCorner(Vector3Int tileCoords, int cornerIndex, out Vector3Int neighbour1, out int neighbourCorner1, out Vector3Int neighbour2, out int neighbourCorner2, out Vector3Int neighbour3, out int neighbourCorner3)
    {
        HexStuff hexTile = FindHextileByCoords(tileCoords);

        //the following shit-fuckery checks the opposite corner of the hex tile not in the tile itself but rather shared by three other tiles
        if (cornerIndex == 0)
        {
            //need to check the hexes on +r+s & +r+q
            //+r+s tile
            neighbour1 = new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z + 1);
            neighbourCorner1 = 1;
            //+r+q tile
            neighbour2 = new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z + 1);
            neighbourCorner2 = 5;
            //+r+s +r+q tile
            neighbour3 = new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z + 2);
            neighbourCorner3 = 3;
        }
        else if (cornerIndex == 1)
        {
            //need to check the hexes on +q+r & +q-s
            //+q+r tile
            neighbour1 = new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z + 1);
            neighbourCorner1 = 2;
            //+q-s tile
            neighbour2 = new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z);
            neighbourCorner2 = 0;
            //+q+r +q-s tile
            neighbour3 = new Vector3Int(hexTile.HexCoordinates.x + 2, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z + 1);
            neighbourCorner3 = 4;
        }
        else if (cornerIndex == 2)
        {
            //need to check the hexes on -s+q & -s-r
            //-s+q tile
            neighbour1 = new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z);
            neighbourCorner1 = 3;
            //-s-r tile
            neighbour2 = new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z - 1);
            neighbourCorner2 = 1;
            //-s+q -s-r tile
            neighbour3 = new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y - 2, hexTile.HexCoordinates.z - 1);
            neighbourCorner3 = 5;
        }
        else if (cornerIndex == 3)
        {
            //need to check the hexes on -r-s & -r-q
            //-r-s tile
            neighbour1 = new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z - 1);
            neighbourCorner1 = 4;
            //-r-q tile
            neighbour2 = new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z - 1);
            neighbourCorner2 = 2;
            //-r-s -r-q tile
            neighbour3 = new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z - 2);
            neighbourCorner3 = 0;
        }
        else if (cornerIndex == 4)
        {
            //need to check the hexes on -q-r & -q+s
            //-q-r tile
            neighbour1 = new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z - 1);
            neighbourCorner1 = 5;
            //-q+s tile
            neighbour2 = new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z);
            neighbourCorner2 = 3;
            //-q-r -q+s tile
            neighbour3 = new Vector3Int(hexTile.HexCoordinates.x - 2, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z - 1);
            neighbourCorner3 = 1;
        }
        else if (cornerIndex == 5)
        {
            //need to check the hexes on +s-q & +s+r
            //+s-q tile
            neighbour1 = new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z);
            neighbourCorner1 = 0;
            //+s+r tile
            neighbour2 = new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z + 1);
            neighbourCorner2 = 4;
            //+s-q +s+r tile
            neighbour3 = new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y + 2, hexTile.HexCoordinates.z + 1);
            neighbourCorner3 = 2;
        }
        else
        {
            Debug.Log("Error: CornerIndex not between 0 and 5 (inclusive)");
            neighbour1 = new Vector3Int();
            neighbourCorner1 = -1;
            neighbour2 = new Vector3Int();
            neighbourCorner2 = -1;
            neighbour3 = new Vector3Int();
            neighbourCorner3 = -1;
        }
    }

    void FindOppositeEdge(Vector3Int tileCoords, int edgeIndex, out Vector3Int neighbour, out int neighbourEdge)
    {
        HexStuff hexTile = FindHextileByCoords(tileCoords);

        //the following shit-fuckery checks the opposite edge has not got a structure on it
        if (edgeIndex == 0)
        {
            //need to check hex +r+q
            neighbour = new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z + 1);
            neighbourEdge = 3;
        }
        else if (edgeIndex == 1)
        {
            //need to check hex +q-s
            neighbour = new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z);
            neighbourEdge = 4;
        }
        else if (edgeIndex == 2)
        {
            //need to check hex -s-r
            neighbour = new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z - 1);
            neighbourEdge = 5;
        }
        else if (edgeIndex == 3)
        {
            //need to check hex -r-q
            neighbour = new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z - 1);
            neighbourEdge = 0;
        }
        else if (edgeIndex == 4)
        {
            //need to check hex -q+s
            neighbour = new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z);
            neighbourEdge = 1;
        }
        else if (edgeIndex == 5)
        {
            //need to check hex +s+r
            neighbour = new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z + 1);
            neighbourEdge = 2;
        }
        else
        {
            Debug.Log("Error: EdgeIndex not between 0 and 5 (inclusive)");
            neighbour = new Vector3Int();
            neighbourEdge = -1;
        }
    }

    bool IsStructureInCorner(Vector3Int tileCoords1, int cornerIndex1, Vector3Int tileCoords2, int cornerIndex2, Vector3Int tileCoords3, int cornerIndex3)
    {
        HexStuff hexTile1;
        HexStuff hexTile2;
        HexStuff hexTile3;

        //find the hex tile if it exists
        hexTile1 = FindHextileByCoords(tileCoords1);
        if (hexTile1 != null)
        {
            //check the specified corner has something on it
            if (hexTile1.HexCorners[cornerIndex1].structure != Structure.None)
                //in case it does
                return true;
        }

        //find the hex tile if it exists
        hexTile2 = FindHextileByCoords(tileCoords2);
        if (hexTile2 != null)
        {
            //check the specified corner has something on it
            if (hexTile2.HexCorners[cornerIndex2].structure != Structure.None)
                //in case it does
                return true;
        }

        //find the hex tile if it exists
        hexTile3 = FindHextileByCoords(tileCoords3);
        if (hexTile3 != null)
        {
            //check the specified corner has something on it
            if (hexTile3.HexCorners[cornerIndex3].structure != Structure.None)
                //in case it does
                return true;
        }

        return false;
    }

    public bool CornerConstructionAllowed(Vector3Int tileCoords, int cornerIndex, Buildings building, ulong ownerID)
    {
        if (cornerIndex < 0 || cornerIndex > 5)
            return false;

        HexStuff hexTile = FindHextileByCoords(tileCoords);

        if (building.name == Structure.Village)
        {
            //check we aren't trying to place over the top of something
            if (hexTile.HexCorners[cornerIndex].structure != Structure.None)
                return false;

            //check first adjacent corner
            int localAdjCornerIndex1 = Constants.mod((cornerIndex + 1), 6);
            //if there is something there return false
            if (hexTile.HexCorners[localAdjCornerIndex1].structure != Structure.None)
                return false;

            //check second adjacent corner
            int localAdjCornerIndex2 = Constants.mod((cornerIndex - 1), 6);
            //if there is something there return false
            if (hexTile.HexCorners[localAdjCornerIndex2].structure != Structure.None)
                return false;

            Vector3Int coords1;
            Vector3Int coords2;
            Vector3Int coords3;
            int foreignAdjCornerIndex1;
            int foreignAdjCornerIndex2;
            int foreignAdjCornerIndex3;

            FindOppositeCorner(tileCoords, cornerIndex, out coords1, out foreignAdjCornerIndex1, out coords2, out foreignAdjCornerIndex2, out coords3, out foreignAdjCornerIndex3);

            //actually checking the corner with the foreign three hexes
            if (IsStructureInCorner(coords1, foreignAdjCornerIndex1, coords2, foreignAdjCornerIndex2, coords3, foreignAdjCornerIndex3) == true)
                return false;
        }
        if (building.name == Structure.Township)
        {
            if (hexTile.HexCorners[cornerIndex].structure != Structure.Village || hexTile.HexCorners[cornerIndex].ownerID != ownerID)
                return false;
        }

        return true;
    }

    public void ConstructInHexCorner(Vector3Int tileCoords, int cornerIndex, Buildings building, Color playerColour, ulong ownerID)
    { 
        //this method assumes you've already checked that construction is allowed
        //it is only responsible for carrying out the act of construction
        HexStuff hexTileVictim;
        HexStuff hexTile1;
        HexStuff hexTile2;

        Vector3Int neighbour1Coords;
        Vector3Int neighbour2Coords;
        int neighbour1CornerIndex;
        int neighbour2CornerIndex;

        FindNeighbouringTilesCorner(tileCoords, cornerIndex, out neighbour1Coords, out neighbour1CornerIndex, out neighbour2Coords, out neighbour2CornerIndex);

        //constructs on all hex tiles
        hexTileVictim = FindHextileByCoords(tileCoords);
        if (hexTileVictim != null)
            hexTileVictim.ConstructOnCorner(cornerIndex, building, playerColour, ownerID);

        hexTile1 = FindHextileByCoords(neighbour1Coords);
        if (hexTile1 != null)
            hexTile1.ConstructOnCorner(neighbour1CornerIndex, building, playerColour, ownerID);

        hexTile2 = FindHextileByCoords(neighbour2Coords);
        if (hexTile2 != null)
            hexTile2.ConstructOnCorner(neighbour2CornerIndex, building, playerColour, ownerID);
    }

    void TryConstructOnCorner(Vector3Int tileCoords, int cornerIndex, Buildings building, ulong ownerID)
    {
        //can't call serverrpc directly as then player cannot add their id to the call, which facilitates colouring of the dots
        transform.GetComponentInParent<PlayerNetwork>().TryConstructOnCornerPlayerNetwork(tileCoords, cornerIndex, building, ownerID);
        //KEEP IN MIND: this implementation assumes that the TileManager is parented by the Player
    }

    bool IsStructureInEdge(Vector3Int tileCoords1, int edgeIndex1, Vector3Int tileCoords2, int edgeIndex2)
    {
        HexStuff hexTile1;
        HexStuff hexTile2;

        //find the hex tile if it exists
        hexTile1 = FindHextileByCoords(tileCoords1);
        if (hexTile1 != null)
        {
            //check the specified corner has something on it
            if (hexTile1.HexEdges[edgeIndex1].structure != Structure.None)
                //in case it does
                return true;
        }

        //find the hex tile if it exists
        hexTile2 = FindHextileByCoords(tileCoords2);
        if (hexTile2 != null)
        {
            //check the specified corner has something on it
            if (hexTile2.HexEdges[edgeIndex2].structure != Structure.None)
                //in case it does
                return true;
        }

        return false;
    }

    public bool EdgeConstructionAllowed(Vector3Int tileCoords, int edgeIndex, Buildings building, ulong ownerID)
    {
        if (building.name == Structure.Road)
        {
            if (edgeIndex < 0 || edgeIndex > 5)
                return false;

            HexStuff hexTile = FindHextileByCoords(tileCoords);

            //check we aren't trying to place over the top of something
            if (hexTile.HexEdges[edgeIndex].structure != Structure.None)
                return false;

            Vector3Int coords1;
            int adjEdgeIndex;

            FindOppositeEdge(tileCoords, edgeIndex, out coords1, out adjEdgeIndex);

            //actually checking the edge with the foreign hex hexes
            if (IsStructureInEdge(tileCoords, edgeIndex, coords1, adjEdgeIndex) == true)
                return false;

            //checking either end of road to see if there is a village or township (in case there is at least one village or township we can place the road) (also has to be owned by player)
            int localAdjCornerIndex1 = Constants.mod(edgeIndex, 6);
            if ((hexTile.HexCorners[localAdjCornerIndex1].structure == Structure.Village && hexTile.HexCorners[localAdjCornerIndex1].ownerID == ownerID) || (hexTile.HexCorners[localAdjCornerIndex1].structure == Structure.Township && hexTile.HexCorners[localAdjCornerIndex1].ownerID == ownerID))
                return true;

            int localAdjCornerIndex2 = Constants.mod((edgeIndex + 1), 6);
            if ((hexTile.HexCorners[localAdjCornerIndex2].structure == Structure.Village && hexTile.HexCorners[localAdjCornerIndex2].ownerID == ownerID) || (hexTile.HexCorners[localAdjCornerIndex2].structure == Structure.Township && hexTile.HexCorners[localAdjCornerIndex2].ownerID == ownerID))
                return true;

            //checking if there a road on either end of the one we are trying to place

            //check two local roads
            int localAdjEdgeIndex1 = Constants.mod((edgeIndex - 1), 6);
            if (hexTile.HexEdges[localAdjEdgeIndex1].structure == Structure.Road && hexTile.HexEdges[localAdjCornerIndex1].ownerID == ownerID)
                return true;

            int localAdjEdgeIndex2 = Constants.mod((edgeIndex + 1), 6);
            if (hexTile.HexEdges[localAdjEdgeIndex2].structure == Structure.Road && hexTile.HexEdges[localAdjCornerIndex1].ownerID == ownerID)
                return true;

            //check two roads on adjacent hex
            HexStuff adjHexTile = FindHextileByCoords(coords1);

            if (adjHexTile != null)
            {
                int foreignEdgeIndex1 = Constants.mod((edgeIndex - 2), 6);
                if (adjHexTile.HexEdges[foreignEdgeIndex1].structure == Structure.Road && adjHexTile.HexEdges[foreignEdgeIndex1].ownerID == ownerID)
                    return true;

                int foreignEdgeIndex2 = Constants.mod((edgeIndex + 2), 6);
                if (adjHexTile.HexEdges[foreignEdgeIndex2].structure == Structure.Road && adjHexTile.HexEdges[foreignEdgeIndex2].ownerID == ownerID)
                    return true;
            }

            HexStuff neighbour1;  //this is always the left neighbour (perspective facing outwards)
            HexStuff neighbour2;  //this is always the right neighbour (perspective facing outwards)

            //for redundancy around edges, need to also check those same roads on two other hexes
            if (edgeIndex == 0)
            {
                //need to check tiles +s+r & -s+q
                neighbour1 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z + 1));
                neighbour2 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z));
            }
            else if (edgeIndex == 1)
            {
                //need to check tiles +r+q & -r-s
                neighbour1 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z + 1));
                neighbour2 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z - 1));
            }
            else if (edgeIndex == 2)
            {
                //need to check tiles +q-s & -q-r
                neighbour1 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z));
                neighbour2 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z - 1));
            }
            else if (edgeIndex == 3)
            {
                //need to check tiles -s-r & +s-q
                neighbour1 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z - 1));
                neighbour2 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z));
            }
            else if (edgeIndex == 4)
            {
                //need to check tiles -r-q & +r+s
                neighbour1 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z - 1));
                neighbour2 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z + 1));
            }
            else if (edgeIndex == 5)
            {
                //need to check tiles -q+s & +q+r
                neighbour1 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z));
                neighbour2 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z + 1));
            }
            else
            {
                neighbour1 = null;
                neighbour2 = null;
            }

            if (neighbour1 != null)
                if (neighbour1.HexEdges[localAdjEdgeIndex2].structure == Structure.Road && neighbour1.HexEdges[localAdjEdgeIndex2].ownerID == ownerID)
                    return true;

            if (neighbour2 != null)
                if (neighbour2.HexEdges[localAdjEdgeIndex1].structure == Structure.Road && neighbour2.HexEdges[localAdjEdgeIndex1].ownerID == ownerID)
                    return true;
        }

        return false;
    }

    public void ConstructInHexEdge(Vector3Int tileCoords, int edgeIndex, Buildings building, Color playerColour, ulong ownerID)
    {
        HexStuff hexTileVictim;
        HexStuff hexTileNeighbour;

        Vector3Int neighbourCoords;
        int neighbourEdgeIndex;

        FindNeighbouringTilesEdge(tileCoords, edgeIndex, out neighbourCoords, out neighbourEdgeIndex);

        //constructs on all hex tiles
        hexTileVictim = FindHextileByCoords(tileCoords);
        if (hexTileVictim != null)
            hexTileVictim.ConstructOnEdge(edgeIndex, playerColour, building, ownerID);

        hexTileNeighbour = FindHextileByCoords(neighbourCoords);
        if (hexTileNeighbour != null)
            hexTileNeighbour.ConstructOnEdge(neighbourEdgeIndex, playerColour, building, ownerID);
    }

    void TryConstructOnEdge(Vector3Int tileCoords, int edgeIndex, Buildings building, ulong ownerID)
    {
        //can't call serverrpc directly as then player cannot add their id to the call, which facilitates colouring of the dots
        transform.GetComponentInParent<PlayerNetwork>().TryConstructOnEdgePlayerNetwork(tileCoords, edgeIndex, building, ownerID);
        //KEEP IN MIND: this implementation assumes that the TileManager is parented by the Player
    }

    void StartCornerPreview(Vector3Int tileCoords, int cornerIndex, Buildings building, Color playerColour, ulong ownerID)
    {
        //in case our preview corner is not a valid construction target
        if (CornerConstructionAllowed(tileCoords, cornerIndex, building, ownerID) == false)
            return;

        HexStuff hexTileVictim;
        HexStuff hexTile1;
        HexStuff hexTile2;

        Vector3Int neighbour1coords;
        Vector3Int neighbour2coords;
        int neighbour1CornerIndex;
        int neighbour2CornerIndex;

        FindNeighbouringTilesCorner(tileCoords, cornerIndex, out neighbour1coords, out neighbour1CornerIndex, out neighbour2coords, out neighbour2CornerIndex);

        //shows preview on all hex tiles
        hexTileVictim = FindHextileByCoords(tileCoords);
        if (hexTileVictim != null)
            hexTileVictim.VisualPreviewOnCorner(cornerIndex, building, playerColour);

        hexTile1 = FindHextileByCoords(neighbour1coords);
        if (hexTile1 != null)
            hexTile1.VisualPreviewOnCorner(neighbour1CornerIndex, building, playerColour);

        hexTile2 = FindHextileByCoords(neighbour2coords);
        if (hexTile2 != null)
            hexTile2.VisualPreviewOnCorner(neighbour2CornerIndex, building, playerColour);
    }

    void EndCornerPreview(Vector3Int tileCoords, int cornerIndex)
    {
        HexStuff hexTileVictim;
        HexStuff hexTile1;
        HexStuff hexTile2;

        Vector3Int neighbour1coords;
        Vector3Int neighbour2coords;
        int neighbour1CornerIndex;
        int neighbour2CornerIndex;

        FindNeighbouringTilesCorner(tileCoords, cornerIndex, out neighbour1coords, out neighbour1CornerIndex, out neighbour2coords, out neighbour2CornerIndex);

        //ends preview on all requested hex tiles
        hexTileVictim = FindHextileByCoords(tileCoords);
        //Debug.Log("Ending corner preview for a tile containing " + hexTileVictim.TileResource + " at (" + tileCoords.x + ", " + tileCoords.y + ", " + tileCoords.z + ")");
        if (hexTileVictim != null)
            hexTileVictim.EndCornerPreview(cornerIndex);

        hexTile1 = FindHextileByCoords(neighbour1coords);
        if (hexTile1 != null)
            hexTile1.EndCornerPreview(neighbour1CornerIndex);

        hexTile2 = FindHextileByCoords(neighbour2coords);
        if (hexTile2 != null)
            hexTile2.EndCornerPreview(neighbour2CornerIndex);
    }

    void StartEdgePreview(Vector3Int tileCoords, int edgeIndex, Buildings building, Color playerColour, ulong ownerID)
    {
        //in case our preview corner is not a valid construction target
        if (EdgeConstructionAllowed(tileCoords, edgeIndex, building, ownerID) == false)
            return;

        HexStuff hexTileVictim;
        HexStuff hexTile1;

        Vector3Int neighbourCoords;
        int neighbourEdgeIndex;

        FindNeighbouringTilesEdge(tileCoords, edgeIndex, out neighbourCoords, out neighbourEdgeIndex);

        //shows preview on all hex tiles
        hexTileVictim = FindHextileByCoords(tileCoords);
        if (hexTileVictim != null)
            hexTileVictim.VisualPreviewOnEdge(edgeIndex, building, playerColour);

        hexTile1 = FindHextileByCoords(neighbourCoords);
        if (hexTile1 != null)
            hexTile1.VisualPreviewOnEdge(neighbourEdgeIndex, building, playerColour);
    }

    void EndEdgePreview(Vector3Int tileCoords, int edgeIndex)
    {
        HexStuff hexTileVictim;
        HexStuff hexTile1;

        Vector3Int neighbourCoords;
        int neighbourEdgeIndex;

        FindNeighbouringTilesEdge(tileCoords, edgeIndex, out neighbourCoords, out neighbourEdgeIndex);

        //ends preview on all requested hex tiles
        hexTileVictim = FindHextileByCoords(tileCoords);
        if (hexTileVictim != null)
            hexTileVictim.EndEdgePreview(edgeIndex);

        hexTile1 = FindHextileByCoords(neighbourCoords);
        if (hexTile1 != null)
            hexTile1.EndEdgePreview(neighbourEdgeIndex);
    }

    float DistanceBetweenTwoPoints(Vector2 pointA, Vector2 pointB)
    {
        //Debug.Log("pointA(" + pointA.x + ", " + pointA.y + ") " + "pointB(" + pointB.x + ", " + pointB.y + ") ");
        return Mathf.Sqrt((Mathf.Pow((pointB.x - pointA.x), 2)) + (Mathf.Pow((pointB.y - pointA.y), 2)));
    }

    private void OnDrawGizmos()
    {
        foreach(Vector2 vertex in placeNodeVertexPositions)
        {
            Gizmos.color = new Color(128f, 128f, 128f, 0.25f);
            Gizmos.DrawSphere(vertex, .5f);
        }
    }
}
