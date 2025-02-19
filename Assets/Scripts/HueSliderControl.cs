using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HueSliderControl : MonoBehaviour
{
    private ColourPickerControl colourControl;
    private RectTransform rectTransform;

    private Slider slider;

    private void Awake()
    {
        colourControl = FindObjectOfType<ColourPickerControl>();
        rectTransform = GetComponent<RectTransform>();
        slider = GetComponent<Slider>();
    }

    public void CreateRandomStartingColour()
    {
        //random starting colour!
        slider.value = Random.Range(0f, 1f);
        colourControl.UpdateSatValImage();
    }
}
