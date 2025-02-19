using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class MenuSettings : MonoBehaviour
{
    #region Singleton Pattern
    //singleton pattern
    public static MenuSettings _instance;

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

    public TMP_Dropdown resolutionDropdown;
    public TMP_Dropdown windowModeDropdown;
    public TMP_Dropdown qualityLevelDropdown;
    public Toggle autoPasteToggle;

    Resolution[] resolutions;
    List<Resolution> filteredResolutions;

    readonly List<FullScreenMode> windowModeLookup = new List<FullScreenMode>() { FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed };

    private void Start()
    {
        resolutions = Screen.resolutions;
        filteredResolutions = new List<Resolution>();

        resolutionDropdown.ClearOptions();
        double currentRefreshRate = Screen.currentResolution.refreshRateRatio.value;

        List<string> options = new List<string>();

        int currentResolutionIndex = 0;
        for (int i = 0; i < resolutions.Length; i++)
        {
            //only add if the refresh rate of said "resolution" is the same as our monitor refresh rate
            if (resolutions[i].refreshRateRatio.value == currentRefreshRate)
            {
                filteredResolutions.Add(resolutions[i]);
            }
        }

        for (int i = 0; i < filteredResolutions.Count; i++)
        {
            string option = filteredResolutions[i].width + " x " + filteredResolutions[i].height;

            if (filteredResolutions[i].width == Screen.currentResolution.width && filteredResolutions[i].height == Screen.currentResolution.height)
            {
                currentResolutionIndex = i;
            }

            if (filteredResolutions[i].width == Display.main.systemWidth && filteredResolutions[i].height == Display.main.systemHeight)
            {
                option += " (Native)";
            }

            options.Add(option);
        }

        resolutionDropdown.AddOptions(options);
        resolutionDropdown.value = currentResolutionIndex;
        resolutionDropdown.RefreshShownValue();

        windowModeDropdown.value = windowModeLookup.IndexOf(Screen.fullScreenMode);
        qualityLevelDropdown.value = QualitySettings.GetQualityLevel();
    }

    public void SetResolution(int resolutionIndex)
    {
        Resolution resolution = filteredResolutions[resolutionIndex];
        Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen);
    }

    public void SetWindowMode(int windowMode)
    {
        if (windowMode == 0)
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
        if (windowMode == 1)
            Screen.fullScreenMode = FullScreenMode.ExclusiveFullScreen;
        if (windowMode == 2)
            Screen.fullScreenMode = FullScreenMode.Windowed;
    }

    public void SetQualityLevel(int qualityIndex)
    {
        QualitySettings.SetQualityLevel(qualityIndex);
    }

    public void OnClickReturn()
    {
        MenuController._instance.GoTo(MenuController.MenuState.OPENING);
    }
}
