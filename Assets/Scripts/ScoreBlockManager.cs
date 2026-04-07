using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScoreBlockManager : MonoBehaviour
{
    [SerializeField] private PlayerInfo playersInfo;

    public PlayerInfo PlayersInfo
    {
        get
        {
            return playersInfo;
        }

        set
        {
            playersInfo = value;

            Debug.Log($"points: {value.points}");
            ID = playersInfo.ID;
            name = playersInfo.name;
            colour = playersInfo.colour;
            points = playersInfo.points;
            UpdatePhysicalGameObject();
        }
    }

    [SerializeField] private ulong ID;
    [SerializeField] private string name;
    [SerializeField] private Color colour;
    [SerializeField] private int points;

    [SerializeField] private GameObject backPanel;
    [SerializeField] private GameObject playerText;
    [SerializeField] private GameObject scoreText;

    void UpdatePhysicalGameObject()
    {
        Debug.Log("UPDATING PLAYER INFO ");

        //in here we can update the display of the object to match the player info

        backPanel.GetComponent<Image>().color = playersInfo.colour;
        playerText.GetComponent<TextMeshProUGUI>().text = playersInfo.name;
        scoreText.GetComponent<TextMeshProUGUI>().text = playersInfo.points.ToString();
    }
}
