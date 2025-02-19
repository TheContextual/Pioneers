using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PlayerListFunctionality : MonoBehaviour
{
    [SerializeField] private GameObject playerBoard;
    [SerializeField] private GameObject playerModel;
    [SerializeField] private GameObject playerModelParent;

    [SerializeField] private List<Vector2> playerStartingPositions;

    public void UpdateBoatColour(int boatIndex, Color colour)
    {
        //Debug.Log($"updating boat colour of {boatIndex} to {colour}");
        playerModelParent.transform.GetChild(boatIndex).Find("Ropes").GetComponent<Image>().color = colour;
    }

    public void UpdatePlayerList(ulong[] playerList, Dictionary<ulong, Color> colourDict)
    {
        ClearPlayerList();
        PopulatePlayerList(playerList);

        ClearPlayerModels();
        SpawnPlayerModels(playerList, colourDict);
    }

    void ClearPlayerList()
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
    }

    void PopulatePlayerList(ulong[] playerList)
    {
        for (int i = 0; i < playerList.Length; i++)
        {
            //we are creating a player board as a child of the player list (this object) and then grabbing a reference to the board's text component
            TextMeshProUGUI playerBoardText = Instantiate(playerBoard, transform).transform.GetChild(0).GetComponent<TextMeshProUGUI>();

            playerBoardText.text = $"Player {playerList[i]}";
        }
    }

    void ClearPlayerModels()
    {
        for (int i = 0; i < playerModelParent.transform.childCount; i++)
        {
            Destroy(playerModelParent.transform.GetChild(i).gameObject);
        }
    }

    void SpawnPlayerModels(ulong[] playerList, Dictionary<ulong, Color> colourDict)
    {
        int i = 0;
        foreach (KeyValuePair<ulong, Color> pair in colourDict)
        {
            GameObject model = Instantiate(playerModel, playerModelParent.transform);
            model.transform.localPosition = playerStartingPositions[i];
            model.transform.Find("Ropes").GetComponent<Image>().color = colourDict[playerList[i]];
            i++;
        }
    }
}
