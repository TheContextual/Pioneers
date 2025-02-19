using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;
using UnityEngine.UI;

[System.Serializable]
[CreateAssetMenu(fileName = "New Building", menuName = "Building")]
public class Buildings : ScriptableObject
{
    public new Structure name;
    public int id;

    public List<Resource> recipe;

    public enum BuildingType
    { 
        Corner,
        Edge
    };

    public BuildingType type;

    public Sprite image;

}
