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

    bool cornerNodesSet = false;
    [SerializeField] int[] cornerNodes = new int[6];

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

    public int[] CornerNodes
    {
        get
        {
            return cornerNodes;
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

    public void SetVisualHexCoords()
    {
        hexCoordsText.text = hexCoordinates.ToString();
    }

    /// <summary>
    /// Make sure ids is exactly length 6 or else this will fail<br></br><br></br>
    /// <b>WARNING: THIS METHOD CAN ONLY BE CALLED ONCE, AFTERWARDS IT WILL HAVE NO EFFECT</b>
    /// </summary>
    public void SetCornerNodeIDs(int[] ids)
    {
        if (!cornerNodesSet)
        {
            if (ids.Length == 6)
            {
                // this is a deep copy, we don't want to hold a reference to an external array
                for (int i = 0; i < 6; i++)
                {
                    cornerNodes[i] = ids[i];
                }
            }
            else
                throw new Exception($"Array {nameof(ids)} does not have length of 6!"); // this is to stop a silent failure
        }
        cornerNodesSet = true;
    }

    public void Flash()
    {
        animator.SetTrigger("Flash");
    }

    //==================================
    //METHODS FOR MISCALLANEOUS PURPOSES
    //==================================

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
