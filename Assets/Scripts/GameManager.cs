using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Unity.Collections;
using System;
using UnityEditor.Rendering;
using Unity.VisualScripting;
using System.IO;
using System.Xml.Serialization;

public enum Resource
{
    Grain,
    Metal,
    Livestock,
    Stone,
    Wood,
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
        if (resource == Resource.Grain)
            return 'C';
        if (resource == Resource.Metal)
            return 'I';
        if (resource == Resource.Livestock)
            return 'M';
        if (resource == Resource.Stone)
            return 'G';
        if (resource == Resource.Wood)
            return 'B';
        if (resource == Resource.None)
            return '-';
        return '!';
    }

    public static Color GetColour(Resource resource)
    {
        if (resource == Resource.Grain)
            return new Color(184f / 255f, 250f / 255f, 145f / 255f);
        if (resource == Resource.Metal)
            return new Color(154f / 255f, 79f / 255f, 47f / 255f);
        if (resource == Resource.Livestock)
            return new Color(255f / 255f, 248f / 255f, 121f / 255f);
        if (resource == Resource.Stone)
            return new Color(185f / 255f, 185f / 255f, 185f / 255f);
        if (resource == Resource.Wood)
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

    public static FixedString128Bytes StringifyResources(List<Resource> resources)
    {
        // create the string:
        string M = "";
        FixedString128Bytes result = "";

        // Loop through everything in request
        for (int i = 0; i < resources.Count; i++)
        {
            //grab the resource as the first character
            char resource = resources[i].ToString()[0];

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

public struct PlayerInfo
{
    public ulong ID;
    public string name;
    public Color colour;
    public int points;

    public PlayerInfo(ulong ID, string name, Color colour, int points)
    {
        this.ID = ID;
        this.name = name;
        this.colour = colour;
        this.points = points;
    }
}

public static class PlayerUtils
{
    //im defining these here so that both the stringify and destringify operations reference and utilise the same characters for separating different values
    //this is really important as there are while loops used in destringifying the results and in order to avoid synchronisation issues if changes are made
    //the changes only need to be made here
    static char KeyValuePair = ':';
    static char NewEntry = '|';
    static char NewDataType = '&';
    static char EndData = '`';

    public static FixedString4096Bytes StringifyPlayerInfo(Dictionary<ulong, string> playerNames, Dictionary<ulong, Color> playerColours)
    {
        // create the string and its temp
        string temp = "";
        FixedString4096Bytes result = "";

        int lastEntryCounter = 0;
        // Loop through everything in request
        foreach (KeyValuePair<ulong, string> playerName in playerNames)
        {
            temp +=  playerName.Key.ToString() + KeyValuePair + playerName.Value;
            
            lastEntryCounter++;
            if (lastEntryCounter < playerNames.Count)
                temp += NewEntry;
        }

        temp += NewDataType;

        lastEntryCounter = 0;
        // Loop through everything in request
        foreach (KeyValuePair<ulong, Color> playerColour in playerColours)
        {
            temp += playerColour.Key.ToString() + KeyValuePair + SerialiseToXmlString(playerColour.Value);

            lastEntryCounter++;
            if (lastEntryCounter < playerColours.Count)
                temp += NewEntry;
        }

        temp += EndData;

        result = temp;

        Debug.Log($"playerNames: {DictionaryAsString<ulong, string>(playerNames)}");
        Debug.Log($"Stringify result: {result}");

        return result;
    }

    public static List<object> DestringifyPlayerInfo(FixedString4096Bytes playersInfoString)
    {
        try
        {
            List<object> playersInfo = new List<object>();

            Dictionary<ulong, string> playerNames = new Dictionary<ulong, string>();
            Dictionary<ulong, Color> playerColours = new Dictionary<ulong, Color>();

            //Debug.Log($"playersInfoString: {playersInfoString}");

            // Loop through everything in playersInfo string
            for (int i = 0; i < playersInfoString.Length; i++)
            {
                int crashPreventer = 0;

                //this loop gets each of the player names out and into the dictionary
                while ((char)playersInfoString[i] != NewDataType && (char)playersInfoString[i] != EndData)
                {
                    int crashPreventer2 = 0;
                    string tempKey = "";
                    string tempValue = "";

                    //this gets all the characters in the key section
                    while ((char)playersInfoString[i] != KeyValuePair && (char)playersInfoString[i] != NewEntry && (char)playersInfoString[i] != NewDataType && (char)playersInfoString[i] != EndData)
                    {
                        tempKey += (char)playersInfoString[i];
                        //Debug.Log($"i = {i} -> {i+1}\ntempKey:{tempKey}");
                        i++;

                        crashPreventer2++;
                        if (crashPreventer2 > 10000)
                            break;
                    }

                    i++;

                    //this gets all the characters in the Value section 
                    while ((char)playersInfoString[i] != NewEntry && (char)playersInfoString[i] != NewDataType && (char)playersInfoString[i] != EndData)
                    {
                        //Debug.Log($"{(char)playersInfoString[i]} != {NewEntry}");
                        //Debug.Log($"i = {i} -> {i + 1}\ntempValue:{tempValue}");
                        tempValue += (char)playersInfoString[i];
                        i++;

                        crashPreventer2++;
                        if (crashPreventer2 > 10000)
                            break;
                    }

                    Debug.Log($"N about to add {{ {tempKey}, {tempValue} }}");
                    Debug.Log($"N about to add {{ {int.Parse(tempKey)}, {tempValue} }}");
                    //some ugly conversions here to get from string to ulong *vomits*
                    playerNames.Add((ulong)int.Parse(tempKey), tempValue);

                    //Debug.Log($"i = {i} -> {i + 1}");

                    crashPreventer++;
                    if (crashPreventer > 10000)
                        break;
                }

                //Debug.Log($"playerNames: {DictionaryAsString<ulong, string>(playerNames)}");

                //making sure our next while loop actually runs
                if ((char)playersInfoString[i] == NewDataType)
                    i++;

                //this loop gets each of the player colours out and into the dictionary
                while ((char)playersInfoString[i] != NewDataType && (char)playersInfoString[i] != EndData)
                {
                    int crashPreventer2 = 0;
                    string tempKey = "";
                    string tempValue = "";

                    //this gets all the characters in the key section
                    while ((char)playersInfoString[i] != KeyValuePair && (char)playersInfoString[i] != NewEntry && (char)playersInfoString[i] != NewDataType && (char)playersInfoString[i] != EndData)
                    {
                        tempKey += (char)playersInfoString[i];
                        //Debug.Log($"i = {i} -> {i + 1}\ntempKey:{tempKey}");
                        i++;

                        crashPreventer2++;
                        if (crashPreventer2 > 10000)
                            break;
                    }

                    i++;

                    //this gets all the characters in the Value section 
                    while ((char)playersInfoString[i] != NewEntry && (char)playersInfoString[i] != NewDataType && (char)playersInfoString[i] != EndData)
                    {
                        //Debug.Log($"i = {i} -> {i + 1}\ntempValue:{tempValue}");
                        tempValue += (char)playersInfoString[i];
                        i++;

                        crashPreventer2++;
                        if (crashPreventer2 > 10000)
                            break;
                    }

                    //Debug.Log($"C about to add {{ {tempKey}, {tempValue} }}");
                    //some ugly conversions here to get from string to ulong *vomits*
                    playerColours.Add((ulong)int.Parse(tempKey), DeserialiseXmlString(tempValue));

                    //Debug.Log($"i = {i} -> {i + 1}");
                    //Debug.Log($"{i} < {playersInfoString.Length - 1}");
                    if (i < playersInfoString.Length - 1)
                        i++;

                    crashPreventer++;
                    if (crashPreventer > 10000)
                        break;
                }

                //Debug.Log($"playerColours: {DictionaryAsString<ulong, Color>(playerColours)}");
            }

            playersInfo.Add(playerNames);
            playersInfo.Add(playerColours);

            return playersInfo;
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            return null;
        }
    }

    //generic method !!!!! OMG MY GOD !!!  everybody look he is getting good at this whole programming thing ong ong fr fr
    public static string DictionaryAsString<T1,T2>(Dictionary<T1, T2> dictionary)
    {
        string result = "{ ";
        int lastEntryCounter = 0;

        foreach (KeyValuePair<T1, T2> pair in dictionary)
        {
            result += "{ ";
            result += pair.Key.ToString() + ", ";
            result += pair.Value.ToString() + " }";

            //this only adds a comma if the current loop is not the last
            lastEntryCounter++;
            if (lastEntryCounter < dictionary.Count)
                result += ", ";
        }

        result += " }";

        return result;
    }

    public static FixedString512Bytes SerialiseToXmlString(Color colour)
    {
        XmlSerializer serialiser = new XmlSerializer(typeof(Color));
        StringWriter sw = new StringWriter();
        serialiser.Serialize(sw, colour);
        return sw.ToString();
    }

    public static Color DeserialiseXmlString(string xmlString)
    {
        XmlSerializer serialiser = new XmlSerializer(typeof(Color));
        StringReader sr = new StringReader(xmlString);
        return (Color)serialiser.Deserialize(sr);
    }
}

static class Constants
{
    public static Dictionary<char, Resource> letterMapping = new Dictionary<char, Resource>() { { 'G', Resource.Grain }, { 'M', Resource.Metal }, { 'L', Resource.Livestock }, { 'S', Resource.Stone }, { 'W', Resource.Wood }, { '-', Resource.None } };
    public static Dictionary<int, Structure> idToStructure = new Dictionary<int, Structure>() { { 0, Structure.Village }, { 1, Structure.Road }, { 2, Structure.Township } };
    public static Dictionary<Structure, int> structureToID = new Dictionary<Structure, int>() { { Structure.Village, 0 }, { Structure.Road, 1 }, { Structure.Township, 2 } };
    public static Dictionary<Structure, int> structureToPoints = new Dictionary<Structure, int>() { { Structure.Village, 2 }, { Structure.Road, 0 }, { Structure.Township, 1 }, { Structure.None, 0 } };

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
