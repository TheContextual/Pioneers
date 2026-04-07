using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(TextMeshProUGUI))]
public class UpdateText : MonoBehaviour
{
    public GameObject owner;
    public TradeInfo tradeInfo;
    public bool isRequest;

    public UpdateText(GameObject owner)
    {
        this.owner = owner;
    }
    void Start()
    {
        //Debug.Log("Owner: " + owner.name);
    }

    public void UpdateSelf()
    {
        if (isRequest)
        {
            Display(tradeInfo.request);
        }
        else
        {
            Display(tradeInfo.offering);
        }
    }

    void Display(List<Resource> resources)
    {
        int cotton = 0;
        int iron = 0;
        int meat = 0;
        int gems = 0;
        int bamboo = 0;

        for (int i = 0; i < resources.Count; i++)
        {
            if (resources[i] == Resource.Grain)
                cotton++;
            if (resources[i] == Resource.Metal)
                iron++;
            if (resources[i] == Resource.Livestock)
                meat++;
            if (resources[i] == Resource.Stone)
                gems++;
            if (resources[i] == Resource.Wood)
                bamboo++;
        }

        GetComponent<TextMeshProUGUI>().text = ResourcesToText(cotton, iron, meat, gems, bamboo);
    }

    string ResourcesToText(int cotton, int iron, int meat, int gems, int bamboo)
    {
        string returnText = "";
        if (cotton > 0)
        {
            returnText += cotton.ToString() + "x Cotton\n";
        }
        if (iron > 0)
        {
            returnText += iron.ToString() + "x Iron\n";
        }
        if (meat > 0)
        {
            returnText += meat.ToString() + "x Meat\n";
        }
        if (gems > 0)
        {
            returnText += gems.ToString() + "x Gems\n";
        }
        if (bamboo > 0)
        {
            returnText += bamboo.ToString() + "x Bamboo\n";
        }

        return returnText;
    }
}
