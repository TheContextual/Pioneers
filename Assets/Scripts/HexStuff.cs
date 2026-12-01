using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HexStuff : MonoBehaviour
{
    const float SQUARE_ROOT_3 = 1.73205f;

    [Space(10)]
    [SerializeField] private Transform spriteTransform;

    /// <summary>
    /// order is q,s,r
    /// </summary>
    [Space(10)]
    [SerializeField] private Vector3Int hexCoordinates = new Vector3Int(0, 0, 0);

    private float hexWidth;
    private float hexHeight;

    private float hexHorizSpacing;
    private float hexVertSpacing;

    [SerializeField] private Resource tileResource;

    [Space(10)]
    [SerializeField] private float tileSize = 1.0f;

    [Space(10)]
    [SerializeField] private SpriteRenderer filling;
    [Space(10)]
    [SerializeField] private TextMeshPro resourceText;
    [SerializeField] private TextMeshPro numberText;
    [SerializeField] private TextMeshPro hexCoordsText;

    [Space(10)]
    [SerializeField] private Animator animator;

    [Space(10)]
    [SerializeField] private int diceNumber;

    [Space(20)]
    [SerializeField] private Sprite iconGrain;
    [SerializeField] private Sprite iconMetal;
    [SerializeField] private Sprite iconLivestock;
    [SerializeField] private Sprite iconStone;
    [SerializeField] private Sprite iconWood;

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
    [Space(20)]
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
            return diceNumber;
        }
        set
        {
            diceNumber = value;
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

    public void SpawnResource(GameObject popupObject, Transform canvas)
    {
        // this method assumes the object is a specific prefab in our assets
        // one that has an image component, a rect transform and the image outline material

        string popupName;
        Sprite popupIcon;
        Vector2 destination;
        // temp solution
        RectTransform tradeUI = GameObject.FindWithTag("Trade UI").GetComponent<RectTransform>();
        Vector3 tradeUIpos = new Vector3(tradeUI.localPosition.x + (tradeUI.rect.width / 2), tradeUI.localPosition.y + tradeUI.rect.height);

        switch (tileResource)
        {
            case Resource.Grain:
                popupName = "Grain ";
                popupIcon = iconGrain;
                destination = new Vector2(tradeUIpos.x, tradeUIpos.y - 30);
                break;
            case Resource.Metal:
                popupName = "Metal ";
                popupIcon = iconMetal;
                destination = new Vector2(tradeUIpos.x, tradeUIpos.y - 75);
                break;
            case Resource.Livestock:
                popupName = "Livestock ";
                popupIcon = iconLivestock;
                destination = new Vector2(tradeUIpos.x, tradeUIpos.y - 120);
                break;
            case Resource.Stone:
                popupName = "Stone ";
                popupIcon = iconStone;
                destination = new Vector2(tradeUIpos.x, tradeUIpos.y - 165);
                break;
            case Resource.Wood:
                popupName = "Wood ";
                popupIcon = iconWood;
                destination = new Vector2(tradeUIpos.x, tradeUIpos.y - 210);
                break;
            case Resource.None:
                popupName = "None ";
                popupIcon = null;
                destination = new Vector2();
                break;
            default:
                popupName = "Default ";
                popupIcon = null;
                destination = new Vector2();
                break;
        }

        GameObject g = Instantiate(popupObject, canvas);
        if (popupIcon == null)
            return;
        g.name = popupName;
        g.GetComponent<Image>().sprite = popupIcon;
        // for some reason setting z=0 on the global position does not equal 0 in runtime, but localposition does
        // theres definitely some mathematical reason for this behaviour but rather than work it out im just doing this
        g.GetComponent<RectTransform>().localPosition = new Vector3(0, 0, 0);
        g.GetComponent<RectTransform>().position = new Vector3(transform.position.x, transform.position.y, g.GetComponent<RectTransform>().position.z);

        g.GetComponent<ResourcePopup>().destination = destination;

        // some magic numbers here, will need to change this later
        g.transform.localScale = new Vector3(.4f, .4f, .4f);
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
