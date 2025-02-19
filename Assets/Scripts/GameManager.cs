using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Unity.Collections;
using System;
using Unity.VisualScripting;

public enum Resource
{
    Cotton,
    Iron,
    Meat,
    Gems,
    Bamboo,
    None
}

public enum Structure
{
    None,
    Village,
    Road,
    Township
}

public enum ResourceGenSetting
{
    BALANCED,
    HIGH,
    LOW,
    RANDOM
}

public struct Building
{
    public Structure structure;
    public ulong ownerID;

    public Building(Structure structure, ulong ownerID)
    {
        this.structure = structure;
        this.ownerID = ownerID;
    }
}

public struct PlayerResourcePair
{
    public ulong ownerID;
    public Resource resource;

    public PlayerResourcePair(ulong ownerID, Resource resource)
    {
        this.ownerID = ownerID;
        this.resource = resource;
    }
}

public static class ResourceUtils
{
    public static char GetCharacter(Resource resource)
    {
        if (resource == Resource.Cotton)
            return 'C';
        if (resource == Resource.Iron)
            return 'I';
        if (resource == Resource.Meat)
            return 'M';
        if (resource == Resource.Gems)
            return 'G';
        if (resource == Resource.Bamboo)
            return 'B';
        if (resource == Resource.None)
            return '-';
        return '!';
    }

    public static Color GetColour(Resource resource)
    {
        if (resource == Resource.Cotton)
            return new Color(184f / 255f, 250f / 255f, 145f / 255f);
        if (resource == Resource.Iron)
            return new Color(154f / 255f, 79f / 255f, 47f / 255f);
        if (resource == Resource.Meat)
            return new Color(255f / 255f, 248f / 255f, 121f / 255f);
        if (resource == Resource.Gems)
            return new Color(185f / 255f, 185f / 255f, 185f / 255f);
        if (resource == Resource.Bamboo)
            return new Color(96f / 255f, 147f / 255f, 116f / 255f);
        if (resource == Resource.None)
            return new Color(255f / 255f, 255f / 255f, 255f / 255f);
        return new Color(0, 0, 0);
    }

    public static bool CompareContains(List<Resource> smallList, List<Resource> bigList)
    {
        //need to do this stupid work around other wise it holds a direct reference to the inventory list and modifies it (unwanted behaviour)
        List<Resource> bigListCleanReference = new List<Resource>();
        bigListCleanReference.AddRange(bigList);

        for (int i = 0; i < smallList.Count; i++)
        {
            if (bigListCleanReference.Remove(smallList[i]) == false)
            {
                return false;
            }
        }

        return true;
    }

    private static Resource LetterToResource(char letter)
    {
        return Constants.letterMapping[letter];
    }


    public static FixedString128Bytes StringifyResources(List<Resource> resouces)
    {
        // create the string:
        string M = "";
        FixedString128Bytes result = "";

        // Loop through everything in request
        for (int i = 0; i < resouces.Count; i++)
        {
            //grab the resource as the first character
            char resource = resouces[i].ToString()[0];

            M += resource;
        }

        result = M;

        return result;
    }

    public static List<Resource> DestringifyResources(FixedString128Bytes stringResources)
    {
        List<Resource> resources = new List<Resource>();

        // Loop through everything in inventoryString
        for (int i = 0; i < stringResources.Length; i++)
        {
            resources.Add(LetterToResource((char)stringResources[i]));
        }
        return resources;
    }
}

static class Constants
{
    public static Dictionary<char, Resource> letterMapping = new Dictionary<char, Resource>() { { 'C', Resource.Cotton }, { 'I', Resource.Iron }, { 'M', Resource.Meat }, { 'G', Resource.Gems }, { 'B', Resource.Bamboo }, { '-', Resource.None } };
    public static Dictionary<int, Structure> idToStructure = new Dictionary<int, Structure>() { { 0, Structure.Village }, { 1, Structure.Road }, { 2, Structure.Township } };
    public static Dictionary<Structure, int> structureToID = new Dictionary<Structure, int>() { { Structure.Village, 0 }, { Structure.Road, 1 }, { Structure.Township, 2 } };

    public static int mod(int x, int m)
    {
        return (x % m + m) % m;
    }
}

[System.Serializable]
public struct MapInfo : INetworkSerializable
{
    [SerializeField] public Vector3Int[] hexCoords;
    [SerializeField] public int mapSize;
    [SerializeField] public int numOfTiles;
    [SerializeField] public Resource[] tileResourceList;
    [SerializeField] public int[] diceNumberList;

    public void AddHexCoordinates(List<GameObject> tileObjects)
    {
        hexCoords = new Vector3Int[tileObjects.Count];
        for (int i = 0; i < tileObjects.Count; i++)
        {
            hexCoords[i] = tileObjects[i].GetComponent<HexStuff>().HexCoordinates;
        }
    }

