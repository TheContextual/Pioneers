using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.U2D;

public class PlaceNode : MonoBehaviour
{
    int id;

    int[] neighbourNodes = new int[3] { -1, -1, -1 };

    PolygonCollider2D collider;
    SpriteRenderer renderer;

    Buildings building;
    Color buildingColour;
    ulong buildingOwner;

    bool constructed = false;

    public int ID
    {
        get
        {
            return id;
        }
    }

    public int[] NeighbourNodes
    {
        get
        {
            return neighbourNodes;
        }
    }

    public Buildings Building
    {
        get
        {
            return building;
        }
    }

    public ulong BuildingOwner
    {
        get
        {
            return buildingOwner;
        }
    }

    public void Constructor(int id, float radius, int hexIndex)
    {
        if (!constructed)
        {
            this.id = id;
            name = $"Place Node {id}";
            collider = this.AddComponent<PolygonCollider2D>();

            // depends on the position of the vertex along the hex
            float rotation = hexIndex % 2 == 0 ? 180 : 0;
            // center here is 0,0 because we do not want it offset from the center of our polygon collider
            collider.SetPath(0, TrianglePath(new Vector2(0f, 0f), radius, rotation * Mathf.Deg2Rad));

            collider.isTrigger = true;

            renderer = this.AddComponent<SpriteRenderer>(); // <- this will be necessary for displaying our buildings and previews

            constructed = true;
        }
    }
    
    // for all three of these methods, we are trusting that tile manager has done all the checks necessary
    public void Preview(Buildings building, Color playerColour, ulong ownerID)
    {
        renderer.sprite = building.image;
        renderer.color = new Color(playerColour.r, playerColour.g, playerColour.b, 0.5f);
    }
    public void ClearPreview()
    {
        if (building == null)
        {
            renderer.sprite = null;
            renderer.color = new Color(0f, 0f, 0f, 0f);
        }
        else
        {
            renderer.sprite = building.image;
            renderer.color = buildingColour;
        }
    }
    public void Build(Buildings building, Color playerColour, ulong ownerID)
    {
        this.building = building;
        buildingColour = playerColour;
        buildingOwner = ownerID;

        renderer.sprite = building.image;
        renderer.color = new Color(playerColour.r, playerColour.g, playerColour.b, 1f);
    }

    static Vector2[] TrianglePath(Vector2 center, float radius, float rotation)
    {
        Vector2 point1 = new Vector2(
            center.x - radius * Mathf.Sin(rotation),
            center.y + radius * Mathf.Cos(rotation)
        );
        Vector2 point2 = new Vector2(
            center.x - radius * Mathf.Sin(rotation + 120 * Mathf.Deg2Rad),
            center.y + radius * Mathf.Cos(rotation + 120 * Mathf.Deg2Rad)
        );
        Vector2 point3 = new Vector2(
            center.x - radius * Mathf.Sin(rotation + 240 * Mathf.Deg2Rad),
            center.y + radius * Mathf.Cos(rotation + 240 * Mathf.Deg2Rad)
        );

        return new Vector2[3] { point1, point2, point3 };
    }
}
