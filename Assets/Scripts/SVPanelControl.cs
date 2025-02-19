using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SVPanelControl : MonoBehaviour, IDragHandler, IPointerClickHandler
{
    [SerializeField] private Image pickerImage;

    private RawImage satValImage;

    private ColourPickerControl colourControl;

    private RectTransform rectTransform;
    private RectTransform pickerTransform;

    private void Awake()
    {
        satValImage = GetComponent<RawImage>();
        colourControl = FindObjectOfType<ColourPickerControl>();
        rectTransform = GetComponent<RectTransform>();

        pickerTransform = pickerImage.GetComponent<RectTransform>();
        pickerTransform.position = new Vector2(-(rectTransform.sizeDelta.x * 0.5f), -(rectTransform.sizeDelta.y * 0.5f));
    }

    public void CreateRandomStartingColour()
    {
        //random starting colour!
        pickerTransform.localPosition = new Vector2(Random.Range(-(rectTransform.sizeDelta.x * 0.5f), (rectTransform.sizeDelta.x * 0.5f)), Random.Range(-(rectTransform.sizeDelta.y * 0.5f), (rectTransform.sizeDelta.y * 0.5f)));
        float xNorm = (pickerTransform.localPosition.x + (rectTransform.sizeDelta.x * 0.5f)) / rectTransform.sizeDelta.x;
        float yNorm = (pickerTransform.localPosition.y + (rectTransform.sizeDelta.y * 0.5f)) / rectTransform.sizeDelta.y;
        colourControl.SetSatVal(xNorm, yNorm);
    }

    void UpdateColour(PointerEventData eventData)
    {
        Vector3 pos = rectTransform.InverseTransformPoint(eventData.position);

        float deltaX = rectTransform.sizeDelta.x * 0.5f;
        float deltaY = rectTransform.sizeDelta.y * 0.5f;

        if (pos.x < -deltaX)
        {
            pos.x = -deltaX;
        }
        if (pos.x > deltaX)
        {
            pos.x = deltaX;
        }

        if (pos.y < -deltaY)
        {
            pos.y = -deltaY;
        }
        if (pos.y > deltaY)
        {
            pos.y = deltaY;
        }

        float x = pos.x + deltaX;
        float y = pos.y + deltaY;

        float xNorm = x / rectTransform.sizeDelta.x;
        float yNorm = y / rectTransform.sizeDelta.y;

        pickerTransform.localPosition = pos;
        pickerImage.color = Color.HSVToRGB(0, 0, 1 - yNorm);

        colourControl.SetSatVal(xNorm, yNorm);
    }

    public void OnDrag(PointerEventData eventData)
    {
        UpdateColour(eventData);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        UpdateColour(eventData);
    }
}
