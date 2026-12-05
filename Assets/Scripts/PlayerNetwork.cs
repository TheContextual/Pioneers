using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerNetwork : NetworkBehaviour
{
    private NetworkVariable<ulong> playerWhoseTurnItIs = new NetworkVariable<ulong>(
        0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
        );

    private NetworkVariable<int> turnCounter = new NetworkVariable<int>(
        1,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
        );

    private NetworkVariable<bool> hasPrayed = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server
        );

    [SerializeField]
    private Inventory inventory = new Inventory();

    [SerializeField] private GameObject canvas;
    [SerializeField] private TradeInfo tradeBuilder = new TradeInfo(new List<Resource>(), new List<Resource>());

    [SerializeField] private Camera playerCamera;

    [SerializeField] private GameObject tradeUI;
    [SerializeField] private GameObject buildUI;
    [SerializeField] private GameObject prayUI;
    [SerializeField] private GameObject passTurnUI;
    [SerializeField] private GameObject turnUI;
    [SerializeField] private GameObject pauseButton;
    [SerializeField] private GameObject pauseUI;
    [SerializeField] private GameObject scoreUI;

    [SerializeField] private List<Buildings> buildings;

    [SerializeField] private GameObject tileManager;
    private TileManager tileManagerScript;

    public GameObject tradeNotifObject;
    public GameObject tradeCompleteObject;

    public GameObject godsMessageObject;

    private bool tradePending = false;

    private bool tradeCreatedSuccessfully;

    //the counter for how many people are still pending the trade
    private int offerees = 0;

    private GameObject tradeButton;
    private GameObject cancelButton;
    private GameObject transmuteButton;

    private int internalTurnCounter = -1;
    [SerializeField] private bool isMyTurn = false;

    ResourceGenSetting resourceGenSetting;

    [SerializeField] float transmuteChance = 100f;
    [SerializeField] float transmuteChanceDecrement = 2f;

    [SerializeField] private int points = 0;

    //these two are the properties of each player stored by each player
    [SerializeField] private string playerName;
    [SerializeField] private Color playerColour = Color.magenta;

    //these two are only used by the host to keep track of everyone else
    private Dictionary<ulong, string> playerNames = new Dictionary<ulong, string>();
    private Dictionary<ulong, Color> playerColours = new Dictionary<ulong, Color>();

    private bool CanMakeTrade
    {
        get { return tradeCreatedSuccessfully; }
        set
        {
            tradeCreatedSuccessfully = value;
            if (value == true)
            {
                TradeCreatedYes();
            }
            else
            {
                TradeCreatedNo();
            }
        }
    }
    public TradeInfo TradeBuilder
    {
        get;
        set;
    }

    //deletes player script on instances that are running locally on other machines
    public override void OnNetworkSpawn()
    {
        //if (!IsOwner)
        //    Destroy(this);
    }

    void SetResourceGen(ResourceGenSetting resourceGenSetting)
    {
        this.resourceGenSetting = resourceGenSetting;
    }

    void OnSceneLoad(Scene scene, LoadSceneMode scene2)
    {
        //Debug.Log($"player who called start? {OwnerClientId}\nare they owner? {IsOwner}");
        if (scene.name == "MainGame")
        {
            if (IsOwner)
                OnLoadMainGame();
        }
        if (scene.name == "MainMenu")
        {
            if (IsOwner)
                OnLoadMainMenu();
        }
    }

    void OnLoadMainGame()
    {
        //  ----------------------------------------
        //           PLAYER IN MAIN GAME CODE
        //  ----------------------------------------
        //Debug.Log($"IN MAIN GAME!!! name:{name} id: {OwnerClientId}");

        RenameSelf();

        if (IsOwner)
        {
            if (IsHost)
            {
                isMyTurn = true;

                playerNames.Add(OwnerClientId, playerName);
                playerColours.Add(OwnerClientId, playerColour);

                //need to put the game into that early placement phase where everyone gets to place somewhere
                //HELEPLPELPEPLEPL I DONT KNOW HOW TO GO ABOUT THIS
                // I did come up with an idea though 0-0. hear me out, each person gets a village placement and then pick 3 resources of the ones they don't have
            }

            if (!IsHost)
            {
                //we need to send the player name, and colour data to the host because we can't get it all from network manager at runtime
                SendPlayerDataServerRpc(OwnerClientId, playerName, playerColour);
            }


            playerCamera = GameObject.FindWithTag("MainCamera").GetComponent<Camera>();

            canvas = GameObject.FindWithTag("Canvas");
            if (tradeUI != null)
                tradeUI = Instantiate(tradeUI, canvas.transform);
            AddTradeUIFunctionality();

            if (buildUI != null)
                buildUI = Instantiate(buildUI, canvas.transform);
            AddBuildUIFunctionality();

            if (prayUI != null)
                prayUI = Instantiate(prayUI, canvas.transform);
            AddPrayUIFunctionality();

            if (passTurnUI != null)
                passTurnUI = Instantiate(passTurnUI, canvas.transform);
            AddPassTurnUIFunctionality();

            if (turnUI != null)
                turnUI = Instantiate(turnUI, canvas.transform);

            if (pauseUI != null)
                pauseUI = Instantiate(pauseUI, canvas.transform);
            AddPauseUIFunctionality();

            if (pauseButton != null)
                pauseButton = Instantiate(pauseButton, canvas.transform);
            AddPauseButtonFunctionality();

            if (scoreUI != null)
                scoreUI = Instantiate(scoreUI, canvas.transform);
            AddScoreUIFunctionality();

            tileManagerScript = Instantiate(tileManager, transform).GetComponent<TileManager>();

            if (IsHost)
                tileManagerScript.CreateNew(resourceGenSetting);
            else
                GetHostBoard();


            internalTurnCounter = turnCounter.Value;


            UpdateTurnInformation(playerWhoseTurnItIs.Value, turnCounter.Value);

            //testing :B
            AddToInventory(new List<Resource>() {
                Resource.Grain,
                Resource.Grain,
                Resource.Grain,
                Resource.Grain,
                Resource.Metal,
                Resource.Metal,
                Resource.Metal,
                Resource.Metal,
                Resource.Livestock,
                Resource.Livestock,
                Resource.Livestock,
                Resource.Livestock,
                Resource.Stone,
                Resource.Stone,
                Resource.Stone,
                Resource.Stone,
                Resource.Wood,
                Resource.Wood,
                Resource.Wood,
                Resource.Wood,
                Resource.Grain,
                Resource.Grain,
                Resource.Grain,
                Resource.Grain,
                Resource.Metal,
                Resource.Metal,
                Resource.Metal,
                Resource.Metal,
                Resource.Livestock,
                Resource.Livestock,
                Resource.Livestock,
                Resource.Livestock,
                Resource.Stone,
                Resource.Stone,
                Resource.Stone,
                Resource.Stone,
                Resource.Wood,
                Resource.Wood,
                Resource.Wood,
                Resource.Wood,
                Resource.Grain,
                Resource.Grain,
                Resource.Grain,
                Resource.Grain,
                Resource.Metal,
                Resource.Metal,
                Resource.Metal,
                Resource.Metal,
                Resource.Livestock,
                Resource.Livestock,
                Resource.Livestock,
                Resource.Livestock,
                Resource.Stone,
                Resource.Stone,
                Resource.Stone,
                Resource.Stone,
                Resource.Wood,
                Resource.Wood,
                Resource.Wood,
                Resource.Wood,
            }, OwnerClientId);

            //Debug.Log(name + " has spawned");
        }
        else
        {

        }
    }

    void OnLoadMainMenu()
    {
        //  ----------------------------------------
        //           PLAYER IN LOBBY CODE
        //  ----------------------------------------

        //Debug.Log("IN MAIN MENU!!!");

        if (IsOwner)
        {
            //Debug.Log($"localClientId of {OwnerClientId}: {NetworkManager.Singleton.LocalClientId}");

            if (IsHost)
            {
                //we want to subcribe to the method that detects when clients disconnect so we can update on other clients' screens
                NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;

                LobbyMenu._instance.onClickStart += StartGameServerRpc;

                LobbyMenu._instance.genSettingChange += SetResourceGen;
            }

            //we need to let the lobby know that we have joined and we should update the player list
            UpdatePlayerListPart1ServerRpc(998877665544332211);

            /*if (IsHost)
                LobbyMenu._instance.SetupHostUI();
            else
                LobbyMenu._instance.SetupClientUI();*/

            LobbyMenu._instance.playerDisconnecting += DisconnectProcedureInLobby;
        }
    }

    void OnFinishGame()
    {
        //Everything that needs to be done when a game is finished

        //Show leaderboard


        //Go back to the main menu
        DisconnectProcedureInGame();
    }

    void Start()
    {
        DontDestroyOnLoad(this);
        if (IsOwner)
        {
            SceneManager.sceneLoaded += OnSceneLoad;
            //Debug.Log($"Just subscribed OnSceneLoad: {OwnerClientId} {IsOwner}");
        }

        OnLoadMainMenu();
    }

    private Vector3 dragOrigin;
    private bool validDragForPanning;

    void Update()
    {
        if (SceneManager.GetActiveScene().name == "MainGame")
        {
            if (IsOwner)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    if (pauseButton != null)
                        pauseButton.GetComponentInChildren<Button>().onClick.Invoke();
                }

                if (!EventSystem.current.IsPointerOverGameObject())
                {
                    AllowCameraPan();
                    AllowZoom();
                }
                else
                {
                    validDragForPanning = false;
                    //allow drag n drop for villages and paths
                }
                AllowStartBuildDrag();
                AllowBuildDrag();
            }
        }
    }

    [ServerRpc(RequireOwnership = false)]
    void SendPlayerDataServerRpc(ulong playerID, string playerName, Color playerColour)
    {
        Debug.Log($"received call from Player{playerID} with name {playerName} and colour {playerColour}");
        if (!playerNames.ContainsKey(playerID))
        {
            //add the new player
            playerNames.Add(playerID, playerName);
            playerColours.Add(playerID, playerColour);
        }
    }

    Vector3 mousePos;

    private void AllowCameraPan()
    {
        if (Input.GetMouseButtonDown(0))
        {
            dragOrigin = playerCamera.ScreenToWorldPoint(Input.mousePosition);
            validDragForPanning = true;
        }

        if (Input.GetMouseButton(0) && validDragForPanning)
        {
            Vector3 difference = dragOrigin - playerCamera.ScreenToWorldPoint(Input.mousePosition);

            playerCamera.transform.position = ClampCameraMove(playerCamera.transform.position + difference);
        }
    }

    private Vector3 ClampCameraMove(Vector3 attemptedPosition)
    {
        float cameraHeight = playerCamera.orthographicSize;
        float cameraWidth = playerCamera.orthographicSize * playerCamera.aspect;

        float minX = tileManagerScript.minX - cameraWidth;
        float maxX = tileManagerScript.maxX + cameraWidth;
        float minY = tileManagerScript.minY - cameraHeight;
        float maxY = tileManagerScript.maxY + cameraHeight;

        float newX = Mathf.Clamp(attemptedPosition.x, minX, maxX);
        float newY = Mathf.Clamp(attemptedPosition.y, minY, maxY);

        return new Vector3(newX, newY, attemptedPosition.z);
    }

    [SerializeField] private float zoomMultiplier, minCameraSize, maxCameraSize, zoomSmoothTime, currentZoom, zoomVelocity;

    private void AllowZoom()
    {
        float scrollValue = Input.GetAxis("Mouse ScrollWheel");

        //storing the value of the mouse before zoom for later
        Vector3 mousePos = new Vector3();
        if (scrollValue != 0)
            mousePos = playerCamera.ScreenToWorldPoint(Input.mousePosition);

        currentZoom -= scrollValue * zoomMultiplier;
        currentZoom = Mathf.Clamp(currentZoom, minCameraSize, maxCameraSize);

        //took out smoothing as it broke 'zoom towards mouse'
        //playerCamera.orthographicSize = Mathf.SmoothDamp(playerCamera.orthographicSize, currentZoom, ref zoomVelocity, zoomSmoothTime);
        playerCamera.orthographicSize = currentZoom;

        //clamping it after pure zoom
        playerCamera.transform.position = ClampCameraMove(playerCamera.transform.position);

        //moving the camera based on the difference between the mouse position before and after the zoom
        if (scrollValue != 0)
        {
            Vector3 difference = mousePos - Camera.main.ScreenToWorldPoint(Input.mousePosition);
            //Debug.Log("Camera: (" + playerCamera.transform.position.x + "," + playerCamera.transform.position.y + ") | Mouse: (" + mousePos.x + "," + mousePos.y + ") | Difference: (" + difference.x + "," + difference.y + ")");

            playerCamera.transform.position += difference;
        }
    }

    private bool draggingBuild = false;
    private List<RaycastResult> raycastResults = new List<RaycastResult>();
    private Buildings building;
    private Image buildingImage;

    private void AllowStartBuildDrag()
    {
        //start drag
        if (Input.GetMouseButtonDown(0))
        {
            //check if we are over an approriate drag zone
            //runs a raycast for UI elements
            PointerEventData mouse = new PointerEventData(EventSystem.current);
            mouse.position = Input.mousePosition;
            EventSystem.current.RaycastAll(mouse, raycastResults);

            //in case we hit any UI elements
            if (raycastResults.Count > 0)
            {
                foreach (RaycastResult result in raycastResults)
                {
                    if (result.gameObject.CompareTag("BuildZoneDragStart"))
                    {
                        //start the drag
                        result.gameObject.GetComponent<BuildZoneFunctionality>().StartNewDrag(AllowBuildDrag);
                    }
                }
            }
        }
    }

    private void AllowBuildDrag()
    {
        //while drag
        if (Input.GetMouseButton(0) && draggingBuild == true)
        {
            //update position of sprite we are dragging
            buildingImage.transform.position = Input.mousePosition;
            TryPreviewStructure();
        }

        //end drag
        if (Input.GetMouseButtonUp(0) && draggingBuild == true)
        {
            StartDropBuilding();
        }
    }

    public void AllowBuildDrag(bool startDrag, Buildings building)
    {
        draggingBuild = startDrag;
        this.building = building;
        //this to instantiate little png that follows the cursor, shit eh?
        GameObject buildImageObject = new GameObject();
        buildImageObject.AddComponent<Image>().sprite = building.image;
        buildImageObject.GetComponent<Image>().rectTransform.sizeDelta = new Vector2(10, 10); //!!!THIS LINE IS WHERE YOU CAN CUSTOMISE SIZE OF PNG THAT FOLLOWS CURSOR!!!!
        buildingImage = Instantiate(buildImageObject.GetComponent<Image>(), Input.mousePosition, new Quaternion(), canvas.transform);
        Destroy(buildImageObject);
    }


    // lets explain why we are checking the raycast logic on the player network script and not tile manager where it should be
    // previews can happen entirely client side so they aren't a problem. However, placing a structure requires a serverRPC call
    // logically, if we were processing the raycast hit on the tilemanager we would need to go back up the hierarchy to playernetwork
    // to call a serverrpc, which would eventually go back down to tile manager and down to placenodes.
    //
    // SO, what does that mean?
    //
    // in order to avoid going down to tilemanager to go back up and then down again we need to calculate the hit logic in playernetwork
    // this also means i needed to move the code for previews up as well for consistency

    RaycastHit2D previousHit;
    private void TryPreviewStructure()
    {
        mousePos = playerCamera.ScreenToWorldPoint(Input.mousePosition);

        RaycastHit2D hit = Physics2D.Raycast(mousePos, Vector2.zero);

        PlaceNode node = null;
        PlaceNode previousNode = null;

        bool nodeFound = false;
        bool previousNodeFound = false;

        if (hit)
            nodeFound = hit.transform.TryGetComponent<PlaceNode>(out node);
        if (previousHit)
            previousNodeFound = previousHit.transform.TryGetComponent<PlaceNode>(out previousNode);

        if (nodeFound)
        {
            if (!previousHit)
                previousHit = hit;

            if (hit.transform != previousHit.transform)
            {
                tileManagerScript.TryPreviewStructure(node.ID, building, playerColour, OwnerClientId);
                if (previousNodeFound)
                    tileManagerScript.ClearPreview(previousNode.ID);

                previousHit = hit;
            }

            return;
        }

        if (previousNodeFound)
            tileManagerScript.ClearPreview(previousNode.ID);
        previousHit = new RaycastHit2D();
    }

    private void StartDropBuilding()
    {
        draggingBuild = false;
        mousePos = playerCamera.ScreenToWorldPoint(Input.mousePosition);

        RaycastHit2D hit = Physics2D.Raycast(mousePos, Vector2.zero);

        if (hit)
        {
            // unfortunately, RaycastHit2D and Transform are not serializable values so we need the placeNode ID before we can make any network calls
            PlaceNode node;
            PlaceNode previousNode;
            if (hit.transform.TryGetComponent<PlaceNode>(out node))
            {
                if (previousHit)
                    if (previousHit.transform.TryGetComponent<PlaceNode>(out previousNode))
                        tileManagerScript.ClearPreview(previousNode.ID);
                tileManagerScript.ClearPreview(node.ID);

                // serialising building
                int iBuilding = buildings.IndexOf(building);
                DropBuildingServerRpc(node.ID, iBuilding, playerColour, OwnerClientId);
            }
        }

        Destroy(buildingImage.gameObject);
    }

    [ServerRpc(RequireOwnership = false)]
    void DropBuildingServerRpc(int nodeID, int iBuilding, Color playerColour, ulong ownerID)
    {
        // in here we are going to need to process the logic for dropping a building
        // but for now we can just go right through and call our client rpcs

        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().DropBuildingClientRpc(nodeID, iBuilding, playerColour, ownerID);
        }
    }

    [ClientRpc]
    void DropBuildingClientRpc(int nodeID, int iBuilding, Color playerColour, ulong ownerID)
    {
        if (IsOwner)
        {
            // deserialising building index
            Buildings building = buildings[iBuilding];
            FinaliseDropBuilding(nodeID, building, playerColour, ownerID);
        }
    }

    private void FinaliseDropBuilding(int nodeID, Buildings building, Color playerColour, ulong ownerID)
    {
        tileManagerScript.TryPlaceStructure(nodeID, building, playerColour, ownerID);
    }    

    //Important to note: this method is only called when the code is already on the server, so no need to call server rpc
    [ClientRpc]
    public void ScorePointsClientRpc(ulong ownerId, int numPoints)
    {
        //Debug.Log($"Player {ownerId} scored {numPoints}");
        ScoreboardManager scoreboardManager = scoreUI.GetComponent<ScoreboardManager>();
        scoreboardManager.AddPlayerPoints(ownerId, numPoints);
        scoreboardManager.UpdateVisualScoreboard();
    }

    void UpdateTurnCounterVisual()
    {
        turnUI.transform.GetChild(0).GetChild(0).GetComponent<TextMeshProUGUI>().text = internalTurnCounter.ToString();
        turnUI.transform.GetChild(1).GetChild(0).GetComponent<TextMeshProUGUI>().text = isMyTurn.ToString();
    }

    public void UpdateTurnInformation(ulong player, int turn)
    {
        //ideally this code should be used but, network variables update slower than RPCs soooo they don't sync by the time this gets called
        //internalTurnCounter = turnCounter.Value;
        //isMyTurn = OwnerClientId == playerWhoseTurnItIs.Value ? true : false;

        internalTurnCounter = turn;
        isMyTurn = OwnerClientId == player ? true : false;

        if (IsOwner)
            UpdateTurnCounterVisual();
    }

    void PassTurn()
    {
        PassTurnServerRpc(OwnerClientId);
    }

    void Pray()
    {
        PrayServerRpc(OwnerClientId);
    }

    void PrayerResult(int diceResult)
    {
        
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

    public void AddToInventory(List<Resource> resources, ulong requesterID)
    {
        FixedString128Bytes resourceString = ResourceUtils.StringifyResources(resources);
        AddToInventoryServerRpc(resourceString, requesterID);
    }

    private void RemoveFromInventory(List<Resource> resources, ulong requesterID)
    {
        //play animation

        FixedString128Bytes resourceString = ResourceUtils.StringifyResources(resources);
        RemoveFromInventoryServerRpc(resourceString, requesterID);
    }

    public void ClearTradeBuilder()
    {
        tradeBuilder.Clear();
    }

    void UpdateInventoryUI()
    {
        //print($"Updating inventory ui: {inventory.AsString()}");
        tradeUI.GetComponent<InventoryUIFunctionality>().UpdateUI(inventory);
        //yes the inventory is integrated into the tradeUI, you're welcome :D
    }

    void AddPauseUIFunctionality()
    {
        //get all the buttons in the pause menu
        foreach (Button button in pauseUI.GetComponentsInChildren<Button>())
        {
            if (button.gameObject.name == "Resume")
            {
                button.onClick.AddListener(() =>
                {
                    pauseUI.SetActive(false);
                });
            }
            if (button.gameObject.name == "Options")
            {
                //need to implement some options
            }
            if (button.gameObject.name == "Exit")
            {
                button.onClick.AddListener(() =>
                {
                    DisconnectProcedureInGame();
                });
            }
        }

        pauseUI.SetActive(false);
    }

    void AddPauseButtonFunctionality()
    {
        pauseButton.GetComponentInChildren<Button>().onClick.AddListener(() =>
        {
            pauseUI.SetActive(!pauseUI.activeSelf);
        });
    }

    void AddPassTurnUIFunctionality()
    {
        passTurnUI.transform.GetChild(0).GetComponent<Button>().onClick.AddListener(() =>
        {
            PassTurn();
        });
    }

    void AddPrayUIFunctionality()
    {
        prayUI.transform.GetChild(0).GetComponent<Button>().onClick.AddListener(() =>
        {
            Pray();
        });
    }

    void AddScoreUIFunctionality()
    {
        AddScoreUIFunctionalityServerRpc(OwnerClientId);
    }

    [ServerRpc(RequireOwnership = false)]
    void AddScoreUIFunctionalityServerRpc(ulong requesterID)
    {
        //Dictionary<ulong, string> playerNames = new Dictionary<ulong, string>();
        //Dictionary<ulong, Color> playerColours = new Dictionary<ulong, Color>();
        //
        //for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        //{
        //    Debug.Log($"playerNamebeingprinted: {NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().playerName}");
        //    playerNames.Add((ulong)i, NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().playerName);
        //    playerColours.Add((ulong)i, NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().playerColour);
        //}

        FixedString4096Bytes playersInfoString = PlayerUtils.StringifyPlayerInfo(playerNames, playerColours);

        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().AddScoreUIFunctionalityClientRpc(playersInfoString);
        }
    }

    [ClientRpc]
    void AddScoreUIFunctionalityClientRpc(FixedString4096Bytes playersInfoString)
    {
        List<object> playersInfoResult = PlayerUtils.DestringifyPlayerInfo(playersInfoString);

        Dictionary<ulong, string> playerNames = (Dictionary<ulong, string>)playersInfoResult[0];
        Dictionary<ulong, Color> playerColours = (Dictionary<ulong, Color>)playersInfoResult[1];

        //Debug.Log($"playerNames: {PlayerUtils.DictionaryAsString<ulong, string>(playerNames)}:");
        //Debug.Log($"playerColours: {PlayerUtils.DictionaryAsString<ulong, Color>(playerColours)}");        

        if (scoreUI != null)
        {
            ScoreboardManager scoreboardManager = scoreUI.GetComponent<ScoreboardManager>();

            //this is dangerous, we are iterating over TWO dictionaries
            //there is no guarantee that both dictionaries will have the same count and we are just assuming/hoping
            foreach (KeyValuePair<ulong, string> pair in playerNames)
            {
                scoreboardManager.playerList.Add(new PlayerInfo(pair.Key, playerNames[pair.Key], playerColours[pair.Key], 0));
            }

            scoreboardManager.UpdateVisualScoreboard();
        }
    }

    void AddBuildUIFunctionality()
    {
        //Nothing to see here... :)
    }

    int CheckOccurances(List<Resource> resources, Resource resource)
    {
        int count = 0;

        for (int i = 0; i < resources.Count; i++)
        {
            if (resources[i] == resource)
                count++;
        } 

        return count;
    }

    void TradeBuilderAddTo(Resource resource)
    {
        tradeBuilder.AddTo(resource);
    }

    void TradeBuilderRemoveFrom(Resource resource)
    {
        //in case we are offering less than what we have available
        if (CheckOccurances(tradeBuilder.offering, resource) < CheckOccurances(inventory.inventoryList, resource))
            tradeBuilder.RemoveFrom(resource);
        else if (CheckOccurances(tradeBuilder.request, resource) > 0)    //we're also allowing things to get removed if the current state is request (cos removing while request is active reduces the request, not increase offering)
            tradeBuilder.RemoveFrom(resource);
        else
            Debug.Log("Don't have any more of that resource to give");
    }

    void AddTradeUIFunctionality()
    {
        GameObject tradeUI = GameObject.FindWithTag("Trade UI");

        //Debug.Log($"in function: tradeUI is null {tradeUI == null}");

        //order in which functions are called seems to be back to front, so because i want this to get called last i need to subscribe first before the buttons
        tradeBuilder.Modified += CheckTransmute;
        foreach (CustomButton customButton in tradeUI.GetComponentsInChildren<CustomButton>())
        {
            tradeBuilder.Modified += customButton.UpdateSelf;
            customButton.addToMethod = TradeBuilderAddTo;
            customButton.removeFromMethod = TradeBuilderRemoveFrom;
            customButton.UpdateSelf(tradeBuilder.request, tradeBuilder.offering);
        }

        tradeButton = GameObject.FindWithTag("Trade Button");

        tradeButton.GetComponent<Button>().onClick.AddListener(() =>
        {
            CreateTradeOffer();
        });

        cancelButton = GameObject.FindWithTag("Cancel Button");

        cancelButton.GetComponent<Button>().onClick.AddListener(() =>
        {
            CancelTrade();
        });

        cancelButton.SetActive(false);

        transmuteButton = GameObject.FindWithTag("Transmute Button");

        transmuteButton.GetComponent<Button>().onClick.AddListener(() =>
        {
            Transmute();
        });

        transmuteButton.SetActive(false);
    }

    void Transmute()
    {
        tradeBuilder.StringifyContents();

        //then actually convert the things and alert all players afterwards
        TransmuteServerRpc(tradeBuilder, OwnerClientId);
    }

    void CheckTransmute(List<Resource> request, List<Resource> offering)
    {
        Debug.Log($"transmutation chance: {transmuteChance}");
        int transmutationTokens = HowManyTimesCanWeTransmute(request, offering);
        //Debug.Log($"transmutationTokens: {transmutationTokens}");
        if (transmutationTokens > 0)
            transmuteButton.SetActive(true);
        else
            transmuteButton.SetActive(false);
    }

    int HowManyTimesCanWeTransmute(List<Resource> request, List<Resource> offering)
    {
        //offering = new List<Resource>(offering);
        //request = new List<Resource>(request);

        //if the request is not equal to the offering divided by 4
        if (request.Count != (float)offering.Count / 4)
            return 0;

        offering.Sort();
        Resource resource = new Resource();
        //offerings need to be in groups of singular 4 resources
        for (int i = 0; i < offering.Count; i++)
        {
            //if we are a multiple of 4
            if (i % 4 == 0)
                resource = offering[i];
            //if we are not the first in a list of 4, we need to be the same as the first
            else if (resource != offering[i])
                return 0;
        }

        return request.Count;
    }

    void GetHostBoard()
    {
        GetHostBoardServerRpc();
    }

    void CreateTradeOffer()
    {
        if (!tradeBuilder.IsEmpty())
        {
            Debug.Log(TryCreateTradeOffer());
        }
        else
        {
            Debug.Log("Trade builder is empty");
        }
    }

    void CancelTrade()
    {
        if (tradePending)
        {
            tradePending = !tradePending;
            offerees = 0;
            DeleteAllTradeNotificationsServerRpc();
            cancelButton.SetActive(false);
            tradeButton.SetActive(true);
        }
        else
            Debug.Log("Trade not pending");
    }

    string TryCreateTradeOffer()
    {
        if (ResourceUtils.CompareContains(tradeBuilder.offering, inventory.AsList()) == true)
        {
            if (playerWhoseTurnItIs.Value == OwnerClientId)
            {
                cancelButton.SetActive(true);
                tradeButton.SetActive(false);
                GetPlayerCount(OwnerClientId);
                tradePending = true;
                tradeBuilder.StringifyContents();
                TryCreateTradeOfferServerRpc(tradeBuilder);
            }
            else
            {
                return "Failed to create trade, it is not your turn";
            }
        }
        else
        {
            return "Failed to create trade, you do not possess the resources to make this offering";
        }

        return "";
    }

    void TradeCreatedYes()
    {
        //Debug.Log("Trade Created YES!");
    }
    void TradeCreatedNo()
    {
        //Debug.Log("Trade Created NO!");
    }

    void GetPlayerCount(ulong senderID)
    {
        GetPlayerCountServerRpc(senderID);
    }

    public bool CanTrade(TradeInfo tradeInfo)
    {
        tradeInfo.DestringifyContents();
        Debug.Log("contains all? " + ListToString(tradeInfo.request));
        if (inventory.ContainsAll(tradeInfo.request))
            return true;
        else
            return false;
    }

    void RenameSelf()
    {
        string newName = "";

        //chops off "(Clone)" from the player object name
        for (int i = 0; i < name.Length - 7; i++)
        {
            newName += name[i];
        }

        //adds the client id
        newName += OwnerClientId.ToString();

        /* DEPRECATED!!!! (▀̿Ĺ̯▀̿ ̿) irrelevant now (͡ ͡° ͜ つ ͡͡°)
        //lets us know whether host or client
        if (IsHost)
            newName += " (Host)";
        else
            newName += " (Client)";
        */

        name = newName;

        playerName = newName;
    }

    public void CommitTradeOffer(ulong tradeInitiator, ulong receiver, TradeInfo tradeInfo)
    {
        tradeInfo.StringifyContents();
        CommitTradeOfferServerRpc(tradeInitiator, receiver, tradeInfo);
    }

    public void RejectTradeOffer(ulong tradeInitiator, ulong receiver, TradeInfo tradeInfo)
    {
        CantMakeTradeServerRpc(tradeInfo, tradeInitiator, receiver);
    }

    public void PrintTradeOffer(TradeInfo ATradeInfo)
    {
        string printString = "";

        printString += "Request: ";
        for (int i = 0; i < ATradeInfo.request.Count; i++)
        {
            printString += ATradeInfo.request[i].ToString() + ", ";
        }

        printString += "\nOffering: ";
        for (int j = 0; j < ATradeInfo.offering.Count; j++)
        {
            printString += ATradeInfo.offering[j].ToString() + ", ";
        }

        printString += "\n";
        Debug.Log(printString);
    }

    public bool CheckTradeOfferRequirements(TradeInfo tradeInfo, ulong senderID)
    {
        tradeInfo.DestringifyContents();

        //if we sent the trade offer
        if (senderID == OwnerClientId)
        {
            Debug.Log(name + " cannot trade because they made the trade");
            //CheckIfCanUptrade(tradeInfo, senderID);
            //^^^ this doesn't feel like the right place to do this
            //we ideally want to make a popup asking if they would like to uptrade and they can accept
            //IDEA: uptrading increases your perception with the gods so you are more likely to get bonus resources (maybe) or maybe if you trade with each other you gain favourability?
            return false;
        }

        //if we do not meet the requirements
        if (!CanTrade(tradeInfo))
        {
            Debug.Log(name + " cannot make this trade, insufficient resources");
            return false;
        }
        else
        {
            Debug.Log(name + " can make this trade");
            return true;
        }
    }

    void CreateNotificationForPendingTrade(TradeInfo tradeInfo, ulong senderID)
    {
        //Debug.Log(name);
        tradeInfo.DestringifyContents();
        TradeNotifFunctionality notif = Instantiate(tradeNotifObject, canvas.transform).GetComponent<TradeNotifFunctionality>();
        notif.SetOwner(this);
        notif.DisplayTradeDetails(tradeInfo);
        notif.SetupButtons(OwnerClientId, senderID);

        Debug.Log("Client: Alert! Incoming Trade Offer from " + senderID.ToString() + "!");
        PrintTradeOffer(tradeInfo);
    }

    void CreateNotificationForCompletedTrade(string nameOfSendingPlayer, string nameOfReceivingPlayer, TradeInfo tradeInfo)
    {
        tradeInfo.DestringifyContents();
        if (canvas != null)
        {
            TradeCompFunctionality notif = Instantiate(tradeCompleteObject, canvas.transform).GetComponent<TradeCompFunctionality>();
            notif.SetOwner(this);
            notif.DisplayTradeDetails(nameOfReceivingPlayer, nameOfSendingPlayer, tradeInfo);
            notif.CountdownToExtinction(3);
        }
    }

    void CreateNotificationForGods(int result)
    {
        if (canvas != null)
        {
            GodsMessageFunctionality notif = Instantiate(godsMessageObject, canvas.transform).GetComponent<GodsMessageFunctionality>();
            notif.SetOwner(this);
            notif.DisplayResult(result);
            notif.CountdownToExtinction(3);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void UpdateTransmuteChanceServerRpc(float transmuteChanceDecrement, int transmutationTokens)
    {
        UpdateTransmuteChanceClientRpc(transmuteChanceDecrement, transmutationTokens);
    }

    [ClientRpc]
    private void UpdateTransmuteChanceClientRpc(float transmuteChanceDecrement, int transmutationTokens)
    {
        for (int i = 0; i < transmutationTokens; i++)
            transmuteChance -= transmuteChanceDecrement;
        UpdateTransmuteButtonColour();
    }

    void UpdateTransmuteButtonColour()
    {
        tradeUI.GetComponent<InventoryUIFunctionality>().UpdateTransmute(transmuteChance);
    }

    [ServerRpc(RequireOwnership = false)]
    private void TransmuteServerRpc(TradeInfo tradeInfo, ulong whoDidIt)
    {
        tradeBuilder.DestringifyContents();

        bool success;

        //to know how much to decrease the chance of succession later on
        int transmutationTokens = HowManyTimesCanWeTransmute(tradeBuilder.request, tradeBuilder.offering);

        int numberOfSucesses = 0;

        //we checking if that player can transmute, on the server :D (never trust the client)
        for (int i = 0; i < transmutationTokens; i++)
        {
            float randomNumber = UnityEngine.Random.Range(0, 100f);

            //in case we got the transmute
            if (randomNumber < transmuteChance)
                numberOfSucesses++;
        }

        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().AlertTransmuteClientRpc(tradeInfo, whoDidIt, numberOfSucesses, transmutationTokens);
        }
    }

    [ClientRpc]
    private void AlertTransmuteClientRpc(TradeInfo tradeInfo, ulong whoDidIt, int numberOfSucesses, int transmutationTokens)
    {
        if (IsOwner)
        {
            tradeInfo.DestringifyContents();

            //if we were the ones who requested to transmute
            if (whoDidIt == OwnerClientId)
            {
                //make a copy of their requests because we need to modify the list to determine what they get
                Resource[] requestCopyArray = new Resource[tradeInfo.request.Count];
                tradeInfo.request.CopyTo(requestCopyArray);
                List<Resource> requestCopy = requestCopyArray.ToList();

                List<Resource> whatTheyGet = new List<Resource>();

                //process the successes and fails based on number of sucesses
                for (int i = 0; i < numberOfSucesses; i++)
                {
                    //randomly picks resources user has asked for based on number of successes they had
                    int randomPick = UnityEngine.Random.Range(0, requestCopy.Count);

                    whatTheyGet.Add(requestCopy[randomPick]);

                    requestCopy.RemoveAt(randomPick);
                }

                RemoveFromInventory(tradeInfo.offering, whoDidIt);
                AddToInventory(whatTheyGet, whoDidIt);
                ClearTradeBuilder();
                DisplayCompletedTradeToAllServerRpc(whoDidIt, whoDidIt, tradeInfo);
                UpdateTransmuteChanceServerRpc(transmuteChanceDecrement, numberOfSucesses);

                /*if (success)  ||| Legacy Code, testing new stuff above to see if it works :)
                {
                    RemoveFromInventory(tradeInfo.offering, whoDidIt);
                    AddToInventory(tradeInfo.request, whoDidIt);
                    ClearTradeBuilder(); //^^ and deletes all other notifications since the trade has been completed
                    DisplayCompletedTradeToAllServerRpc(whoDidIt, whoDidIt, tradeInfo);
                    UpdateTransmuteChanceServerRpc(transmuteChanceDecrement, transmutationTokens);
                }
                else
                {
                    RemoveFromInventory(tradeInfo.offering, whoDidIt);
                    ClearTradeBuilder(); //^^ and deletes all other notifications since the trade has been completed
                    Debug.Log("You failed to transmute!");
                }*/
            }
            else
            {
                //Debug.Log($"Player {whoDidIt} {(success ? "transmuted!" : "tried to transmute!")}");
            }
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void TryCreateTradeOfferServerRpc(TradeInfo tradeInfo)
    {
        tradePending = true;
        Debug.Log("The server has received an attempt to make a trade offer by " + OwnerClientId.ToString() + " !\n" + "PlayerList Count " + NetworkManager.Singleton.ConnectedClientsList.Count);
        //calls the alert trade offer on all players' screens...      hopefully...
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().AlertTradeOfferClientRpc(tradeInfo, OwnerClientId);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void CantMakeTradeServerRpc(TradeInfo tradeInfo, ulong senderID, ulong refuserID)
    {
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().CantMakeTradeClientRpc(tradeInfo, senderID, refuserID);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void DeleteAllTradeNotificationsServerRpc()
    {
        //delete hehehehar
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().DeleteAllTradeNotificationsClientRpc();
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void GetPlayerCountServerRpc(ulong senderID)
    {
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().GetPlayerCountClientRpc(senderID, NetworkManager.ConnectedClients.Count);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void GetHostBoardServerRpc()
    {
        MapInfo mapInfo = NetworkManager.ConnectedClients[0].PlayerObject.GetComponent<PlayerNetwork>().tileManagerScript.GetMapInfo();
        if (mapInfo.tileResourceList == null)
            Debug.Log("Resources Null");
        if (mapInfo.diceNumberList == null)
            Debug.Log("Dice Numbers Null");

        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().GetHostBoardClientRpc(mapInfo, OwnerClientId);
        }
    }

    [ClientRpc]
    private void GetHostBoardClientRpc(MapInfo mapInfo, ulong senderID)
    {
        //this is after the request has gone to the host and they have given us their mapInfo
        if (IsOwner)
        {
            if (OwnerClientId == senderID)
            {
                if (mapInfo.tileResourceList == null)
                    Debug.Log("Resources Null");
                if (mapInfo.diceNumberList == null)
                    Debug.Log("Dice Numbers Null");
                //Tile manager copy create here
                tileManagerScript.CopyCreate(mapInfo);
            }
        }
    }

    [ClientRpc]
    private void GetPlayerCountClientRpc(ulong senderID, int playerCount)
    {
        if (IsOwner)
        {
            if (OwnerClientId == senderID)
            {
                offerees = playerCount;
            }
        }
    }

    [ClientRpc]
    private void DeleteAllTradeNotificationsClientRpc()
    {
        //delete hehehehar 2
        GameObject[] notifications = GameObject.FindGameObjectsWithTag("Trade Notif");
        for (int i = 0; i < notifications.Length; i++)
        {
            Destroy(notifications[i]);
        }
    }

    [ClientRpc]
    private void CantMakeTradeClientRpc(TradeInfo tradeInfo, ulong senderID, ulong refuserID)
    {
        if (IsOwner)
        {
            tradeInfo.DestringifyContents();
            Debug.Log("The client, " + refuserID.ToString() + " has refused the trade offer from " + senderID.ToString());
            //if I was the one who sent it
            if (senderID == OwnerClientId)
            {
                offerees--;
                if (offerees <= 0)
                    CancelTrade();
            }
        }
    }

    [ClientRpc]
    //this will run on all client PCs
    private void AlertTradeOfferClientRpc(TradeInfo tradeInfo, ulong senderID)
    {
        if (IsOwner)
        {
            Debug.Log("This client, " + name + ", has been told of a trade from " + senderID.ToString());
            CanMakeTrade = CheckTradeOfferRequirements(tradeInfo, senderID);
            //Debug.Log("Trade result: " + TradeCreatedSuccessfully);
            if (CanMakeTrade)
            {
                CreateNotificationForPendingTrade(tradeInfo, senderID);
            }
            else
            {
                //calls back to the person who made the trade to tell them they can't
                //tradeInfo.StringifyContents();
                CantMakeTradeServerRpc(tradeInfo, senderID, OwnerClientId);
            }
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void CommitTradeOfferServerRpc(ulong from, ulong to, TradeInfo tradeInfo)
    {
        Debug.Log("From: " + from.ToString() + " | To: " + to.ToString());
        NetworkManager.Singleton.ConnectedClients[from].PlayerObject.GetComponent<PlayerNetwork>().FinalisingTradeClientRpc(from, to, tradeInfo);
        NetworkManager.Singleton.ConnectedClients[to].PlayerObject.GetComponent<PlayerNetwork>().FinalisingTradeClientRpc(from, to, tradeInfo);
    }

    [ClientRpc]
    private void FinalisingTradeClientRpc(ulong from, ulong to, TradeInfo tradeInfo)
    {
        tradeInfo.DestringifyContents();
        if (IsOwner)
        {
            if (OwnerClientId == from)
            {
                RemoveFromInventory(tradeInfo.offering, OwnerClientId);
                AddToInventory(tradeInfo.request, OwnerClientId);
                CancelTrade(); //this doesn't actually 'cancel' the trade, just switches the trade button back 
                ClearTradeBuilder(); //^^ and deletes all other notifications since the trade has been completed
                DisplayCompletedTradeToAllServerRpc(from, to, tradeInfo);
            }
            else if (OwnerClientId == to)
            {
                RemoveFromInventory(tradeInfo.request, OwnerClientId);
                AddToInventory(tradeInfo.offering, OwnerClientId);
            }
            else
            {
                Debug.Log("i, " + name + " am neither from nor to");
            }
        }
    }

    //VVVVVV pops up a notification on everyone's game for a few seconds to show the trade that has just occurred
    [ServerRpc(RequireOwnership = false)]
    private void DisplayCompletedTradeToAllServerRpc(ulong from, ulong to, TradeInfo tradeInfo)
    {
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().DisplayCompletedTradeToAllClientRpc(NetworkManager.Singleton.ConnectedClients[from].PlayerObject.name, NetworkManager.Singleton.ConnectedClients[to].PlayerObject.name, tradeInfo);
        }
    }

    [ClientRpc]
    private void DisplayCompletedTradeToAllClientRpc(string from, string to, TradeInfo tradeInfo)
    {
        //creates the trade popup with the correct information
        CreateNotificationForCompletedTrade(from, to, tradeInfo);
    }

    public void TryConstructOnCornerPlayerNetwork(Vector3Int tileCoords, int cornerIndex, Buildings building, ulong ownerID)
    {
        //serialising the data
        int iBuilding = buildings.IndexOf(building);

        //Debug.Log(sBuilding);

        TryConstructOnCornerServerRpc(tileCoords, cornerIndex, iBuilding, ownerID);
    }

    [ServerRpc(RequireOwnership = false)]
    public void TryConstructOnCornerServerRpc(Vector3Int tileCoords, int cornerIndex, int iBuilding, ulong requesterID)
    {
        //deserialising the data
        Buildings building = buildings[iBuilding];

        //Debug.Log($"serialised: {iBuilding}");
        string str = "deserialised: ";
        str += $"\t{building.name}\n";
        str += $"\t\t{building.type}\n";
        str += $"\t\t{building.recipe}\n";
        //Debug.Log(str);

        if (requesterID == playerWhoseTurnItIs.Value)
        {
            //Debug.Log($"does player {requesterID} have enough to afford {building.name}? {NetworkManager.Singleton.ConnectedClients[requesterID].PlayerObject.GetComponent<PlayerNetwork>().inventory.ContainsAll(building.recipe)}");

            if (NetworkManager.Singleton.ConnectedClients[requesterID].PlayerObject.GetComponent<PlayerNetwork>().inventory.ContainsAll(building.recipe))
            {
                //if this is not player 0 calling this method, we need to find player 0 and call it on that
                if (OwnerClientId == 0)
                {
                    //this needs to do the necessary checks and then only call to update on clients if pass all checks
                    if (tileManagerScript.CornerConstructionAllowed(tileCoords, cornerIndex, building, requesterID))
                    {
                        //then we have the all clear to construct on the given corner
                        //need to loop through here and construct the structure on everyone's screens
                        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
                        {
                            PlayerNetwork client = NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>();
                            client.TryConstructOnCornerClientRpc(tileCoords, cornerIndex, iBuilding, NetworkManager.Singleton.ConnectedClients[requesterID].PlayerObject.GetComponent<PlayerNetwork>().playerColour, requesterID);
                            client.ScorePointsClientRpc(requesterID, Constants.structureToPoints[building.name]);  //scoring points at this point in the code as this is when placing is authorised by server
                        }
                    }
                }
                else
                {
                    NetworkManager.Singleton.ConnectedClients[0].PlayerObject.gameObject.GetComponent<PlayerNetwork>().TryConstructOnCornerServerRpc(tileCoords, cornerIndex, iBuilding, requesterID);
                }
            }
            else
            {
                Debug.Log($"Player {requesterID} cannot build {building.name} on corner {cornerIndex} of ({tileCoords.x},{tileCoords.y},{tileCoords.z}) because they do not possess enough resources");
            }
        }
        else
        {
            Debug.Log($"Player {requesterID} cannot build {building.name} on corner {cornerIndex} of ({tileCoords.x},{tileCoords.y},{tileCoords.z}) because it is not their turn");
        }
    }

    [ClientRpc]
    private void TryConstructOnCornerClientRpc(Vector3Int tileCoords, int cornerIndex, int iBuilding, Color playerColour, ulong ownerID)
    {
        //deserialising the data
        Buildings building = buildings[iBuilding];

        //if we are at this point, we have passed all of the checks enacted on the server
        if (IsOwner)
        {
            //only remove resources from inventory if this is the player that built it
            if (OwnerClientId == ownerID)
            {
                FixedString128Bytes resourceString = ResourceUtils.StringifyResources(building.recipe);
                RemoveFromInventoryServerRpc(resourceString, OwnerClientId);
            }
            tileManagerScript.ConstructInHexCorner(tileCoords, cornerIndex, building, playerColour, ownerID);
        }
    }

    public void TryConstructOnEdgePlayerNetwork(Vector3Int tileCoords, int edgeIndex, Buildings building, ulong ownerID)
    {
        //serialising the data
        int iBuilding = buildings.IndexOf(building);

        TryConstructOnEdgeServerRpc(tileCoords, edgeIndex, iBuilding, ownerID);
    }

    [ServerRpc(RequireOwnership = false)]
    public void TryConstructOnEdgeServerRpc(Vector3Int tileCoords, int edgeIndex, int iBuilding, ulong requesterID)
    {
        //deserialising the data
        Buildings building = buildings[iBuilding];

        if (requesterID == playerWhoseTurnItIs.Value)
        {
            Debug.Log($"does player {requesterID} have enough to afford {building.name}? {NetworkManager.Singleton.ConnectedClients[requesterID].PlayerObject.GetComponent<PlayerNetwork>().inventory.ContainsAll(building.recipe)}");

            if (NetworkManager.Singleton.ConnectedClients[requesterID].PlayerObject.GetComponent<PlayerNetwork>().inventory.ContainsAll(building.recipe))
            {
                //if this is not player 0 calling this method, we need to find player 0 and call it on that
                if (OwnerClientId == 0)
                {
                    //this needs to do the necessary checks and then only call to update on clients if pass all checks
                    if (tileManagerScript.EdgeConstructionAllowed(tileCoords, edgeIndex, building, requesterID))
                    {
                        //then we have the all clear to construct on the given corner
                        //need to loop through here and construct the structure on everyone's screens
                        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
                        {
                            PlayerNetwork client = NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>();
                            client.TryConstructOnEdgeClientRpc(tileCoords, edgeIndex, iBuilding, NetworkManager.Singleton.ConnectedClients[requesterID].PlayerObject.GetComponent<PlayerNetwork>().playerColour, requesterID);
                            client.ScorePointsClientRpc(requesterID, Constants.structureToPoints[building.name]);  //scoring points at this point in the code as this is when placing is authorised by server
                        }
                    }
                }
                else
                {
                    NetworkManager.Singleton.ConnectedClients[0].PlayerObject.gameObject.GetComponent<PlayerNetwork>().TryConstructOnEdgeServerRpc(tileCoords, edgeIndex, iBuilding, requesterID);
                }
            }
            else
            {
                Debug.Log($"Player {requesterID} cannot build {building.name} on edge {edgeIndex} of ({tileCoords.x},{tileCoords.y},{tileCoords.z}) because they do not possess enough resources");
            }
        }
        else
        {
            Debug.Log($"Player {requesterID} cannot build {building.name} on edge {edgeIndex} of ({tileCoords.x},{tileCoords.y},{tileCoords.z}) because it is not their turn");
        }
    }

    [ClientRpc]
    private void TryConstructOnEdgeClientRpc(Vector3Int tileCoords, int edgeIndex, int iBuilding, Color playerColour, ulong ownerID)
    {
        //deserialising the data
        Buildings building = buildings[iBuilding];

        //if we are at this point, we have passed all of the checks enacted on the server
        if (IsOwner)
        {
            //only remove resources from inventory if this is the player that built it
            if (OwnerClientId == ownerID)
            {
                FixedString128Bytes resourceString = ResourceUtils.StringifyResources(building.recipe);
                RemoveFromInventoryServerRpc(resourceString, OwnerClientId);
            }
            tileManagerScript.ConstructInHexEdge(tileCoords, edgeIndex, building, playerColour, ownerID);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    public void PrayServerRpc(ulong requesterID)
    {
        if (playerWhoseTurnItIs.Value == requesterID)
        {
            if (!hasPrayed.Value)
            {
                if (OwnerClientId == 0)
                {
                    hasPrayed.Value = true;

                    int diceResult = tileManagerScript.RollTwoDice();

                    //this loops through the clients and calls the client rpc given the prayer results
                    for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
                    {
                        NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().PrayClientRpc(diceResult);
                    }
                }
                else
                {
                    NetworkManager.Singleton.ConnectedClients[0].PlayerObject.gameObject.GetComponent<PlayerNetwork>().PrayServerRpc(requesterID);
                }
            }
            else
            {
                Debug.Log($"Player {requesterID} cannot pray again");
            }
        }
        else
        {
            Debug.Log($"Player {requesterID} cannot pray as it is not their turn");
        }
    }

    [ClientRpc]
    public void PrayClientRpc(int diceResult)
    {
        if (IsOwner)
        {
            string resourcesGained = "";

            List<Resource> harvest = tileManagerScript.Pray(OwnerClientId, diceResult);

            for (int i = 0; i < harvest.Count; i++)
            {
                resourcesGained += harvest[i] + ", ";
                //add those resources to our pool
                AddToInventory(new List<Resource>() { harvest[i] }, OwnerClientId);
            }

            Debug.Log("The gods have blessed the number " + diceResult + " which has awarded you with " + resourcesGained);

            CreateNotificationForGods(diceResult);
        }
    }

    FixedString128Bytes EncodePrayerResult(List<PlayerResourcePair> prayerResult)
    {
        FixedString128Bytes result = "";

        for (int i = 0; i < prayerResult.Count; i++)
        {
            result += prayerResult[i].ownerID.ToSafeString();
            result += ResourceUtils.GetCharacter(prayerResult[i].resource).ToSafeString();
        }

        //Debug.Log("Encoded Prayer Result: " + result);
        return result;
    }

    List<PlayerResourcePair> DecodePrayerResult(FixedString128Bytes encodedPrayerResult)
    {
        List<PlayerResourcePair> result = new List<PlayerResourcePair>();

        for (int i = 0; i < encodedPrayerResult.Length; i += 2)
        {
            ulong parsedchar;
            ulong.TryParse(((char)encodedPrayerResult[i]).ToString(), out parsedchar);
            result.Add(new PlayerResourcePair(parsedchar, Constants.letterMapping[(char)encodedPrayerResult[i + 1]]));
        }

        return result;
    }

    [ServerRpc(RequireOwnership = false)]
    void PassTurnServerRpc(ulong requesterID)
    {
        //in case it is actually their turn so they can pass it
        if (requesterID == playerWhoseTurnItIs.Value)
        {
            turnCounter.Value++;

            //set the next players turn
            ulong nextPlayer = (requesterID + 1) % (ulong)NetworkManager.Singleton.ConnectedClientsList.Count;
            playerWhoseTurnItIs.Value = nextPlayer;

            //reset once per turn prayer limit for the next guy
            hasPrayed.Value = false;

            //loop through all and call the client RPCs
            for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
            {
                PlayerNetwork currentPlayer = NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>();
                currentPlayer.turnCounter.Value = turnCounter.Value;
                currentPlayer.playerWhoseTurnItIs.Value = playerWhoseTurnItIs.Value;
                currentPlayer.hasPrayed.Value = hasPrayed.Value;
                currentPlayer.PassTurnClientRpc(playerWhoseTurnItIs.Value, turnCounter.Value);
            }
        }
    }

    [ClientRpc]
    void PassTurnClientRpc(ulong player, int turn)
    {
        //Debug.Log($"Expected:\t{player} & {turn}");
        //Debug.Log($"Got:\t\t{playerWhoseTurnItIs.Value} & {turnCounter.Value}");
        UpdateTurnInformation(player, turn);
    }

    [ServerRpc(RequireOwnership = false)]
    void AddToInventoryServerRpc(FixedString128Bytes resourceString, ulong requesterID)
    {
        //server just updates all clients
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().AddToInventoryClientRpc(resourceString, requesterID);
        }
    }

    [ClientRpc]
    void AddToInventoryClientRpc(FixedString128Bytes resourceString, ulong requesterID)
    {
        //print($"{name} client adding: {resourceString.ToSafeString()}\nmyID: {OwnerClientId} reqID: {requesterID}");
        //we don't check IsOwner here because we want the server to have a proper copy of the inventory everyone has (prevent hacking (server authoritative design))
        if (requesterID == OwnerClientId)
        {
            List<Resource> resources = ResourceUtils.DestringifyResources(resourceString);

            AnimateAdd(resources);

            for (int i = 0; i < resources.Count; i++)
            {
                //this GetChild assumes the inventory objects are organised the same as the resources in Resource enum and uses those as indices
                inventory.AddToInventory(resources[i]);
            }

            //print($"{name} added {ListToString(resources)}");

            if (IsOwner)
                UpdateInventoryUI();
        }
    }

    [ServerRpc(RequireOwnership = false)]
    void RemoveFromInventoryServerRpc(FixedString128Bytes resourceString, ulong requesterID)
    {
        //server just updates all clients
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClients[(ulong)i].PlayerObject.GetComponent<PlayerNetwork>().RemoveFromInventoryClientRpc(resourceString, requesterID);
        }
    }

    [ClientRpc]
    void RemoveFromInventoryClientRpc(FixedString128Bytes resourceString, ulong requesterID)
    {
        if (requesterID == OwnerClientId)
        {
            List<Resource> resources = ResourceUtils.DestringifyResources(resourceString);
            try
            {
                //print(name + " removing: " + ListToString(resources));
                for (int i = 0; i < resources.Count; i++)
                {
                    inventory.RemoveFromInventory(resources[i]);
                }

                if (IsOwner)
                    UpdateInventoryUI();

                AnimateRemove(resources);
            }
            catch (Exception e)
            {
                Debug.LogError(e);
                throw;
            }
        }
    }

    List<Resource> GetDifferentTypesOfResources(List<Resource> resources)
    {
        List<Resource> types = new List<Resource>();

        for (int i = 0; i < resources.Count; i++)
        {
            if (!types.Contains(resources[i]))
            {
                types.Add(resources[i]);
            }
        }
        //Debug.Log($"resources: {ListToString(resources)} \ntypes: {ListToString(types)}");

        return types;
    }

    void AnimateAdd(List<Resource> resources)
    {
        List<Resource> types = GetDifferentTypesOfResources(resources);

        for (int i = 0; i < types.Count; i++)
        {
            //this GetChild assumes the inventory objects are organised the same as the resources in Resource enum and uses those as indices
            tradeUI.transform.GetChild((int)types[i]).GetComponentInChildren<Animator>().SetTrigger("Add");
        }


    }

    void AnimateRemove(List<Resource> resources)
    {
        List<Resource> types = GetDifferentTypesOfResources(resources);

        for (int i = 0; i < types.Count; i++)
        {
            //this GetChild assumes the inventory objects are organised the same as the resources in Resource enum and uses those as indices
            tradeUI.transform.GetChild((int)types[i]).GetComponentInChildren<Animator>().SetTrigger("Remove");
        }
    }









    //  -----------------------------------------------------------------------------------------------------------------
    //  -----------------------------------------------------------------------------------------------------------------
    //                                         PLAYER IN LOBBY CODE
    //  -----------------------------------------------------------------------------------------------------------------
    //  -----------------------------------------------------------------------------------------------------------------
    bool boatColourSubbed = false;

    void OnClientDisconnect(ulong clientId)
    {
        Debug.Log("PLAYER DICSOCNSONCEBTB");
        UpdatePlayerListPart1ServerRpc(clientId);
    }

    void printPB(Dictionary<ulong, FixedString512Bytes> playerPB)
    {
        string result = "";
        foreach (KeyValuePair<ulong, FixedString512Bytes> valuePair in playerPB)
        {
            result += playerPB[valuePair.Key].ToString() + ", ";
        }
        result += "]";
        Debug.Log(result);
    }

    [ServerRpc(RequireOwnership = false)]
    void StartGameServerRpc()
    {
        //go through and change to main game on each client
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClientsList[i].PlayerObject.GetComponent<PlayerNetwork>().StartGameClientRpc();
        }
    }

    [ClientRpc]
    void StartGameClientRpc()
    {
        if (IsOwner)
        {
            SceneManager.LoadScene("MainGame");
        }
    }

    Dictionary<ulong, FixedString512Bytes> playerBoatColoursDict;

    [ServerRpc(RequireOwnership = false)]
    void CollectBoatColoursServerRpc(ulong disconnectedClientId, FixedString512Bytes colourString, ulong whoseColourIsIt)
    {
        //we need to call the server rpc on the host's player object so we have all the colour values in one place
        if (OwnerClientId == 0)
        {

            //Debug.Log($"Collected boat colour {colourString} from {whoseColourIsIt}");

            if (playerBoatColoursDict == null)
                playerBoatColoursDict = new Dictionary<ulong, FixedString512Bytes>();

            //Debug.Log($"playerBoatColoursDict.ContainsKey({whoseColourIsIt}) == {playerBoatColoursDict.ContainsKey(whoseColourIsIt)}");
            if (!playerBoatColoursDict.ContainsKey(whoseColourIsIt))
                playerBoatColoursDict.Add(whoseColourIsIt, colourString);

            //printPB(playerBoatColoursDict);

            //Debug.Log($"(Dict){playerBoatColoursDict.Count} == {NetworkManager.Singleton.ConnectedClientsList.Count}(playerCount)");

            //this fetches the list of playerIDs
            List<ulong> clientIdList = NetworkManager.Singleton.ConnectedClientsIds.ToList();

            //in case someone has disconnected
            if (disconnectedClientId != 998877665544332211)
            {
                clientIdList.Remove(disconnectedClientId);
            }

            //when our last player has given us their colour
            if (playerBoatColoursDict.Count == clientIdList.Count)
            {
                //players will send their colours at different times, so there is no guarantee that the order in which we receive them is correct
                //therefore we need to store the colours in a dictionary and keep track of who the colour belongs to
                //to be able to pass over a network they need to be in an array form
                //so we split up the dictionary into two lists that have matching key-values on equal indices
                //then convert that into arrays when passing to part 2 server rpc

                List<FixedString512Bytes> boatColours = new List<FixedString512Bytes>();
                List<ulong> clientIdsMapping = new List<ulong>();

                foreach (KeyValuePair<ulong, FixedString512Bytes> pair in playerBoatColoursDict)
                {
                    boatColours.Add(pair.Value);
                    clientIdsMapping.Add(pair.Key);
                }

                UpdatePlayerListPart2ServerRpc(disconnectedClientId, boatColours.ToArray(), clientIdsMapping.ToArray());
            }
        }
        else
        {
            NetworkManager.Singleton.ConnectedClientsList[0].PlayerObject.GetComponent<PlayerNetwork>().CollectBoatColoursServerRpc(disconnectedClientId, colourString, whoseColourIsIt);
        }
    }

    [ClientRpc]
    void GetBoatColourClientRpc(ulong disconnectedClientId)
    {
        if (IsOwner)
        {
            Color colour = LobbyMenu._instance.GetBoatColour();
            FixedString512Bytes colourString = PlayerUtils.SerialiseToXmlString(colour);
            CollectBoatColoursServerRpc(disconnectedClientId, colourString, OwnerClientId);
        }
    }


    [ServerRpc(RequireOwnership = false)]
    private void UpdatePlayerListPart1ServerRpc(ulong disconnectedClientId)
    {
        //go through list of clients and get their boat colour
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClientsList[i].PlayerObject.GetComponent<PlayerNetwork>().GetBoatColourClientRpc(disconnectedClientId);
        }

        //the second part of the server rpc gets called after all players have returned their boat colour
    }


    [ServerRpc(RequireOwnership = false)]
    private void UpdatePlayerListPart2ServerRpc(ulong disconnectedClientId, FixedString512Bytes[] colourStrings, ulong[] clientIdsMapping)
    {
        //clear boat colour list for next time we need to fetch the boat colours
        playerBoatColoursDict.Clear();

        //this fetches the list of playerIDs
        List<ulong> clientIdList = NetworkManager.Singleton.ConnectedClientsIds.ToList();

        //in case this function is being called because of a disconnect (i.e. the supplied id is not the chosen 'invalid id number') then we want to remove that id from the list before giving it to our ui
        if (disconnectedClientId != 998877665544332211)
        {
            clientIdList.Remove(disconnectedClientId);
        }

        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClientsList[i].PlayerObject.GetComponent<PlayerNetwork>().UpdatePlayerListClientRpc(clientIdList.ToArray(), colourStrings, clientIdsMapping);
        }
    }

    [ClientRpc]
    private void UpdatePlayerListClientRpc(ulong[] clientIds, FixedString512Bytes[] colourStrings, ulong[] clientIdsMapping)
    {
        if (IsOwner)
        {
            //Debug.Log($"I {OwnerClientId} am updating my list to {ArrayToString(clientIds)}");

            Dictionary<ulong, Color> colours = new Dictionary<ulong, Color>();

            for (int i = 0; i < colourStrings.Length; i++)
            {
                colours.Add(clientIdsMapping[i], PlayerUtils.DeserialiseXmlString(colourStrings[i].ToString()));
            }

            //we update the lobby menu information
            LobbyMenu._instance.UpdatePlayerList(clientIds, colours);

            //stops us from resubscribing over and over again
            if (!boatColourSubbed)
            {
                //Debug.Log("WE ARE SUBBING");
                LobbyMenu._instance.sendBoatColour += UpdateBoatColour;
                boatColourSubbed = true;
                if (IsHost)
                    LobbyMenu._instance.SetupHostUI();
                else
                    LobbyMenu._instance.SetupClientUI();
            }
        }
    }

    private void UpdateBoatColour(Color colour)
    {
        //Debug.Log($"updating boat colour {colour}");
        FixedString512Bytes colourString = PlayerUtils.SerialiseToXmlString(colour);
        UpdateBoatColourServerRpc(NetworkObjectId - 1, colourString);

        //need to update player colour on everyone's screen
        //
        // Why is it NetworkObjectId - 1?
        //
        // because boat indices will lie somewhere between 0 and 3 as the max players is 4
        // this, coupled with network object id RECYCLING, means that each player has a network object id attached to them that identifies when they joined
        // which is also what determines their boat's position
        // the minus one is just there because it starts counting at 1 not 0, probably because network manager is 0 but idrk 

        //Debug.Log($"Player colour: ({OwnerClientId}) {playerColour}");
    }

    [ServerRpc(RequireOwnership = false)]
    void UpdateBoatColourServerRpc(ulong netIdWhichIsTheSameAsBoatIndex, FixedString512Bytes colourString)
    {
        //Debug.Log($"updating boat colourString Server {colourString}");
        //calls on every client
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClientsList[i].PlayerObject.GetComponent<PlayerNetwork>().UpdateBoatColourClientRpc(netIdWhichIsTheSameAsBoatIndex, colourString);
        }
    }

    [ClientRpc]
    void UpdateBoatColourClientRpc(ulong netIdWhichIsTheSameAsBoatIndex, FixedString512Bytes colourString)
    {
        //Debug.Log($"updating boat colourString Client {colourString}");
        Color colour = PlayerUtils.DeserialiseXmlString(colourString.ToString());

        if (IsOwner)
        {
            //need to get the boat index not pass player index
            LobbyMenu._instance.UpdatePlayerBoatColour((int)netIdWhichIsTheSameAsBoatIndex, colour);
        }

        //only set the colour if we are the one who's colour changed
        if (netIdWhichIsTheSameAsBoatIndex == OwnerClientId)
        {
            //saving this colour whenever we update it in the lobby, this is used when we start the game
            playerColour = colour;
        }
    }

    [ServerRpc(RequireOwnership = false)]
    void DisconnectPlayerServerRpc(ulong playerID)
    {
        NetworkManager.Singleton.ConnectedClients[playerID].PlayerObject.GetComponent<PlayerNetwork>().DisconnectPlayerClientRpc();

        //if we are the host
        if (playerID == 0)
        {
            NetworkManager.Singleton.Shutdown();
        }
        else
        {
            NetworkManager.Singleton.DisconnectClient(playerID);
        }
    }

    [ClientRpc]
    void DisconnectPlayerClientRpc()
    {
        SceneManager.LoadScene("MainMenu");
    }

    void DisconnectProcedureInGame()
    {
        if (IsOwner)
        {
            if (IsHost)
            {
                NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;
                
            }
            
            SceneManager.sceneLoaded -= OnSceneLoad;

            boatColourSubbed = false;

            DisconnectPlayerServerRpc(OwnerClientId);
        }
    }

    void DisconnectProcedureInLobby()
    {
        if (IsOwner)
        {
            if (IsHost)
            {
                NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;

                LobbyMenu._instance.onClickStart -= StartGameServerRpc;

                LobbyMenu._instance.genSettingChange -= SetResourceGen;
            }

            LobbyMenu._instance.sendBoatColour -= UpdateBoatColour;
            LobbyMenu._instance.playerDisconnecting -= DisconnectProcedureInLobby;

            LobbyMenu._instance.PlayerDisconnectProcedureFinished();

            SceneManager.sceneLoaded -= OnSceneLoad;

            boatColourSubbed = false;
        }
    }

    string ArrayToString(ulong[] array)
    {
        string result = "[";
        for (int i = 0; i < array.Length; i++)
        {
            result += array[i].ToString();
            if (i != array.Length - 1)
                result += ", ";
        }
        result += "]";
        return result;
    }
}
