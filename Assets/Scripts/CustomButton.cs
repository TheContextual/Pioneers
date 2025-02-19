using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using TMPro;

public class CustomButton : MonoBehaviour, IPointerClickHandler
{
    public delegate void AddTo(Resource resource);
    public delegate void RemoveFrom(Resource resource);

    public AddTo addToMethod;
    public RemoveFrom removeFromMethod;
    public Resource thisResource;

    public GameObject visualIndicator;

    [SerializeField] private Color requestColour = new Color(25, 107, 0);  //Green
    [SerializeField] private Color offeringColour = new Color(153, 18, 0); //Red

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            addToMethod?.Invoke(thisResource);
        else if (eventData.button == PointerEventData.InputButton.Right)
            removeFromMethod?.Invoke(thisResource);
    }

    public void UpdateSelf(List<Resource> request, List<Resource> offering)
    {
        int resourceCount = 0;

        for (int i = 0; i < request.Count; i++)
        {
            if (request[i] == thisResource)
                //update the visual accordingly
                resourceCount++;
        }

        for (int i = 0; i < offering.Count; i++)
        {
            if (offering[i] == thisResource)
                //update the visual accordingly
                resourceCount--;
        }

        //Update the visuals
        if (resourceCount > 0)
        {
            //then it is a request, make it GREEN   :]
            visualIndicator.SetActive(true);
            visualIndicator.GetComponent<Image>().color = requestColour;
            visualIndicator.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = "+" + resourceCount;
        }
        if (resourceCount < 0)
        {
            //then it is an offering, make it RED  >:]
            visualIndicator.SetActive(true);
            visualIndicator.GetComponent<Image>().color = offeringColour;
            visualIndicator.transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = "-" + Mathf.Abs(resourceCount);
        }
        if (resourceCount == 0)
        {
            //then make it DISAPPEAR                :\
            visualIndicator.SetActive(false);
        }
    }
}