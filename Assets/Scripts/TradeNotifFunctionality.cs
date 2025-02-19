using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TradeNotifFunctionality : MonoBehaviour
{
    [SerializeField] private GameObject requestText;
    [SerializeField] private GameObject offeringText;
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button rejectButton;

    private PlayerNetwork owner;

    public string ownerName;

    private TradeInfo tradeInfo;

    public void SetOwner(PlayerNetwork owner)
    {
        this.owner = owner;
        ownerName = owner.name;
    }

    public void DisplayTradeDetails(TradeInfo tradeInfo)
    {
        this.tradeInfo = tradeInfo;

        UpdateText request = requestText.AddComponent<UpdateText>();
        request.owner = gameObject;
        request.tradeInfo = tradeInfo;
        request.isRequest = true;
        request.UpdateSelf();

        UpdateText offering = offeringText.AddComponent<UpdateText>();
        offering.owner = gameObject;
        offering.tradeInfo = tradeInfo;
        offering.isRequest = false;
        offering.UpdateSelf();
    }

    public void SetupButtons(ulong receiver, ulong tradeInitiator)
    {
        acceptButton.onClick.AddListener(() =>
        {
            if (owner != null)
            {
                owner.CommitTradeOffer(tradeInitiator, receiver, tradeInfo);
                Destroy(gameObject);
            }
        });

        rejectButton.onClick.AddListener(() =>
        {
            if (owner != null)
            {
                owner.RejectTradeOffer(tradeInitiator, receiver, tradeInfo);
                Destroy(gameObject);
            }
        });
    }
}