    public void AddResourceList(List<Resource> resourceList)
    {
        tileResourceList =new Resource[resourceList.Count];
        for (int i = 0; i < resourceList.Count; i++)
        {
            tileResourceList[i] = resourceList[i];
        }
    }

    public void AddDiceNumberList(List<int> diceNumberList)
    {
        this.diceNumberList = new int[diceNumberList.Count];
        for (int i = 0; i < diceNumberList.Count; i++)
        {
            this.diceNumberList[i] = diceNumberList[i];
        }
    }

    public void AddPeripheralInfo(int mapSize, int numOfTiles)
    {
        this.mapSize = mapSize;
        this.numOfTiles = numOfTiles;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref hexCoords);
        serializer.SerializeValue(ref mapSize);
        serializer.SerializeValue(ref numOfTiles);
        serializer.SerializeValue(ref tileResourceList);
        serializer.SerializeValue(ref diceNumberList);
    }
}

[System.Serializable]
public struct TradeInfo : INetworkSerializable
{
    public List<Resource> request;
    public List<Resource> offering;

    public FixedString128Bytes reqString;
    public FixedString128Bytes offString;

    public event Action<List<Resource>, List<Resource>> Modified;

    public TradeInfo(List<Resource> request, List<Resource> offering)
    {
        this.request = request;
        this.offering = offering;

        reqString = "";
        offString = "";

        Modified = null;
}

    public void AddTo(Resource resource)
    {
        if (offering.Contains(resource))
            offering.Remove(resource);
        else
            request.Add(resource);

        Debug.Log($"request: {ListToString(request)}\noffering: {ListToString(offering)}");

        //if (Modified != null) Debug.Log("modified"); else Debug.Log("modified is null ;-;");
        Modified?.Invoke(request, offering);
    }

    public void RemoveFrom(Resource resource)
    {
        if (request.Contains(resource))
            request.Remove(resource);
        else
            offering.Add(resource);

        Debug.Log($"request: {ListToString(request)}\noffering: {ListToString(offering)}");

        //if (Modified != null) Debug.Log("modified"); else Debug.Log("modified is null ;-;");
        Modified?.Invoke(request, offering);
    }

    private Resource LetterToResource(char letter)
    {
        return Constants.letterMapping[letter];
    }

    public void StringifyContents()
    {
        // create the string:
        string M = "";

        // Loop through everything in request
        for (int i = 0; i < request.Count; i++)
        {
            //grab the resource as the first character
            char resource = request[i].ToString()[0];

            M += resource;
        }

        reqString = M;
        M = "";

        // Loop through everything in request
        for (int i = 0; i < offering.Count; i++)
        {
            //grab the resource as the first character
            char resource = offering[i].ToString()[0];

            M += resource;
        }

        offString = M;
    }

    public void DestringifyContents()
    {
        request = new List<Resource>();
        offering = new List<Resource>();

        // Loop through everything in reqString
        for (int i = 0; i < reqString.Length; i++)
        {
            request.Add(LetterToResource((char)reqString[i]));
        }

        // Loop through everything in reqString
        for (int i = 0; i < offString.Length; i++)
        {
            offering.Add(LetterToResource((char)offString[i]));
        }
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref reqString);
        serializer.SerializeValue(ref offString);
    }

    public void Clear()
    {
        Debug.Log("clearing " + (request != null).ToString() + " " + (offering != null).ToString());
        if (request != null)
            request.Clear();
        if (offering != null)
            offering.Clear();
        if (offString != "")
            offString = "";
        if (reqString != "")
            reqString = "";
        if (Modified != null) Debug.Log("modified"); else Debug.Log("modified is null ;-;");
        Modified?.Invoke(request, offering);
    }
    
    public string GetInternalState()
    {
        string internalState = "";

        if (request == null)
            internalState += "request: null" + "\n";
        else
            internalState += "request: " + request.ToString() + "\n";
        if (offering == null)
            internalState += "offering: null" + "\n";
        else
            internalState += "offering: " + offering.ToString() + "\n";
        if (reqString == "")
            internalState += "reqString: null" + "\n";
        else
            internalState += "reqString: " + reqString + "\n";
        if (offString == "")
            internalState += "offString: null" + "\n";
        else
            internalState += "offString: " + offString + "\n";

        return internalState;
    }

    public bool IsEmpty()
    {
        if (request != null)
            if (request.Count > 0)
                return false;
        if (offering != null)
            if (offering.Count > 0)
                return false;
        if (offString != "")
            if (offString.Length > 0)
                return false;
        if (reqString != "")
            if (reqString.Length > 0)
                return false;

        return true;
    }

    private string ListToString(List<Resource> resources)
    {
        string returnString = "[";
        for (int i = 0; i < resources.Count; i++)
        {
            returnString += resources[i].ToString();
            if (i != resources.Count - 1)
                returnString += ", ";
        }
        returnString += "]";
        return returnString;
    }
}

