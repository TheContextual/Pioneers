using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUIFunctionality : MonoBehaviour
{
    public TextMeshProUGUI CottonText;
    public TextMeshProUGUI IronText;
    public TextMeshProUGUI MeatText;
    public TextMeshProUGUI GemsText;
    public TextMeshProUGUI BambooText;

    public GameObject transmuteButton;

    public void UpdateUI(Inventory inventory)
    {
        //Debug.Log("Updating inventory");


        int cotton = 0;
        int iron = 0;
        int meat = 0;
        int gems = 0;
        int bamboo = 0;

        //Debug.Log($"invString: {inventory.AsString()}");

        //deserialising just in case we aren't on the server
        List<Resource> inventoryList = ResourceUtils.DestringifyResources(inventory.AsString());

        //loop through inventory and tally up resource counts
        for (int i = 0; i < inventoryList.Count; i++)
        {
            if (inventoryList[i] == Resource.Grain)
            {
                cotton++;
            }
            if (inventoryList[i] == Resource.Metal)
            {
                iron++;
            }
            if (inventoryList[i] == Resource.Livestock)
            {
                meat++;
            }
            if (inventoryList[i] == Resource.Stone)
            {
                gems++;
            }
            if (inventoryList[i] == Resource.Wood)
            {
                bamboo++;
            }
        }

        //Debug.Log($"cotton: {cotton}\niron: {iron}\nmeat: {meat}\ngems: {gems}\nbamboo: {bamboo}\n");

        CottonText.text = cotton.ToString();
        IronText.text = iron.ToString();
        MeatText.text = meat.ToString();
        GemsText.text = gems.ToString();
        BambooText.text = bamboo.ToString();
    }

    public void UpdateTransmute(float transmuteChance)
    {
        // IN EDITOR:
        //HUE: 0 - 360 
        //SAT: 0 - 100
        //VAL: 0 - 100

        // IN CODE:
        //HUE: 0 - 1 
        //SAT: 0 - 1
        //VAL: 0 - 1

        //Debug.Log($"transmuteChance: {transmuteChance/100f}");
        float hueLerp = Mathf.Lerp(0, 113, transmuteChance / 100f);
        hueLerp = Mathf.RoundToInt(hueLerp);
        //Debug.Log($"hueLerp: {hueLerp}");

        Color colourBefore = transmuteButton.GetComponent<Image>().color;
        //Debug.Log($"colour before: ({colourBefore.r * 255}, {colourBefore.g * 255}, {colourBefore.b * 255})");
        Color panelColour = Color.HSVToRGB(hueLerp/360, 67f/100, 100f/100);
        //Debug.Log($"colour after: ({panelColour.r * 255}, {panelColour.g * 255}, {panelColour.b * 255})");
        
        Color symbolColour = Color.HSVToRGB(hueLerp/360, 100f/100, 38f/100);

        transmuteButton.GetComponent<Image>().color = panelColour;
        transmuteButton.transform.GetChild(0).GetComponent<Image>().color = symbolColour;
    }
}
