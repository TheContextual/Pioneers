using JetBrains.Annotations;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MenuController : MonoBehaviour
{
    #region Singleton Pattern
    //singleton pattern
    public static MenuController _instance;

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

    [SerializeField] private Canvas canvas;

    [SerializeField] private Transform backgroundImage;
    [SerializeField] private Transform openingUI;
    [SerializeField] private Transform lobbyUI;
    [SerializeField] private Transform settingsUI;

    public enum MenuState
    { 
        OPENING,
        SETTINGS,
        LOBBY,
    }

    private MenuState state = MenuState.OPENING;

    public float bTargetPos = 0;
    public float oTargetPos = 400;
    public float lTargetPos = 1100;
    public float sTargetPos = -300;

    float startingScreenHeight = 0;
    
    [SerializeField] [Range(0f, 10f)]
    private float transitionSensitivity = 0f;

    public void GoTo(MenuState desiredState)
    {   
        if (desiredState == MenuState.OPENING)
        {   
            if (state == MenuState.LOBBY || state == MenuState.SETTINGS)
            {
                MoveToOpening();
                state = MenuState.OPENING;
            }
        }
        if (desiredState == MenuState.SETTINGS)
        {
            if (state == MenuState.OPENING)
            {
                MoveToSettings();
                state = MenuState.SETTINGS;
            }
        }
        if (desiredState == MenuState.LOBBY)
        {
            if (state == MenuState.OPENING)
            {
                lobbyUI.GetComponent<LobbyMenu>().SetupInitialUI();
                MoveToLobby();
                state = MenuState.LOBBY;
            }
        }
    }

    private void MoveToOpening()
    {
        if (state == MenuState.SETTINGS)
        {
            bTargetPos -= 15.6f;// * (float)Screen.height / (float)startingScreenHeight;
            oTargetPos -= 700;
            sTargetPos -= 800;
        }
        else if (state == MenuState.LOBBY)
        {
            //Debug.Log(Screen.height);
            bTargetPos += 15.6f;
            oTargetPos += 700;
            lTargetPos += 800;
        }
    }

    private void MoveToLobby()
    {
        //Debug.Log(Screen.height);
        bTargetPos -= 15.6f;
        oTargetPos -= 700;
        lTargetPos -= 800;
    }

    private void MoveToSettings()
    {
        //Debug.Log(Screen.height);
        bTargetPos += 15.6f;
        oTargetPos += 700;
        sTargetPos += 800;
    }

    private void Update()
    {
        //this rounds it in such away that it only considers 1 decimal place
        if (Mathf.Round(backgroundImage.localPosition.x * 10f) / 10f != bTargetPos)
        {
            //Debug.Log(backgroundImage.GetComponent<RectTransform>().localPosition.x);
            backgroundImage.localPosition = new Vector2(CustomErp(backgroundImage.position.x, bTargetPos, transitionSensitivity), backgroundImage.localPosition.y);
        }
        if (Mathf.Round(openingUI.localPosition.x * 10f) / 10f != oTargetPos)
        {
            openingUI.localPosition = new Vector2(CustomErp(openingUI.localPosition.x, oTargetPos, transitionSensitivity), openingUI.localPosition.y);
        }
        if (Mathf.Round(lobbyUI.localPosition.x * 10f) / 10f != lTargetPos)
        {
            lobbyUI.localPosition = new Vector2(CustomErp(lobbyUI.localPosition.x, lTargetPos, transitionSensitivity), lobbyUI.localPosition.y);
        }
        if (Mathf.Round(settingsUI.localPosition.x * 10f) / 10f != sTargetPos)
        {
            settingsUI.localPosition = new Vector2(CustomErp(settingsUI.localPosition.x, sTargetPos, transitionSensitivity), settingsUI.localPosition.y);
        }
    }

    private void Start()
    {
        //so our targets are scaled with the screen size
        //bTargetPos *= canvas.scaleFactor;
        //oTargetPos *= canvas.scaleFactor;
        //lTargetPos *= canvas.scaleFactor;
        //sTargetPos *= canvas.scaleFactor;

        startingScreenHeight = Screen.height;
    }

    private float CustomErp(float a, float b, float t)
    {
        return (((a - b) * (1 - (t * Time.deltaTime))) + b);
    }
}
