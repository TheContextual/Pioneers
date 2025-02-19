using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using System;
using UnityEngine.SceneManagement;
using UnityEditor;
using Unity.Collections;

public class LobbyMenu : MonoBehaviour
{
    #region Singleton Pattern
    //singleton pattern
    public static LobbyMenu _instance;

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

    [SerializeField] private GameObject backButtonO;
    [SerializeField] private GameObject backButtonL;
    [SerializeField] private GameObject hostButton;
    [SerializeField] private GameObject joinButton;
    [SerializeField] private GameObject joinCodeInput;
    [SerializeField] private GameObject joinCodeObject;
    [SerializeField] private GameObject startButton;
    [SerializeField] private GameObject playerList;
    [SerializeField] private GameObject playerModelParent;
    [SerializeField] private GameObject loadingThing;
    [SerializeField] private GameObject colourPicker;
    [SerializeField] private GameObject difficultyDropdown;
    [SerializeField] private GameObject errorMessageDisplay;

    public event Action<Color> sendBoatColour;

    public event Action playerDisconnecting;

    public event Action onClickStart;

    public event Action<ResourceGenSetting> genSettingChange;

    // Start is called before the first frame update
    void Start()
    {
        //this is so that the player can update their boat colour according to the colour picker
        colourPicker.GetComponent<ColourPickerControl>().sendOutColour += ColourCallback;
        joinCodeInput.GetComponent<TMP_InputField>().characterLimit = 6;
    }

    string oldCB = "";
    bool hasPasted = false;
    // Update is called once per frame
    void Update()
    {
        if (MenuSettings._instance.autoPasteToggle.isOn)
        {
            if (GUIUtility.systemCopyBuffer != oldCB)
            {
                //Debug.Log($"{GUIUtility.systemCopyBuffer} != {oldCB}");
                //checks if clipboard contains only alphanumeric things
                if (GUIUtility.systemCopyBuffer.All(char.IsLetterOrDigit))
                {
                    if (GUIUtility.systemCopyBuffer.Length == 6)
                    {
                        if (GUIUtility.systemCopyBuffer != joinCodeInput.GetComponent<TMP_InputField>().text)
                        {
                            if (!hasPasted)
                            {
                                Debug.Log($"DOING IT: {GUIUtility.systemCopyBuffer} oldCB: {oldCB}");
                                joinCodeInput.GetComponent<TMP_InputField>().text = GUIUtility.systemCopyBuffer;
                                hasPasted = true;
                            }
                        }
                    }
                }

                //keep a record of previous clipboard, always a frame behind the checks above
                oldCB = GUIUtility.systemCopyBuffer;

                hasPasted = false;
            }
        }
    }

    public void GenSettingChange()
    {
        if (genSettingChange != null)
            genSettingChange((ResourceGenSetting)difficultyDropdown.GetComponent<TMP_Dropdown>().value);
    }

    public void CleanAndCapitalise()
    {
        string result = joinCodeInput.GetComponent<TMP_InputField>().text;
        result = CapitaliseLetters(result);
        result = CleanLetters(result);
        joinCodeInput.GetComponent<TMP_InputField>().text = result;
    }

    private string CleanLetters(string inputText)
    {
        char[] validChars = new char[36] { 'A', 'B', 'C', 'D', 'E', 'F', 'G', 'H', 'I', 'J', 'K', 'L', 'M', 'N', 'O', 'P', 'Q', 'R', 'S', 'T', 'U', 'V', 'W', 'X', 'Y', 'Z', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9' };
        string result = "";
        for (int i = 0; i < inputText.Length; i++)
        {
            if (validChars.Contains(inputText[i]))
            {
                result += inputText[i];
            }
        }
        return result;
    }

    private string CapitaliseLetters(string inputText)
    {
        return inputText.ToUpper();
    }

    public void SetupInitialUI()
    {
        backButtonO.SetActive(true);
        hostButton.SetActive(true);
        joinButton.SetActive(true);
        joinCodeInput.SetActive(true);
        joinCodeObject.SetActive(false);
        backButtonL.SetActive(false);
        startButton.SetActive(false);
        playerList.SetActive(false);
        playerModelParent.SetActive(false);
        loadingThing.SetActive(false);
        colourPicker.SetActive(false);
        difficultyDropdown.SetActive(false);
        errorMessageDisplay.SetActive(false);
    }

    public void SetupHostUI()
    {
        backButtonO.SetActive(false);
        hostButton.SetActive(false);
        joinButton.SetActive(false);
        joinCodeInput.SetActive(false);
        joinCodeObject.SetActive(true);
        backButtonL.SetActive(true);
        startButton.SetActive(true);
        playerList.SetActive(true);
        playerModelParent.SetActive(true);
        loadingThing.SetActive(false);
        colourPicker.SetActive(true);
        difficultyDropdown.SetActive(true);
        errorMessageDisplay.SetActive(false);
    }

    public void SetupClientUI()
    {
        backButtonO.SetActive(false);
        hostButton.SetActive(false);
        joinButton.SetActive(false);
        joinCodeInput.SetActive(false);
        joinCodeObject.SetActive(true);
        backButtonL.SetActive(true);
        startButton.SetActive(false);
        playerList.SetActive(true);
        playerModelParent.SetActive(true);
        loadingThing.SetActive(false);
        colourPicker.SetActive(true);
        difficultyDropdown.SetActive(false);
        errorMessageDisplay.SetActive(false);
    }

    void TurnOnLoadingScreen()
    {
        backButtonO.SetActive(false);
        hostButton.SetActive(false);
        joinButton.SetActive(false);
        joinCodeInput.SetActive(false);
        joinCodeObject.SetActive(false);
        backButtonL.SetActive(false);
        startButton.SetActive(false);
        playerList.SetActive(false);
        loadingThing.SetActive(true);
        colourPicker.SetActive(false);
        difficultyDropdown.SetActive(false);
        errorMessageDisplay.SetActive(false);
    }

    public void OnClickJoinCode()
    {
        GUIUtility.systemCopyBuffer = joinCodeObject.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text;
    }

    void ShowFailedConnection()
    {
        errorMessageDisplay.SetActive(true);
        errorMessageDisplay.GetComponentInChildren<TextMeshProUGUI>().text = "Unable to put together a crew!\r\n(Maybe try checking your internet connection)";
    }

    void ShowWrongJoinCode()
    {
        errorMessageDisplay.SetActive(true);
        errorMessageDisplay.GetComponentInChildren<TextMeshProUGUI>().text = "Psst.. seems that code might not be quite right...";
    }

    public void OnClickHost()
    {
        TurnOnLoadingScreen();
        RelayController._instance.CreateRelay(SetupHostLobby);
    }

    private void SetupHostLobby(bool success, string joinCode)
    {
        if (success)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;
            //SetupHostUI();
            joinCodeObject.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = joinCode;
        }
        else
        {
            SetupInitialUI();
            ShowFailedConnection();
            Debug.Log("Hey so uhhhhh, the lobby failed to create...\ntry again later ig lmao xD");
        }
    }

