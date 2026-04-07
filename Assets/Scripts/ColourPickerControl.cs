using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class ColourPickerControl : MonoBehaviour
{
    public float currentHue;
    public float currentSat;
    public float currentVal;

    [SerializeField] private RawImage hueImage;
    [SerializeField] private RawImage satValImage;
    [SerializeField] private RawImage outImage;

    [SerializeField] private Slider hueSlider;

    [SerializeField] private TMP_InputField hexInputField;

    [SerializeField] private SVPanelControl svPanelControl;
    [SerializeField] private HueSliderControl hueSliderControl;

    private Texture2D hueTexture;
    private Texture2D satValTexture;
    private Texture2D outTexture;

    public event Action<Color> sendOutColour;

    private void Start()
    {
        CreateHueImage();

        CreateSatValImage();

        CreateOutImage();

        UpdateOutImage();

        CreateStartingColour();
    }

    void CreateStartingColour()
    {
        //one controls saturation and value, the other just the hue
        svPanelControl.CreateRandomStartingColour();
        hueSliderControl.CreateRandomStartingColour();
    }

    public Color GetCurrentColour()
    {
        return Color.HSVToRGB(currentHue, currentSat, currentVal);
    }

    private void OnEnable()
    {
        Color currentColour = GetCurrentColour();
        //Debug.Log($"Sending out: {currentColour}");
        if (sendOutColour != null)
            sendOutColour(currentColour);
    }

    private void CreateHueImage()
    {
        hueTexture = new Texture2D(1, 16);
        hueTexture.wrapMode = TextureWrapMode.Clamp;
        hueTexture.name = "HueTexture";

        for (int i = 0; i < hueTexture.height; i++)
        {
            hueTexture.SetPixel(0, i, Color.HSVToRGB(i / (float)hueTexture.height, 1, 0.8f));
        }

        hueTexture.Apply();
        currentHue = 0;

        hueImage.texture = hueTexture;
    }

    private void CreateSatValImage()
    {
        satValTexture = new Texture2D(16, 16);
        satValTexture.wrapMode = TextureWrapMode.Clamp;
        satValTexture.name = "SatValTexture";

        for (int y = 0; y < satValTexture.height; y++)
        {
            for (int x = 0; x < satValTexture.width; x++)
            {
                satValTexture.SetPixel(x, y, Color.HSVToRGB(currentHue, x / (float)satValTexture.width, y / (float)satValTexture.height));
            }
        }

        satValTexture.Apply();
        currentSat = 0;
        currentVal = 0;

        satValImage.texture = satValTexture;
    }

    private void CreateOutImage()
    {
        outTexture = new Texture2D(1, 16);
        outTexture.wrapMode = TextureWrapMode.Clamp;
        outTexture.name = "OutTexture";

        Color currentColour = Color.HSVToRGB(currentHue, currentSat, currentVal);

        for (int i = 0; i < outTexture.height; i++)
        {
            outTexture.SetPixel(0, i, currentColour);
        }

        outTexture.Apply();
        
        outImage.texture = outTexture;
    }

    private void UpdateOutImage()
    {
        Color currentColour = Color.HSVToRGB(currentHue, currentSat, currentVal);

        for (int i = 0; i < outTexture.height; i++)
        {
            outTexture.SetPixel(0, i, currentColour);
        }

        outTexture.Apply();

        hexInputField.text = ColorUtility.ToHtmlStringRGB(currentColour);

        if (sendOutColour != null)
            sendOutColour(currentColour);
    }

    public void SetSatVal(float sat, float val)
    {
        currentSat = sat;
        currentVal = val;

        UpdateOutImage();
    }

    public void UpdateSatValImage()
    {
        currentHue = hueSlider.value;

        for (int y = 0; y < satValTexture.height; y++)
        {
            for (int x = 0; x < satValTexture.width; x++)
            {
                satValTexture.SetPixel(x, y, Color.HSVToRGB(currentHue, x / (float)satValTexture.width, y / (float)satValTexture.height));
            }
        }

        satValTexture.Apply();

        UpdateOutImage();
    }

    public void OnTextInput()
    {
        if (hexInputField.text.Length < 6) { return; }

        Color newColor;

        if (ColorUtility.TryParseHtmlString("#" + hexInputField.text, out newColor))
            Color.RGBToHSV(newColor, out currentHue, out currentSat, out currentVal);

        hueSlider.value = currentHue;

        hexInputField.text = "";

        UpdateOutImage();
    }
}
