using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AddItemToPlayerInventory : MonoBehaviour
{
    public void AddItemToPlayerInv()
    {
        GameObject.Find("Player0").GetComponent<PlayerNetwork>().AddToInventory(new List<Resource> { Resource.Grain, Resource.Metal, Resource.Livestock, Resource.Stone, Resource.Wood }, 0); 
    }
}
