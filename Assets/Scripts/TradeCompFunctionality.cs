using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TradeCompFunctionality : MonoBehaviour
{
    [SerializeField] private GameObject requestText;
    [SerializeField] private GameObject offeringText;
    [SerializeField] private TextMeshProUGUI player1;
    [SerializeField] private TextMeshProUGUI player2;
    [SerializeField] private Image lifetimeBarMask;

    private PlayerNetwork owner;

    public string ownerName;

    private TradeInfo tradeInfo;

    private bool dying = false;
    private float timeToLive;
    float fillAmount = 0;

    public void SetOwner(PlayerNetwork owner)
    {
        this.owner = owner;
        ownerName = owner.name;
    }

    public void DisplayTradeDetails(string nameR, string nameS, TradeInfo tradeInfo)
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

        player1.text = nameR;
        player2.text = nameS;
    }

    void Update()
    {
        if (dying)
        {
            fillAmount += (Time.deltaTime / timeToLive);

            lifetimeBarMask.fillAmount = fillAmount;
        }
    }


    /// <summary>
    /// This starts a coroutine that will destroy the notification after the desired amount of seconds have passed
    /// </summary>
    public void CountdownToExtinction(float seconds)
    {
        dying = true;
        timeToLive = seconds;
        StartCoroutine(BeginCountdown(seconds));
    }

    private IEnumerator BeginCountdown(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        Destroy(gameObject);
    }
}
