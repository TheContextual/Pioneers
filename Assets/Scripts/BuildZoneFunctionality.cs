using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BuildZoneFunctionality : MonoBehaviour
{
    [SerializeField] private Buildings building;
    public delegate void commenceDragCallback(bool success, Buildings building);

    public int Building
    { 
        get;
        set;
    }

    public void StartNewDrag(commenceDragCallback methodInPlayerScriptToCallWhileDragIsPerformed)
    {
        methodInPlayerScriptToCallWhileDragIsPerformed(true, building);
    }
}
