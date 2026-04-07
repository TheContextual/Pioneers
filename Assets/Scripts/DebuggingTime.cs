using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DebuggingTime : MonoBehaviour
{
    private void OnDestroy()
    {
        Debug.Log("------------------------------------Network Manager has been destroyed!!-----------------------------------");
    }
}