    public void OnClickJoin()
    {
        string joinCode = joinCodeInput.GetComponent<TMP_InputField>().text;
        if (joinCode == "" || ConsistsOfWhiteSpace(joinCode))
        {
            ShowWrongJoinCode();
            Debug.Log("The join code cannot be empty!!");
        }
        else
        {
            TurnOnLoadingScreen();
            RelayController._instance.JoinRelay(joinCode, SetupClientLobby);
        }
    }

    private void SetupClientLobby(bool success, string joinCode)
    {
        if (success)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;
            joinCodeObject.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = joinCode;
            //SetupClientUI();
            //need to setup ui only AFTER player has spawned in
        }
        else
        {
            SetupInitialUI();
            ShowWrongJoinCode();
            Debug.Log("Hey so uhhhhh, you failed to join the lobby...\nig the code could be wrong lmao xD");
        }
    }

    public void OnClickReturnOpening()
    {
        MenuController._instance.GoTo(MenuController.MenuState.OPENING);
    }

    public void OnClickReturnLobby()
    { 
        if (playerDisconnecting != null)
            playerDisconnecting();
    }

    public void PlayerDisconnectProcedureFinished()
    {
        //clearing player lists locally when player leaves
        playerList.GetComponent<PlayerListFunctionality>().UpdatePlayerList(new ulong[0], new Dictionary<ulong, Color>());

        //we need to unsubscribe from the network disconnect events and the sendout colour events
        NetworkManager.Singleton.Shutdown();

        SetupInitialUI();
    }

    public Color GetBoatColour()
    {
        return colourPicker.GetComponent<ColourPickerControl>().GetCurrentColour();
    }

    public void UpdatePlayerList(ulong[] clientIds, Dictionary<ulong, Color> colourList)
    {
        //Debug.Log($"Updating player list {clientListToString(clientIds)} with {colourListToString(colourList)}");

        //we passing the connected clients list to our player list
        playerList.GetComponent<PlayerListFunctionality>().UpdatePlayerList(clientIds, colourList);
    }

    public void OnClickStart()
    {
        if (onClickStart != null)
            onClickStart();
        //this should be subscribed to in PlayerNetwork and does the below line of code on all clients vv
        //SceneManager.LoadScene("MainGame");
    }

    string clientListToString(ulong[] clientList)
    {
        string result = "[";

        for(int i = 0; i < clientList.Length; i++)
        {
            result += clientList[i].ToString();

            if (i < clientList.Length - 1)
                result += ", ";
        }

        result += "]";
        return result;
    }

    string colourListToString(Color[] clientList)
    {
        string result = "[";

        for (int i = 0; i < clientList.Length; i++)
        {
            result += clientList[i].ToString();

            if (i < clientList.Length - 1)
                result += ", ";
        }

        result += "]";
        return result;
    }

    public void UpdatePlayerBoatColour(int boatIndex, Color colour)
    {
        playerList.GetComponent<PlayerListFunctionality>().UpdateBoatColour(boatIndex, colour);
    }

    private void ColourCallback(Color colour)
    {
        if (sendBoatColour != null)
            sendBoatColour(colour);
    }

    public void OnClientDisconnect(ulong clientID)
    {
        if (clientID == NetworkManager.ServerClientId)
        {
            SetupInitialUI();
        }
        Debug.Log($"client {clientID} disconnected.");
    }

    public bool ConsistsOfWhiteSpace(string s)
    {
        foreach (char c in s)
        {
            if (c != ' ') return false;
        }
        return true;

    }
}
