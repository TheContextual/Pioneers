using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OpeningMenu : MonoBehaviour
{
    public void OnClickPlay()
    {
        MenuController._instance.GoTo(MenuController.MenuState.LOBBY);
    }

    public void OnClickSettings()
    {
        MenuController._instance.GoTo(MenuController.MenuState.SETTINGS);
    }

    public void OnClickQuit()
    {
        Application.Quit();
    }
}
