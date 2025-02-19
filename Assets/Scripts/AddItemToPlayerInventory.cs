using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AddItemToPlayerInventory : MonoBehaviour
{
    public void AddItemToPlayerInv()
    {
        GameObject.Find("Player0").GetComponent<PlayerNetwork>().AddToInventory(new List<Resource> { Resource.Cotton, Resource.Iron, Resource.Meat, Resource.Gems, Resource.Bamboo }, 0); 
    }
}
