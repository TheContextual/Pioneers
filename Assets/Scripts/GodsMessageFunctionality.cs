using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GodsMessageFunctionality : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI resultText;

    private PlayerNetwork owner;

    public string ownerName;

    private int result;

    public void SetOwner(PlayerNetwork owner)
    {
        this.owner = owner;
        ownerName = owner.name;
    }

    public void DisplayResult(int result)
    {
        this.result = result;

        resultText.text = result.ToString();
    }

    /// <summary>
    /// This starts a coroutine that will destroy the notification after the desired amount of seconds have passed
    /// </summary>
    public void CountdownToExtinction(float seconds)
    {
        StartCoroutine(BeginCountdown(seconds));
    }

    private IEnumerator BeginCountdown(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        Destroy(gameObject);
    }
}
