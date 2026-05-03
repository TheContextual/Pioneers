using Newtonsoft.Json.Bson;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class HexStuff : MonoBehaviour
{
    const float SQUARE_ROOT_3 = 1.73205f;

    [SerializeField] private Transform spriteTransform;

    [SerializeField] private float tileSize = 1.0f;

    /// <summary>
    /// order is q,s,r
    /// </summary>
    [SerializeField] private Vector3Int hexCoordinates = new Vector3Int(0, 0, 0);

    private float hexWidth;
    private float hexHeight;

    private float hexHorizSpacing;
    private float hexVertSpacing;

    [SerializeField] private Resource tileResource;

    [SerializeField] private SpriteRenderer filling;
    [SerializeField] private TextMeshPro resourceText;
    [SerializeField] private TextMeshPro numberText;
    [SerializeField] private TextMeshPro hexCoordsText;

    [SerializeField] private Animator animator;

    [SerializeField] private int number;

    Vector2[] hexCornerRelativePos = {
        new Vector2(0, 1),
        new Vector2(SQUARE_ROOT_3 * 0.5f, 0.5f),
        new Vector2(SQUARE_ROOT_3 * 0.5f, -0.5f),
        new Vector2(0, -1),
        new Vector2(-SQUARE_ROOT_3 * 0.5f, -0.5f),
        new Vector2(-SQUARE_ROOT_3 * 0.5f, 0.5f)
    };
    Vector2[] hexEdgeRelativePos = {
        new Vector2(0.433f, 0.75f),
        new Vector2(SQUARE_ROOT_3 * 0.5f, 0),
        new Vector2(0.433f, -0.75f),
        new Vector2(-0.433f, -0.75f),
        new Vector2(-SQUARE_ROOT_3 * 0.5f, 0),
        new Vector2(-0.433f, 0.75f)
    };
    Vector2[] hexCornerPositions = new Vector2[6];
    Vector2[] hexEdgePositions = new Vector2[6];

    Building[] hexCorners = new Building[6];
    Building[] hexEdges = new Building[6];

    [SerializeField] Structure[] hexCornersPreview = new Structure[6];
    [SerializeField] Structure[] hexEdgesPreview = new Structure[6];

    [SerializeField] private GameObject previewCircleList;
    [SerializeField] private GameObject previewLineList;
    [SerializeField] private GameObject previewTriangleList;

    [SerializeField] private GameObject circleList;
    [SerializeField] private GameObject lineList;
    [SerializeField] private GameObject triangleList;

    public delegate void callbackType1(bool success);
    public delegate void callbackType2(bool structurePresent, int cornerIndex);

    public Action<Vector3Int, int, Buildings, ulong> TryConstructOnCornerTileManager;
    public Action<Vector3Int, int, Buildings, ulong> TryConstructOnEdgeTileManager;
    public Action<Vector3Int, int, Buildings, Color, ulong> StartPreviewCornerTileManager;
    public Action<Vector3Int, int> EndPreviewCornerTileManager;
    public Action<Vector3Int, int, Buildings, Color, ulong> StartPreviewEdgeTileManager;
    public Action<Vector3Int, int> EndPreviewEdgeTileManager;

    #region +++PropertyDefinitions+++

    public Resource TileResource
    {
        get
        {
            return tileResource;
        }
        set
        {
            tileResource = value;
            resourceText.text = ResourceUtils.GetCharacter(value).ToString();
            filling.color = ResourceUtils.GetColour(value);
        }
    }

    public float TileSize
    {
        get
        {
            return tileSize;
        }
        set
        {
            tileSize = value;
            OnTileSizeUpdated();
        }
    }

    public int Number
    {
        get
        {
            return number;
        }
        set
        {
            number = value;
            numberText.text = value.ToString();
        }
    }

    public Vector3Int HexCoordinates
    {
        get
        {
            return hexCoordinates;
        }
        set
        {
            hexCoordinates = value;
            OnUpdateHexCoordinates();
        }
    }

    public Building[] HexCorners
    {
        get
        {
            return hexCorners;
        }
    }

    public Building[] HexEdges
    {
        get
        {
            return hexEdges;
        }
    }

    public Vector2[] HexCornerPositions
    {
        get
        {
            return hexCornerPositions;
        }
    }

    public Vector2[] HexCornerRelativePos
    {
        get
        {
            return hexCornerRelativePos;
        }
    }
    #endregion

    void Awake()
    {
        hexWidth = tileSize * SQUARE_ROOT_3;
        hexHeight = tileSize * 2;

        hexHorizSpacing = hexWidth * 0.5f;
        hexVertSpacing = hexHeight * 0.75f;
    }

    void Start()
    {
        for (int i = 0; i < hexCornerRelativePos.Length; i++)
            hexCornerPositions[i] = new Vector2(
                hexCornerRelativePos[i].x + transform.position.x,
                hexCornerRelativePos[i].y + transform.position.y
            );

        for (int i = 0; i < hexEdgeRelativePos.Length; i++)
            hexEdgePositions[i] = new Vector2(
                hexEdgeRelativePos[i].x + transform.position.x,
                hexEdgeRelativePos[i].y + transform.position.y
            );
    }

    void Update()
    {

    }

    /* positions of 6 corners of the hexagon:
     * corner 0: (0, 1)
     * corner 1: (sqrt(3), 0.5)
     * corner 2: (sqrt(3), -0.5)
     * corner 3: (0, -1)
     * corner 4: (-sqrt(3), -0.5)
     * corner 5: (-sqrt(3), 0.5) 
     */


    public void PreviewStructure(Vector3 mousePos, Buildings building, Color playerColour, ulong ownerID)
    {
        if (building.type == Buildings.BuildingType.Corner)
            PreviewCornerStructure(mousePos, building, playerColour, ownerID);
        else if (building.type == Buildings.BuildingType.Edge)
            PreviewEdgeStructure(mousePos, building, playerColour, ownerID);
    }

    public void PlaceStructure(Vector3 mousePos, Buildings building, ulong ownerID)
    {
        if (building.type == Buildings.BuildingType.Corner)
            PlaceCornerStructure(mousePos, building, ownerID);
        else if (building.type == Buildings.BuildingType.Edge)
            PlaceEdgeStructure(mousePos, building, ownerID);
    }


    public void SetVisualHexCoords()
    {
        hexCoordsText.text = hexCoordinates.ToString();
    }

    public void Flash()
    {
        animator.SetTrigger("Flash");
    }

    //......................
    //CORNER PLACEMENT STUFF
    //......................



    private void PlaceCornerStructure(Vector3 mousePos, Buildings building, ulong ownerID)
    {
        int closestCorner = WorkOutClosestCorner(mousePos);
        //the checking and construction gets passed to the tile manager and eventually the server.
        //remember kids: never trust the client :)
        if (TryConstructOnCornerTileManager != null)                       //so uhhhhh yeah we gonna check if this is assigned, no need to cause unnecessary null reference exceptions
            TryConstructOnCornerTileManager(hexCoordinates, closestCorner, building, ownerID);
    }

    public void ConstructOnCorner(int cornerIndex, Buildings building, Color playerColour, ulong ownerID)
    {
        hexCorners[cornerIndex] = new Building(building.name, ownerID);
        UpdateCornerVisuals(cornerIndex, playerColour);
    }

    int closestCornerForPreview = -1;
    private void PreviewCornerStructure(Vector3 mousePos, Buildings building, Color playerColour, ulong ownerID)
    {
        //check if the corner has changed
        if (closestCornerForPreview != WorkOutClosestCorner(mousePos))
        {
            //we need to update the last corner by ending the preview there before starting one somewhere new
            //this helps ensure no 'trail' is left behind by the preview system
            if (closestCornerForPreview < 6 && closestCornerForPreview >= 0)
                if (EndPreviewCornerTileManager != null)
                    EndPreviewCornerTileManager(hexCoordinates, closestCornerForPreview);

            closestCornerForPreview = WorkOutClosestCorner(mousePos);

            //then start a preview at the new corner
            if (StartPreviewCornerTileManager != null)
                StartPreviewCornerTileManager(hexCoordinates, closestCornerForPreview, building, playerColour, ownerID);
            //we passing the responsibility of showing the preview to the tile manager
        }

        //one thing to note is that we don't need to run any rpc's since the preview happens PURELY on the client side
    }

    public void VisualPreviewOnCorner(int cornerIndex, Buildings building, Color playerColour)
    {
        //we check if it is in the right range here because
        //this can be called with a -1 index such as to just refresh the visuals
        //without needing to make a new preview on a new corner
        if (cornerIndex < 6 && cornerIndex >= 0)
        {
            if (building != null)
                hexCornersPreview[cornerIndex] = building.name;
            else
                hexCornersPreview[cornerIndex] = Structure.None;

            //Debug.Log("Visual Preview on hex (" + hexCoordinates.x + ", " + hexCoordinates.y + ", " + hexCoordinates.z + ") Adding corner " + cornerIndex);
        }

        //loop through 6 corners and update their previews
        for (int i = 0; i < 6; i++)
        {
            if (hexCornersPreview[i] == Structure.None)
            {
                previewCircleList.transform.GetChild(i).gameObject.SetActive(false);
                previewTriangleList.transform.GetChild(i).gameObject.SetActive(false);
            }
            if (hexCornersPreview[i] == Structure.Village)
            {
                //yes this is not affecting the preview list but the actual one. This IS intentional because you have to kill the image of the thing behind it to see the preview
                triangleList.transform.GetChild(i).gameObject.SetActive(false);
                GameObject circle = previewCircleList.transform.GetChild(i).gameObject;
                circle.SetActive(true);
                circle.GetComponent<SpriteRenderer>().color = new Color(playerColour.r, playerColour.g, playerColour.b, 0.5f);
            }
            if (hexCornersPreview[i] == Structure.Township)
            {
                //yes this is not affecting the preview list but the actual one. This IS intentional because you have to kill the image of the thing behind it to see the preview
                circleList.transform.GetChild(i).gameObject.SetActive(false);
                GameObject triangle = previewTriangleList.transform.GetChild(i).gameObject;
                triangle.SetActive(true);
                triangle.GetComponent<SpriteRenderer>().color = new Color(playerColour.r, playerColour.g, playerColour.b, 0.5f);
            }
        }
    }

    public void EndCornerPreview(int cornerIndex)
    {
        if (hexCornersPreview[cornerIndex] == Structure.Township)
        {
            if (hexCorners[cornerIndex].structure == Structure.Village)
            {
                //re enable the visual for the village
                circleList.transform.GetChild(cornerIndex).gameObject.SetActive(true);
            }
        }
        hexCornersPreview[cornerIndex] = Structure.None;
        VisualPreviewOnCorner(-1, null, new Color());
    }

    void UpdateCornerVisuals(int cornerIndex, Color playerColour)
    {
        if (hexCorners[cornerIndex].structure == Structure.None)
        {
            circleList.transform.GetChild(cornerIndex).gameObject.SetActive(false);
            triangleList.transform.GetChild(cornerIndex).gameObject.SetActive(false);
        }
        if (hexCorners[cornerIndex].structure == Structure.Village)
        {
            triangleList.transform.GetChild(cornerIndex).gameObject.SetActive(false);
            GameObject circle = circleList.transform.GetChild(cornerIndex).gameObject;
            circle.SetActive(true);
            circle.GetComponent<SpriteRenderer>().color = playerColour;
        }
        if (hexCorners[cornerIndex].structure == Structure.Township)
        {
            circleList.transform.GetChild(cornerIndex).gameObject.SetActive(false);
            GameObject triangle = triangleList.transform.GetChild(cornerIndex).gameObject;
            triangle.SetActive(true);
            triangle.GetComponent<SpriteRenderer>().color = playerColour;
        }
    }

    public int WorkOutClosestCorner(Vector3 mousePos)
    {
        int closestCorner = -1;
        float shortestDistance = 10000000f;
        float distance;
        //loop through the 6 corners of a hexagon
        for (int i = 0; i < hexCornerPositions.Length; i++)
        {
            distance = DistanceBetweenTwoPoints(hexCornerPositions[i], mousePos);
            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                closestCorner = i;
            }
        }

        return closestCorner;
    }



    //____________________
    //EDGE PLACEMENT STUFF
    //____________________



    private void PlaceEdgeStructure(Vector3 mousePos, Buildings building, ulong ownerID)
    {
        int closestEdge = WorkOutClosestEdge(mousePos);
        //Debug.Log("Closeset Edge: " + closestEdge);
        //the checking and construction gets passed to the tile manager and eventually the server.
        //remember kids: never trust the client :)
        if (TryConstructOnCornerTileManager != null)                       //so uhhhhh yeah we gonna check if this is assigned, no need to cause unnecessary null reference exceptions
            TryConstructOnEdgeTileManager(hexCoordinates, closestEdge, building, ownerID);
    }

    public void ConstructOnEdge(int edgeIndex, Color playerColour, Buildings building, ulong ownerID)
    {
        hexEdges[edgeIndex] = new Building(building.name, ownerID);
        UpdateEdgeVisuals(edgeIndex, playerColour);
    }

    int closestEdgeForPreview = -1;
    private void PreviewEdgeStructure(Vector3 mousePos, Buildings building, Color playerColour, ulong ownerID)
    {
        //check if the corner has changed
        if (closestEdgeForPreview != WorkOutClosestEdge(mousePos))
        {
            //we need to update the last corner by ending the preview there before starting one somewhere new
            //this helps ensure no 'trail' is left behind by the preview system
            if (EndPreviewEdgeTileManager != null)
                if (closestEdgeForPreview < 6 && closestEdgeForPreview >= 0)
                    EndPreviewEdgeTileManager(hexCoordinates, closestEdgeForPreview);

            closestEdgeForPreview = WorkOutClosestEdge(mousePos);

            //then start a preview at the new corner
            if (StartPreviewEdgeTileManager != null)
                StartPreviewEdgeTileManager(hexCoordinates, closestEdgeForPreview, building, playerColour, ownerID);
            //we passing the responsibility of showing the preview to the tile manager
        }
        //bottom text
    }

    public void VisualPreviewOnEdge(int edgeIndex, Buildings building, Color playerColour)
    {
        //we check if it is in the right range here because
        //this can be called with a -1 index such as to just refresh the visuals
        //without needing to make a new preview on a new corner
        if (edgeIndex < 6 && edgeIndex >= 0)
        {
            if (building != null)
                hexEdgesPreview[edgeIndex] = building.name;
            else
                hexEdgesPreview[edgeIndex] = Structure.None;
        }

        //loop through 6 edges and update their previews
        for (int i = 0; i < 6; i++)
        {
            if (hexEdgesPreview[i] == Structure.None)
                previewLineList.transform.GetChild(i).gameObject.SetActive(false);
            else if (hexEdgesPreview[i] == Structure.Road)
            {
                GameObject line = previewLineList.transform.GetChild(i).gameObject;
                line.SetActive(true);
                line.GetComponent<SpriteRenderer>().color = new Color(playerColour.r, playerColour.g, playerColour.b, 0.5f);
            }
        }
    }

    public void EndEdgePreview(int edgeIndex)
    {
        hexEdgesPreview[edgeIndex] = Structure.None;
        VisualPreviewOnEdge(-1, null, new Color());
    }

    void UpdateEdgeVisuals(int edgeIndex, Color playerColour)
    {
        if (hexEdges[edgeIndex].structure == Structure.None)
            lineList.transform.GetChild(edgeIndex).gameObject.SetActive(false);
        else if (hexEdges[edgeIndex].structure == Structure.Road)
        {
            GameObject line = lineList.transform.GetChild(edgeIndex).gameObject;
            line.SetActive(true);
            line.GetComponent<SpriteRenderer>().color = playerColour;
        }
    }

    public int WorkOutClosestEdge(Vector3 mousePos)
    {
        int closestEdge = -1;
        float shortestDistance = 10000000f;
        float distance;
        //loop through the 6 edges of a hexagon
        for (int i = 0; i < hexEdgePositions.Length; i++)
        {
            distance = DistanceBetweenTwoPoints(hexEdgePositions[i], mousePos);
            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                closestEdge = i;
            }
        }

        return closestEdge;
    }


    public void EndPreview()
    {
        for (int i = 0; i < 6; i++)
        {
            EndEdgePreview(i);
            EndCornerPreview(i);
        }
    }


    //==================================
    //METHODS FOR MISCALLANEOUS PURPOSES
    //==================================

    float DistanceBetweenTwoPoints(Vector2 pointA, Vector2 pointB)
    {
        //Debug.Log("pointA(" + pointA.x + ", " + pointA.y + ") " + "pointB(" + pointB.x + ", " + pointB.y + ") ");
        return Mathf.Sqrt((Mathf.Pow((pointB.x - pointA.x), 2)) + (Mathf.Pow((pointB.y - pointA.y), 2)));
    }


    void OnTileSizeUpdated()
    {
        //update size of the sprite
        spriteTransform.localScale = new Vector3(tileSize * 2, tileSize * 2);
    }

    void UpdateGlobalPosition(Vector3 ACoords, bool AIsHex = true)
    {
        if (AIsHex)
        {
            //some algorithm that converts between the two

            //conversions (assuming size is 1)

            //q = +0.86x, +0.5y     =  SQUARE_ROOT_3 * tileSize / 2 * q, tileSize / 2 * q
            //s = -0.86x, +0.5y     = -SQUARE_ROOT_3 * tileSize / 2 * s, tileSize / 2 * s
            //r = +0.00x, +1.0y     =                                  , tileSize     * r
            float x = (((SQUARE_ROOT_3 * tileSize) * 0.5f) * ACoords[0]) + (((-SQUARE_ROOT_3 * tileSize) * 0.5f) * ACoords[1])                          ;
            float y = (((                tileSize) * 0.5f) * ACoords[0]) + (((                 tileSize) * 0.5f) * ACoords[1]) + (tileSize * ACoords[2]);

            //finally creates and assigns position based on the converted coordinates
            transform.position = new Vector3(x, y);
        }
        else
        {
            //just set the position
            transform.position = ACoords;
        }
    }

    void OnUpdateHexCoordinates()
    {
        UpdateGlobalPosition(hexCoordinates, true);
    }
}
