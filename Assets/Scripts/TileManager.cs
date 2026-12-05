using ListExtensions;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class TileManager : MonoBehaviour
{
    [SerializeField] private GameObject emptyGOReference;
    [Space(20)]
    [SerializeField] private GameObject tilePrefab;
    [SerializeField] private GameObject resourcePopup;
    [SerializeField] private List<HexStuff> hexTiles = new List<HexStuff>();
    [SerializeField] private List<Vector2> placeNodeVertexPositions = new List<Vector2>();
    [SerializeField] private List<PlaceNode> placeNodes = new List<PlaceNode>();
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

                    // A)
                    // we need to tell each hex tile which placenodes are its neighbour. Because of this,
                    // we need to record the IDs of placenodes that already exist
                    List<int> placeNodeIDs = placeNodeVertexPositions.FindAllIndex(remainder);
                    
                    List<Vector2> uniquePositions = new List<Vector2>(hexVertPos);

                    // B)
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

                    // A) continued...
                    // and we need to record the IDs of any new placenodes
                    List<int> newNodeIDs = new List<int>();

                    uniquePositions.RemoveValues(remainder);
                    placeNodes.AddRange(CreatePlaceNodes(uniquePositions, uniqueIndices, out newNodeIDs));


                    placeNodeIDs.AddRange(newNodeIDs);

                    // uniqueIndices and remainderIndices have the order information we need to pass to SetTwoNeighbours
                    // placeNodeIDs always has 6 elements, with the order being:
                    // [ existingNodes, newNodes ] which in variable names is [ 'remainderIndices', 'uniqueIndices' ]
                    // so we can reconstruct the order since we know to use the 'remainderIndices' list for however many first elements
                    // and the 'uniqueIndices' for the remaining elements
                    SetNeighbours(placeNodes, placeNodeIDs, remainderIndices, uniqueIndices);

                    // A) final
                    // and then we can set this on the hex tile itself
                    tile.SetCornerNodeIDs(placeNodeIDs.ToArray());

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

    int tileCount = 0;
    HexStuff CreateTileAt(int index, int q, int s, int r)
    {
        GameObject t = Instantiate(tilePrefab, transform);
        t.name = $"Hex Tile {tileCount}"; tileCount++;
        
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

    int mod(int x, int m)
    {
        int r = x % m;
        return r < 0 ? r+m : r;
    }

    void SetNeighbours(List<PlaceNode> placeNodes, List<int> _placeNodeIDs, List<int> existingNodeIndices, List<int> newNodeIndices)
    {
        // the placeNodeIDs list is not in clockwise order, we need to reconstruct it
        // we are gonna do a merge sort to work out what needs to move
        // as a reminder, the placeNodeIDs is ordered like: [ existingNodeIndices , newNodeIndices ] and both of those are sorted
        int[] placeNodeIDs = new int[existingNodeIndices.Count + newNodeIndices.Count];
        for (int i = 0; i < existingNodeIndices.Count + newNodeIndices.Count; i++)
        {
            int nodeIndex = i < existingNodeIndices.Count ? existingNodeIndices[i] : newNodeIndices[i - existingNodeIndices.Count];

            placeNodeIDs[nodeIndex] = _placeNodeIDs[i];
        }// ^^^ this should be sorted after this loop

        for (int _ = 0; _ < _placeNodeIDs.Count; _++)
        {
            int neighbour1 = placeNodeIDs[mod(_-1, placeNodeIDs.Length)];
            int neighbour2 = placeNodeIDs[mod(_+1, placeNodeIDs.Length)];

            int[] neighbours = placeNodes[placeNodeIDs[_]].NeighbourNodes;
            // manual .Contains() for array
            bool containsN1 = false;
            bool containsN2 = false;
            for (int n = 0; n < neighbours.Length; n++)
                if (neighbours[n] == neighbour1)
                {
                    containsN1 = true;
                    break;
                }
            for (int n = 0; n < neighbours.Length; n++)
                if (neighbours[n] == neighbour2)
                {
                    containsN2 = true;
                    break;
                }

            // this will get all three neighbours if it has them because we pass over all tiles meaning we always at least double-take the corners that need it
            if (!containsN1)
                for (int j = 0; j < neighbours.Length; j++)
                    if (neighbours[j] <= -1)
                    {
                        neighbours[j] = neighbour1;
                        break;
                    }

            if (!containsN2)
                for (int j = 0; j < neighbours.Length; j++)
                    if (neighbours[j] <= -1)
                    {
                        neighbours[j] = neighbour2;
                        break;
                    }
        }
    }

    int vertnum = 0;
    List<PlaceNode> CreatePlaceNodes(List<Vector2> vertexPositions, List<int> vertexHexIndices, out List<int> newIDs)
    {
        List<int> ids = new List<int>();
        try
        {
            if (vertexPositions.Count != vertexHexIndices.Count)
                throw new System.Exception($"Arrays {nameof(vertexPositions)} and {nameof(vertexHexIndices)} are not of the same length!");

            List<PlaceNode> placeNodes = new List<PlaceNode>();

            for (int i = 0; i < vertexPositions.Count; i++)
            {
                PlaceNode placeNode =
                CreatePlaceNode(
                    vertexPositions[i].x,
                    vertexPositions[i].y,
                    vertexHexIndices[i]
                );
                placeNodes.Add(placeNode);
                ids.Add(vertnum);
                vertnum++;
            }
            newIDs = ids;
            return placeNodes;
        }
        catch(System.Exception e)
        {
            Debug.LogError(e);
            newIDs = null;
            return null;
        }
    }

    PlaceNode CreatePlaceNode(float x, float y, int hexIndex)
    {
        PlaceNode placeNode = 
            Instantiate(
                emptyGOReference, // i tried using new GameObject() here but that causes duplicate GOs to be instantiated
                new Vector3(x, y, Z_ORDER[10]),
                new Quaternion(),
                transform
            ).AddComponent<PlaceNode>();
        placeNode.Constructor(vertnum, 1f, hexIndex);
        // unity's AddComponent can't pass arguments like a constructor
        
        return placeNode;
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
                hexTile.SpawnResource(resourcePopup, GameObject.FindWithTag("Canvas").transform);

                int[] nodes = hexTile.CornerNodes;
                for (int j = 0; j < nodes.Length; j++)
                {
                    PlaceNode node = placeNodes[nodes[j]];

                    if (node.Building != null)
                        if (node.BuildingOwner == player)
                            if (node.Building.name == Structure.Village)
                            {
                                harvest.Add(hexTile.TileResource);
                            }
                            else if (node.Building.name == Structure.Township)
                            {
                                harvest.Add(hexTile.TileResource);
                                harvest.Add(hexTile.TileResource);
                            }
                }
            }
        }

        return harvest;
    }

    bool PlacementRequirements(List<PlaceNode> placeNodes, int nodeID, Buildings building)
    {
        PlaceNode node = placeNodes[nodeID];
        bool canBuild = false;
        switch (building.name)
        {
            case Structure.Village:
                if (node.Building == null)
                {
                    int[] neighbours = node.NeighbourNodes;
                    for (int i = 0; i < neighbours.Length; i++)
                    {
                        if (neighbours[i] < 0)
                            continue;
                        if (placeNodes[neighbours[i]].Building != null)
                        {
                            canBuild = false;
                            return canBuild;
                        }
                    }
                    canBuild = true;
                }
                return canBuild;
            case Structure.Road:
                if (node.Building == null)
                    canBuild = true;
                return canBuild;
            case Structure.Township:
                if (node.Building != null)
                    if (node.Building.name == Structure.Village)
                        canBuild = true;
                return canBuild;
            case Structure.None:
                return canBuild;
            default:
                return canBuild;
        }
    }

    // we do some of the checks on tile manager, because it makes more sense then to do it on player network
    public void TryPreviewStructure(int nodeID, Buildings building, Color playerColour, ulong ownerID)
    {
        if (PlacementRequirements(placeNodes, nodeID, building))
        {
            placeNodes[nodeID].Preview(building, playerColour, ownerID);
        }    
    }

    public void ClearPreview(int nodeID)
    {
        placeNodes[nodeID].ClearPreview();
    }

    public void TryPlaceStructure(int nodeID, Buildings building, Color playerColour, ulong ownerID)
    {
        if (PlacementRequirements(placeNodes, nodeID, building))
        {
            placeNodes[nodeID].Build(building, playerColour, ownerID);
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
        // RENOVATION: NEW BUILDING SYSTEM

        //HexStuff hexTile1;
        //HexStuff hexTile2;
        //HexStuff hexTile3;
        //
        ////find the hex tile if it exists
        //hexTile1 = FindHextileByCoords(tileCoords1);
        //if (hexTile1 != null)
        //{
        //    //check the specified corner has something on it
        //    if (hexTile1.HexCorners[cornerIndex1].structure != Structure.None)
        //        //in case it does
        //        return true;
        //}
        //
        ////find the hex tile if it exists
        //hexTile2 = FindHextileByCoords(tileCoords2);
        //if (hexTile2 != null)
        //{
        //    //check the specified corner has something on it
        //    if (hexTile2.HexCorners[cornerIndex2].structure != Structure.None)
        //        //in case it does
        //        return true;
        //}
        //
        ////find the hex tile if it exists
        //hexTile3 = FindHextileByCoords(tileCoords3);
        //if (hexTile3 != null)
        //{
        //    //check the specified corner has something on it
        //    if (hexTile3.HexCorners[cornerIndex3].structure != Structure.None)
        //        //in case it does
        //        return true;
        //}

        return false;
    }

    public bool CornerConstructionAllowed(Vector3Int tileCoords, int cornerIndex, Buildings building, ulong ownerID)
    {
        // RENOVATION: NEW BUILDING SYSTEM

        //if (cornerIndex < 0 || cornerIndex > 5)
        //    return false;
        //
        //HexStuff hexTile = FindHextileByCoords(tileCoords);
        //
        //if (building.name == Structure.Village)
        //{
        //    //check we aren't trying to place over the top of something
        //    if (hexTile.HexCorners[cornerIndex].structure != Structure.None)
        //        return false;
        //
        //    //check first adjacent corner
        //    int localAdjCornerIndex1 = Constants.mod((cornerIndex + 1), 6);
        //    //if there is something there return false
        //    if (hexTile.HexCorners[localAdjCornerIndex1].structure != Structure.None)
        //        return false;
        //
        //    //check second adjacent corner
        //    int localAdjCornerIndex2 = Constants.mod((cornerIndex - 1), 6);
        //    //if there is something there return false
        //    if (hexTile.HexCorners[localAdjCornerIndex2].structure != Structure.None)
        //        return false;
        //
        //    Vector3Int coords1;
        //    Vector3Int coords2;
        //    Vector3Int coords3;
        //    int foreignAdjCornerIndex1;
        //    int foreignAdjCornerIndex2;
        //    int foreignAdjCornerIndex3;
        //
        //    FindOppositeCorner(tileCoords, cornerIndex, out coords1, out foreignAdjCornerIndex1, out coords2, out foreignAdjCornerIndex2, out coords3, out foreignAdjCornerIndex3);
        //
        //    //actually checking the corner with the foreign three hexes
        //    if (IsStructureInCorner(coords1, foreignAdjCornerIndex1, coords2, foreignAdjCornerIndex2, coords3, foreignAdjCornerIndex3) == true)
        //        return false;
        //}
        //if (building.name == Structure.Township)
        //{
        //    if (hexTile.HexCorners[cornerIndex].structure != Structure.Village || hexTile.HexCorners[cornerIndex].ownerID != ownerID)
        //        return false;
        //}
        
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
        //hexTileVictim = FindHextileByCoords(tileCoords);
        //if (hexTileVictim != null)
        //    hexTileVictim.ConstructOnCorner(cornerIndex, building, playerColour, ownerID);
        //
        //hexTile1 = FindHextileByCoords(neighbour1Coords);
        //if (hexTile1 != null)
        //    hexTile1.ConstructOnCorner(neighbour1CornerIndex, building, playerColour, ownerID);
        //
        //hexTile2 = FindHextileByCoords(neighbour2Coords);
        //if (hexTile2 != null)
        //    hexTile2.ConstructOnCorner(neighbour2CornerIndex, building, playerColour, ownerID);
    }

    void TryConstructOnCorner(Vector3Int tileCoords, int cornerIndex, Buildings building, ulong ownerID)
    {
        //can't call serverrpc directly as then player cannot add their id to the call, which facilitates colouring of the dots
        transform.GetComponentInParent<PlayerNetwork>().TryConstructOnCornerPlayerNetwork(tileCoords, cornerIndex, building, ownerID);
        //KEEP IN MIND: this implementation assumes that the TileManager is parented by the Player
    }

    bool IsStructureInEdge(Vector3Int tileCoords1, int edgeIndex1, Vector3Int tileCoords2, int edgeIndex2)
    {
        // RENOVATION: NEW BUILDING SYSTEM

        //HexStuff hexTile1;
        //HexStuff hexTile2;
        //
        ////find the hex tile if it exists
        //hexTile1 = FindHextileByCoords(tileCoords1);
        //if (hexTile1 != null)
        //{
        //    //check the specified corner has something on it
        //    if (hexTile1.HexEdges[edgeIndex1].structure != Structure.None)
        //        //in case it does
        //        return true;
        //}
        //
        ////find the hex tile if it exists
        //hexTile2 = FindHextileByCoords(tileCoords2);
        //if (hexTile2 != null)
        //{
        //    //check the specified corner has something on it
        //    if (hexTile2.HexEdges[edgeIndex2].structure != Structure.None)
        //        //in case it does
        //        return true;
        //}

        return false;
    }

    public bool EdgeConstructionAllowed(Vector3Int tileCoords, int edgeIndex, Buildings building, ulong ownerID)
    {
        // RENOVATION: NEW BUILDING SYSTEM
        //if (building.name == Structure.Road)
        //{
        //    if (edgeIndex < 0 || edgeIndex > 5)
        //        return false;
        //
        //    HexStuff hexTile = FindHextileByCoords(tileCoords);
        //
        //    // RENOVATION: NEW BUILDING SYSTEM
        //    //check we aren't trying to place over the top of something
        //    //if (hexTile.HexEdges[edgeIndex].structure != Structure.None)
        //    //    return false;
        //
        //    Vector3Int coords1;
        //    int adjEdgeIndex;
        //
        //    FindOppositeEdge(tileCoords, edgeIndex, out coords1, out adjEdgeIndex);
        //
        //    //actually checking the edge with the foreign hex hexes
        //    if (IsStructureInEdge(tileCoords, edgeIndex, coords1, adjEdgeIndex) == true)
        //        return false;
        //
        //    //checking either end of road to see if there is a village or township (in case there is at least one village or township we can place the road) (also has to be owned by player)
        //    int localAdjCornerIndex1 = Constants.mod(edgeIndex, 6);
        //    if ((hexTile.HexCorners[localAdjCornerIndex1].structure == Structure.Village && hexTile.HexCorners[localAdjCornerIndex1].ownerID == ownerID) || (hexTile.HexCorners[localAdjCornerIndex1].structure == Structure.Township && hexTile.HexCorners[localAdjCornerIndex1].ownerID == ownerID))
        //        return true;
        //
        //    int localAdjCornerIndex2 = Constants.mod((edgeIndex + 1), 6);
        //    if ((hexTile.HexCorners[localAdjCornerIndex2].structure == Structure.Village && hexTile.HexCorners[localAdjCornerIndex2].ownerID == ownerID) || (hexTile.HexCorners[localAdjCornerIndex2].structure == Structure.Township && hexTile.HexCorners[localAdjCornerIndex2].ownerID == ownerID))
        //        return true;
        //
        //    //checking if there a road on either end of the one we are trying to place
        //
        //    //check two local roads
        //    int localAdjEdgeIndex1 = Constants.mod((edgeIndex - 1), 6);
        //    if (hexTile.HexEdges[localAdjEdgeIndex1].structure == Structure.Road && hexTile.HexEdges[localAdjCornerIndex1].ownerID == ownerID)
        //        return true;
        //
        //    int localAdjEdgeIndex2 = Constants.mod((edgeIndex + 1), 6);
        //    if (hexTile.HexEdges[localAdjEdgeIndex2].structure == Structure.Road && hexTile.HexEdges[localAdjCornerIndex1].ownerID == ownerID)
        //        return true;
        //
        //    //check two roads on adjacent hex
        //    HexStuff adjHexTile = FindHextileByCoords(coords1);
        //
        //    if (adjHexTile != null)
        //    {
        //        int foreignEdgeIndex1 = Constants.mod((edgeIndex - 2), 6);
        //        if (adjHexTile.HexEdges[foreignEdgeIndex1].structure == Structure.Road && adjHexTile.HexEdges[foreignEdgeIndex1].ownerID == ownerID)
        //            return true;
        //
        //        int foreignEdgeIndex2 = Constants.mod((edgeIndex + 2), 6);
        //        if (adjHexTile.HexEdges[foreignEdgeIndex2].structure == Structure.Road && adjHexTile.HexEdges[foreignEdgeIndex2].ownerID == ownerID)
        //            return true;
        //    }
        //
        //    HexStuff neighbour1;  //this is always the left neighbour (perspective facing outwards)
        //    HexStuff neighbour2;  //this is always the right neighbour (perspective facing outwards)
        //
        //    //for redundancy around edges, need to also check those same roads on two other hexes
        //    if (edgeIndex == 0)
        //    {
        //        //need to check tiles +s+r & -s+q
        //        neighbour1 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z + 1));
        //        neighbour2 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z));
        //    }
        //    else if (edgeIndex == 1)
        //    {
        //        //need to check tiles +r+q & -r-s
        //        neighbour1 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z + 1));
        //        neighbour2 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z - 1));
        //    }
        //    else if (edgeIndex == 2)
        //    {
        //        //need to check tiles +q-s & -q-r
        //        neighbour1 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z));
        //        neighbour2 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z - 1));
        //    }
        //    else if (edgeIndex == 3)
        //    {
        //        //need to check tiles -s-r & +s-q
        //        neighbour1 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y - 1, hexTile.HexCoordinates.z - 1));
        //        neighbour2 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z));
        //    }
        //    else if (edgeIndex == 4)
        //    {
        //        //need to check tiles -r-q & +r+s
        //        neighbour1 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z - 1));
        //        neighbour2 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z + 1));
        //    }
        //    else if (edgeIndex == 5)
        //    {
        //        //need to check tiles -q+s & +q+r
        //        neighbour1 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x - 1, hexTile.HexCoordinates.y + 1, hexTile.HexCoordinates.z));
        //        neighbour2 = FindHextileByCoords(new Vector3Int(hexTile.HexCoordinates.x + 1, hexTile.HexCoordinates.y, hexTile.HexCoordinates.z + 1));
        //    }
        //    else
        //    {
        //        neighbour1 = null;
        //        neighbour2 = null;
        //    }
        //
        //    if (neighbour1 != null)
        //        if (neighbour1.HexEdges[localAdjEdgeIndex2].structure == Structure.Road && neighbour1.HexEdges[localAdjEdgeIndex2].ownerID == ownerID)
        //            return true;
        //
        //    if (neighbour2 != null)
        //        if (neighbour2.HexEdges[localAdjEdgeIndex1].structure == Structure.Road && neighbour2.HexEdges[localAdjEdgeIndex1].ownerID == ownerID)
        //            return true;
        //}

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
        //hexTileVictim = FindHextileByCoords(tileCoords);
        //if (hexTileVictim != null)
        //    hexTileVictim.ConstructOnEdge(edgeIndex, playerColour, building, ownerID);
        //
        //hexTileNeighbour = FindHextileByCoords(neighbourCoords);
        //if (hexTileNeighbour != null)
        //    hexTileNeighbour.ConstructOnEdge(neighbourEdgeIndex, playerColour, building, ownerID);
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
        //hexTileVictim = FindHextileByCoords(tileCoords);
        //if (hexTileVictim != null)
        //    hexTileVictim.VisualPreviewOnCorner(cornerIndex, building, playerColour);
        //
        //hexTile1 = FindHextileByCoords(neighbour1coords);
        //if (hexTile1 != null)
        //    hexTile1.VisualPreviewOnCorner(neighbour1CornerIndex, building, playerColour);
        //
        //hexTile2 = FindHextileByCoords(neighbour2coords);
        //if (hexTile2 != null)
        //    hexTile2.VisualPreviewOnCorner(neighbour2CornerIndex, building, playerColour);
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
        //if (hexTileVictim != null)
        //    hexTileVictim.EndCornerPreview(cornerIndex);
        //
        //hexTile1 = FindHextileByCoords(neighbour1coords);
        //if (hexTile1 != null)
        //    hexTile1.EndCornerPreview(neighbour1CornerIndex);
        //
        //hexTile2 = FindHextileByCoords(neighbour2coords);
        //if (hexTile2 != null)
        //    hexTile2.EndCornerPreview(neighbour2CornerIndex);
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
        //hexTileVictim = FindHextileByCoords(tileCoords);
        //if (hexTileVictim != null)
        //    hexTileVictim.VisualPreviewOnEdge(edgeIndex, building, playerColour);
        //
        //hexTile1 = FindHextileByCoords(neighbourCoords);
        //if (hexTile1 != null)
        //    hexTile1.VisualPreviewOnEdge(neighbourEdgeIndex, building, playerColour);
    }

    void EndEdgePreview(Vector3Int tileCoords, int edgeIndex)
    {
        HexStuff hexTileVictim;
        HexStuff hexTile1;

        Vector3Int neighbourCoords;
        int neighbourEdgeIndex;

        FindNeighbouringTilesEdge(tileCoords, edgeIndex, out neighbourCoords, out neighbourEdgeIndex);

        //ends preview on all requested hex tiles
        //hexTileVictim = FindHextileByCoords(tileCoords);
        //if (hexTileVictim != null)
        //    hexTileVictim.EndEdgePreview(edgeIndex);
        //
        //hexTile1 = FindHextileByCoords(neighbourCoords);
        //if (hexTile1 != null)
        //    hexTile1.EndEdgePreview(neighbourEdgeIndex);
    }

    private void OnDrawGizmos()
    {
        foreach(PlaceNode node in placeNodes)
        {
            Gizmos.color = new Color(128f, 128f, 128f, 0.25f);
            Gizmos.DrawSphere(node.transform.position, .5f);
            drawString(node.ID.ToString(), node.transform.position, new Color(255f, 0f, 0f));
        }
    }

    static void drawString(string text, Vector3 worldPos, Color? colour = null)
    {
        UnityEditor.Handles.BeginGUI();
        if (colour.HasValue) GUI.color = colour.Value;
        var view = UnityEditor.SceneView.currentDrawingSceneView;
        Vector3 screenPos = view.camera.WorldToScreenPoint(worldPos);
        Vector2 size = GUI.skin.label.CalcSize(new GUIContent(text));
        GUI.Label(new Rect(screenPos.x - (size.x / 2), -screenPos.y + view.position.height - 40, size.x, size.y), text);
        UnityEditor.Handles.EndGUI();
    }
}