[System.Serializable]
public struct Inventory : INetworkSerializable
{
    public List<Resource> inventoryList;
    private FixedString128Bytes inventoryString;

    public event Action Modified;

    public Inventory(List<Resource> inventory)
    {
        this.inventoryList = inventory;
        this.inventoryString = "";

        Modified = null;
    }

    public Inventory(List<Resource> inventory, FixedString128Bytes inventoryS)
    {
        this.inventoryList = inventory;
        this.inventoryString = inventoryS;

        Modified = null;
    }

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        inventoryString = ResourceUtils.StringifyResources(inventoryList);
        serializer.SerializeValue(ref inventoryString);
    }

    public void AddToInventory(Resource resource)
    {
        inventoryList.Add(resource);
        string returnString = "[";
        for (int i = 0; i < inventoryList.Count; i++)
        {
            returnString += inventoryList[i].ToString();
            if (i != inventoryList.Count - 1)
                returnString += ", ";
        }
        returnString += "]";
        //Debug.Log("internal list: " + returnString);
        inventoryString = ResourceUtils.StringifyResources(inventoryList);
        //Debug.Log("internal string: " + inventoryString);
        Modified?.Invoke();
    }

    public void RemoveFromInventory(Resource resource)
    {
        inventoryList.Remove(resource);
        inventoryString = ResourceUtils.StringifyResources(inventoryList);
        Modified?.Invoke();
    }

    public void SetInvStr(FixedString128Bytes str)
    {
        string returnString = "[";
        for (int i = 0; i < inventoryList.Count; i++)
        {
            returnString += inventoryList[i].ToString();
            if (i != inventoryList.Count - 1)
                returnString += ", ";
        }
        returnString += "]";
        //Debug.Log($"trying to set invstr to {str.ToSafeString()}\ncurrently, inventory: {returnString}");
        inventoryString = str;
        //Debug.Log($"invstr after: {inventoryString}");
    }

    public void Clear()
    {
        if (inventoryList != null)
            inventoryList.Clear();

        Modified?.Invoke();
    }

    public string GetInternalState()
    {
        string internalState = "";

        if (inventoryList == null)
            internalState += "inventory: null" + "\n";
        else
            internalState += "inventory: " + inventoryList.ToString() + "\n";

        return internalState;
    }

    public bool ContainsAll(List<Resource> resources)
    {
        List<Resource> compareInventory = new List<Resource>();

        compareInventory.AddRange(inventoryList);

        /*if (resources == null)
            Debug.Log("resources is null");
        else
            Debug.Log("resources is not null");*/

        for (int i = 0; i < resources.Count; i++)
        {
            //if can't remove a resource from the list, means we don't have all the resources
            if (!compareInventory.Remove(resources[i]))
                return false;
        }

        return true;
    }

    public bool IsEmpty()
    {
        if (inventoryList != null)
            if (inventoryList.Count > 0)
                return false;

        return true;
    }

    public List<Resource> AsList()
    {
        string returnString = "[";
        for (int i = 0; i < inventoryList.Count; i++)
        {
            returnString += inventoryList[i].ToString();
            if (i != inventoryList.Count - 1)
                returnString += ", ";
        }
        returnString += "]";
        //Debug.Log("internal list: " + returnString);
        //Debug.Log("internal string: " + inventoryString);
        return inventoryList;
    }

    public FixedString128Bytes AsString()
    {
        string returnString = "[";
        for (int i = 0; i < inventoryList.Count; i++)
        {
            returnString += inventoryList[i].ToString();
            if (i != inventoryList.Count - 1)
                returnString += ", ";
        }
        returnString += "]";
        //Debug.Log("internal list: " + returnString);
        //Debug.Log("internal string: " + inventoryString);
        return inventoryString;
    }
}
public class GameManager : NetworkBehaviour
{
    #region Singleton Pattern
    //singleton pattern
    public static GameManager _instance;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this.gameObject);
        }
        else
        {
            _instance = this;
        }
    }
    #endregion

    public override void OnNetworkSpawn()
    {
        if (!IsOwner)
            Destroy(this);
    }

    void Start()
    {
        if (IsOwner)
        {
            
        }
        else
        {

        }
    }

    void Update()
    {
        
    }

    /*public void UpdatePlayerList()
    {
        playerList.Clear();
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
            playerList.Add(NetworkManager.Singleton.ConnectedClientsList[i].PlayerObject.gameObject.GetComponent<PlayerNetwork>());
    }*/
}
