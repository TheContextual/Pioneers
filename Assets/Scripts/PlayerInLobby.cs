using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Transactions;
using System.Xml.Serialization;
using Unity.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

public class PlayerInLobby : NetworkBehaviour
{
    //  THIS CODE IS LEGACY, IT HAS ALL BEEN MIGRATED TO PLAYER NETWORK!!!
    //        THIS CODE IS LEGACY, IT HAS ALL BEEN MIGRATED TO PLAYER NETWORK!!!
    //      THIS CODE IS LEGACY, IT HAS ALL BEEN MIGRATED TO PLAYER NETWORK!!!
    //   THIS CODE IS LEGACY, IT HAS ALL BEEN MIGRATED TO PLAYER NETWORK!!!
    //          THIS CODE IS LEGACY, IT HAS ALL BEEN MIGRATED TO PLAYER NETWORK!!!
    //     THIS CODE IS LEGACY, IT HAS ALL BEEN MIGRATED TO PLAYER NETWORK
    // THIS CODE IS LEGACY, IT HAS ALL BEEN MIGRATED TO PLAYER NETWORK!!!
    bool boatColourSubbed = false;

    // Start is called before the first frame update
    void Start()
    {
        if (IsOwner)
        {
            Debug.Log($"localClientId of {OwnerClientId}: {NetworkManager.Singleton.LocalClientId}");

            if (IsHost)
            {
                //we want to subcribe to the method that detects when clients disconnect so we can update on other clients' screens
                NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;
            }

            //we need to let the lobby know that we have joined and we should update the player list
            UpdatePlayerListPart1ServerRpc(998877665544332211);

            if (IsHost)
                LobbyMenu._instance.SetupHostUI();
            else
                LobbyMenu._instance.SetupClientUI();

            LobbyMenu._instance.playerDisconnecting += DisconnectProcedure;
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void OnClientDisconnect(ulong clientId)
    {
        //Debug.Log("PLAYER DICSOCNSONCEBTB");
        UpdatePlayerListPart1ServerRpc(clientId);
    }

    void printPB(Dictionary<ulong, FixedString512Bytes> playerPB)
    {
        string result = "";
        foreach (KeyValuePair<ulong, FixedString512Bytes> valuePair in playerPB)
        {
            result += playerPB[valuePair.Key].ToString() + ", ";
        }
        result += "]";
        Debug.Log(result);
    }

    Dictionary<ulong, FixedString512Bytes> playerBoatColoursDict;

    [ServerRpc(RequireOwnership = false)]
    void CollectBoatColoursServerRpc(ulong disconnectedClientId, FixedString512Bytes colourString, ulong whoseColourIsIt)
    {
        //we need to call the server rpc on the host's player object so we have all the colour values in one place
        if (OwnerClientId == 0)
        {
            //--------------------------------------------------------------------------------------------------------------------------------------------------
            // CURRENT ISSUE: players reconnecting get assigned a different id (i.e. player 1 reconnects as player 2)
            //                this is a problem as assigning based on dictionary sizes and looping, "player 2" should not be able to exist without a "player 1"
            //--------------------------------------------------------------------------------------------------------------------------------------------------

            //Debug.Log($"Collected boat colour {colourString} from {whoseColourIsIt}");

            if (playerBoatColoursDict == null)
                playerBoatColoursDict = new Dictionary<ulong, FixedString512Bytes>();

            //Debug.Log($"playerBoatColoursDict.ContainsKey({whoseColourIsIt}) == {playerBoatColoursDict.ContainsKey(whoseColourIsIt)}");
            if (!playerBoatColoursDict.ContainsKey(whoseColourIsIt))
            {
                Debug.Log($"Adding colour from {whoseColourIsIt}");
                playerBoatColoursDict.Add(whoseColourIsIt, colourString);
            }

            //printPB(playerBoatColoursDict);

            Debug.Log($"(Dict){playerBoatColoursDict.Count} == {NetworkManager.Singleton.ConnectedClientsList.Count}(playerCount)");

            //this fetches the list of playerIDs
            List<ulong> clientIdList = NetworkManager.Singleton.ConnectedClientsIds.ToList();

            //in case someone has disconnected
            if (disconnectedClientId != 998877665544332211)
            {
                clientIdList.Remove(disconnectedClientId);
            }

            //when our last player has given us their colour
            if (playerBoatColoursDict.Count == clientIdList.Count)
            {
                //players will send their colours at different times, so there is no guarantee that the order in which we receive them is correct
                //therefore we need to store the colours in a dictionary and keep track of who the colour belongs to
                //to be able to pass over a network they need to be in an array form
                //so we split up the dictionary into two lists that have matching key-values on equal indices
                //then convert that into arrays when passing to part 2 server rpc

                List<FixedString512Bytes> boatColours = new List<FixedString512Bytes>();
                List<ulong> clientIdsMapping = new List<ulong>();

                foreach (KeyValuePair<ulong, FixedString512Bytes> pair in playerBoatColoursDict)
                {
                    boatColours.Add(pair.Value);
                    clientIdsMapping.Add(pair.Key);
                }

                UpdatePlayerListPart2ServerRpc(disconnectedClientId, boatColours.ToArray(), clientIdsMapping.ToArray());
            }
        }
        else
        {
            NetworkManager.Singleton.ConnectedClientsList[0].PlayerObject.GetComponent<PlayerInLobby>().CollectBoatColoursServerRpc(disconnectedClientId, colourString, whoseColourIsIt);
        }
    }

    [ClientRpc]
    void GetBoatColourClientRpc(ulong disconnectedClientId)
    {
        if (IsOwner)
        {
            Color colour = LobbyMenu._instance.GetBoatColour();
            FixedString512Bytes colourString = SerialiseToXmlString(colour);
            CollectBoatColoursServerRpc(disconnectedClientId, colourString, OwnerClientId);
        }
    }


    [ServerRpc(RequireOwnership = false)]
    private void UpdatePlayerListPart1ServerRpc(ulong disconnectedClientId)
    {
        //go through list of clients and get their boat colour
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClientsList[i].PlayerObject.GetComponent<PlayerInLobby>().GetBoatColourClientRpc(disconnectedClientId);
        }

        //the second part of the server rpc gets called after all players have returned their boat colour
    }


    [ServerRpc(RequireOwnership = false)]
    private void UpdatePlayerListPart2ServerRpc(ulong disconnectedClientId, FixedString512Bytes[] colourStrings, ulong[] clientIdsMapping)
    {
        //clear boat colour list for next time we need to fetch the boat colours
        playerBoatColoursDict.Clear();

        //this fetches the list of playerIDs
        List<ulong> clientIdList = NetworkManager.Singleton.ConnectedClientsIds.ToList();

        //in case this function is being called because of a disconnect (i.e. the supplied id is not the chosen 'invalid id number') then we want to remove that id from the list before giving it to our ui
        if (disconnectedClientId != 998877665544332211)
        {
            clientIdList.Remove(disconnectedClientId);
        }

        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClientsList[i].PlayerObject.GetComponent<PlayerInLobby>().UpdatePlayerListClientRpc(clientIdList.ToArray(), colourStrings, clientIdsMapping);
        }
    }

