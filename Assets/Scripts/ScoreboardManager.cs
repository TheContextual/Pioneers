using Mono.Cecil.Cil;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


//this script is interesting as it is something i haven't really done before
//basically, this class is not gonna do really anything itself, its going to be told when to update by other classes and need to have its values updated by other classes
//which i think is pretty cool, programmer grey beards out there are probably seething or smth, idk if this is bad practice, probs is
public class ScoreboardManager : MonoBehaviour
{
    [SerializeField] private GameObject scoreBlockObject;
    [SerializeField] private GameObject playerListObject;

    private List<GameObject> scoreBlockList = new List<GameObject>();

    //custom class alert! 
    // PlayerList is defined at the bottom of this document, it inherits from 'List<>' and just adds ONE method
    [SerializeField] public PlayerList<PlayerInfo> playerList = new PlayerList<PlayerInfo>();
    [SerializeField] private PlayerList<PlayerInfo> previousPlayerList = new PlayerList<PlayerInfo>();

    private void Awake()
    {
        playerListObject = Instantiate(playerListObject, transform);
    }

    public void UpdateVisualScoreboard()
    {
        Debug.Log("UPDATING SCORE VISUALS");

        //Part 1: Has the number of players changed?

        //is it less players?
        if (playerList.Count < previousPlayerList.Count)
        {
            Debug.Log("less");
            List<int> playersWhoHaveLeft = new List<int>();

            //work out which players have left
            for (int i = 0; i < previousPlayerList.Count; i++)
            {
                //contains is a little dodgy sometimes with reference types, so i've made a custom contains for this scenario >:)
                if (!playerList.CContains(previousPlayerList[i]))
                {
                    playersWhoHaveLeft.Add(i);
                }
            }

            //remove those players' score blocks
            for (int i = 0; i < playersWhoHaveLeft.Count; i++)
            {
                //go through the playerlist and remove the prefabs associated with those players
            }
        }

        //is it more players?
        if (playerList.Count > previousPlayerList.Count)
        {
            List<PlayerInfo> playersWhoHaveJoined = new List<PlayerInfo>();

            //work out who has joined
            for (int i = 0; i < playerList.Count; i++)
            {
                //contains is a little dodgy sometimes with reference types, so i've made a custom contains for this scenario >:)
                if (!previousPlayerList.CContains(playerList[i]))
                {
                    playersWhoHaveJoined.Add(playerList[i]);
                }
            }

            //PrintPlayerInfoList(playersWhoHaveJoined);

            //add those players' score blocks
            for (int i = 0; i < playersWhoHaveJoined.Count; i++)
            {
                //go through the playerlist and remove the prefabs associated with those players
                GameObject newScoreBlock = Instantiate(scoreBlockObject, playerListObject.transform);

                ScoreBlockManager scoreBlockManager = newScoreBlock.GetComponent<ScoreBlockManager>();
                scoreBlockManager.PlayersInfo = playersWhoHaveJoined[i];

                scoreBlockList.Add(newScoreBlock);
            }
        }

        previousPlayerList = playerList;
    }

    //BTW: the reason i can set the variable i created to the item at list index i is because my variable is storing a reference to that variable and not the values themselves
    //     therefore by setting the value using my variable it actually changes the item in the list and looks cleaner
    public void AddPlayerPoints(ulong ownerId, int numPoints)
    {
        PlayerInfo player = new PlayerInfo();

        //firstly find our player
        for (int i = 0; i < playerList.Count; i++)
        {
            if (playerList[i].ID == ownerId)
            {
                Debug.Log($"found player (i:{i})");
                player = playerList[i];
            }
            else
            {
                Debug.Log($"did not find player (i:{i})");
            }
        }


        Debug.Log($"Updated player points for {player.ID}: {player.points}");
        //secondly update their score
        player.points += numPoints;

        Debug.Log($"Updated player points for {player.ID}: {player.points}");

        //thirdly update their score block
        for (int i = 0; i < scoreBlockList.Count; i++)
        {
            ScoreBlockManager scoreBlockManager = scoreBlockList[i].GetComponent<ScoreBlockManager>();

            if (scoreBlockManager.PlayersInfo.ID == ownerId)
            {
                scoreBlockManager.PlayersInfo = player;
                Debug.Log($"points after assignment: {scoreBlockManager.PlayersInfo.points}");
            }
        }

        for (int i = 0; i < playerList.Count; i++)
        {
            if (playerList[i].ID == ownerId)
                playerList[i] = player;
        }
            //Debug.Log($"Updated player points for {player.ID}: {player.points} -> {numPoints}");

        }

    void PrintPlayerInfoList(List<PlayerInfo> players)
    {
        for (int i = 0; i < players.Count; i++)
        {
            Debug.Log($"ID: {players[i].ID}\nname: {players[i].name}\ncolour: {players[i].colour}\npoints: {players[i].points}");
        }
    }
}

public class PlayerList<T> : List<PlayerInfo>
{
    public bool CContains(PlayerInfo playerInfo)
    {
        for (int i = 0; i < this.Count; i++)
        {
            if (this[i].ID == playerInfo.ID && this[i].name == playerInfo.name)
            {
                return true;
            } 
        }

        return false;
    }
}