    [ClientRpc]
    private void UpdatePlayerListClientRpc(ulong[] clientIds, FixedString512Bytes[] colourStrings, ulong[] clientIdsMapping)
    {
        if (IsOwner)
        {
            Debug.Log($"I {OwnerClientId} am updating my list to {ArrayToString(clientIds)}");
            
            Dictionary<ulong, Color> colours = new Dictionary<ulong, Color>();

            for (int i = 0; i < colourStrings.Length; i++)
            {
                colours.Add(clientIdsMapping[i], DeserialiseXmlString(colourStrings[i].ToString()));
            }

            //we update the lobby menu information
            LobbyMenu._instance.UpdatePlayerList(clientIds, colours);

            //stops us from resubscribing over and over again
            if (!boatColourSubbed)
            {
                LobbyMenu._instance.sendBoatColour += UpdateBoatColour;
                boatColourSubbed = true;
            }
        }
    }

    private void UpdateBoatColour(Color colour)
    {
        Debug.Log($"updating boat colour {colour}");
        FixedString512Bytes colourString = SerialiseToXmlString(colour);
        UpdateBoatColourServerRpc(NetworkObjectId - 1, colourString);
        //need to update player colour on everyone's screen
        //
        // Why is it NetworkObjectId - 1?
        //
        // because boat indices will lie somewhere between 0 and 3 as the max players is 4
        // this, coupled with network object id RECYCLING, means that each player has a network object id attached to them that identifies when they joined
        // which is also what determines their boat's position
        // the minus one is just there because it starts counting at 1 not 0, probably because network manager is 0 but idrk 
    }

    [ServerRpc(RequireOwnership = false)]
    void UpdateBoatColourServerRpc(ulong netIdWhichIsTheSameAsBoatIndex, FixedString512Bytes colourString)
    {
        Debug.Log($"updating boat colourString Server {colourString}");
        //calls on every client
        for (int i = 0; i < NetworkManager.Singleton.ConnectedClientsList.Count; i++)
        {
            NetworkManager.Singleton.ConnectedClientsList[i].PlayerObject.GetComponent<PlayerInLobby>().UpdateBoatColourClientRpc(netIdWhichIsTheSameAsBoatIndex, colourString);
        }
    }

    [ClientRpc]
    void UpdateBoatColourClientRpc(ulong netIdWhichIsTheSameAsBoatIndex, FixedString512Bytes colourString)
    {
        if (IsOwner)
        {
            Debug.Log($"updating boat colourString Client {colourString}");
            Color colour = DeserialiseXmlString(colourString.ToString());

            //need to get the boat index not pass player index
            LobbyMenu._instance.UpdatePlayerBoatColour((int)netIdWhichIsTheSameAsBoatIndex, colour);
        }
    }

    void DisconnectProcedure()
    {
        if (IsOwner)
        {
            if (IsHost)
            {
                NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;
            }

            LobbyMenu._instance.sendBoatColour -= UpdateBoatColour;
            LobbyMenu._instance.playerDisconnecting -= DisconnectProcedure;

            LobbyMenu._instance.PlayerDisconnectProcedureFinished();

            boatColourSubbed = false;
        }
    }

    string ArrayToString(ulong[] array)
    {
        string result = "[";
        for (int i = 0; i < array.Length; i++)
        {
            result += array[i].ToString();
            if (i != array.Length - 1)
                result += ", ";
        }
        result += "]";
        return result;
    }

    FixedString512Bytes SerialiseToXmlString(Color colour)
    {
        XmlSerializer serialiser = new XmlSerializer(typeof(Color));
        StringWriter sw = new StringWriter();
        serialiser.Serialize(sw, colour);
        return sw.ToString();
    }

    Color DeserialiseXmlString(string xmlString)
    {
        XmlSerializer serialiser = new XmlSerializer(typeof(Color));
        StringReader sr = new StringReader(xmlString);
        return (Color)serialiser.Deserialize(sr);
    }
}
