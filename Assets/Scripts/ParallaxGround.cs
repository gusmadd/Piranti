using UnityEngine;

public class ParallaxGround : MonoBehaviour
{
    [SerializeField] private SpriteRenderer sourceGround;
    [SerializeField] private float scrollSpeed = 2f;
    [SerializeField] private float tileWidth = 20f;
    [SerializeField] private float tileHeight = 4f;
    [SerializeField] private int tileCount = 3;
    [SerializeField] private int sortingOrder = -1;
    [SerializeField] private Color tintA = new Color(0.553f, 0.513f, 0.513f, 1f);
    [SerializeField] private Color tintB = new Color(0.48f, 0.44f, 0.44f, 1f);

    private Transform[] tiles;
    private float currentSpeed;

    private void Awake()
    {
        currentSpeed = scrollSpeed;
    }

    private void Start()
    {
        if (sourceGround != null && sourceGround.sprite != null)
        {
            BuildTiles();
        }
    }

    private void BuildTiles()
    {
        foreach (Transform child in transform)
        {
            if (child.name.StartsWith("ParallaxTile"))
            {
                Destroy(child.gameObject);
            }
        }

        tiles = new Transform[tileCount];

        float spriteWidth = Mathf.Max(0.01f, sourceGround.sprite.bounds.size.x);
        float spriteHeight = Mathf.Max(0.01f, sourceGround.sprite.bounds.size.y);

        for (int i = 0; i < tileCount; i++)
        {
            GameObject tile = new GameObject("ParallaxTile_" + i);
            tile.transform.SetParent(transform, false);
            tile.transform.localPosition = new Vector3(i * tileWidth, 0f, 0f);
            tile.transform.localScale = new Vector3(
                tileWidth / spriteWidth,
                tileHeight / spriteHeight,
                1f
            );

            SpriteRenderer renderer = tile.AddComponent<SpriteRenderer>();
            renderer.sprite = sourceGround.sprite;
            renderer.color = i % 2 == 0 ? tintA : tintB;
            renderer.sortingOrder = sortingOrder;

            tiles[i] = tile.transform;
        }
    }

    private void Update()
    {
        if (tiles == null)
        {
            return;
        }

        float delta = currentSpeed * Time.deltaTime;
        float wrapDistance = tileWidth * tileCount;

        foreach (Transform tile in tiles)
        {
            if (tile == null)
            {
                continue;
            }

            tile.position += Vector3.left * delta;

            if (tile.position.x < -tileWidth * 1.5f)
            {
                tile.position += Vector3.right * wrapDistance;
            }
        }
    }

    // Permukaan ground (dalam koordinat dunia) tempat obstacle harus berdiri.
    public float GetSurfaceY()
    {
        if (sourceGround != null)
        {
            return sourceGround.bounds.max.y;
        }

        return transform.position.y + tileHeight * 0.5f;
    }

    // Dipanggil ObstacleSpawner agar kecepatan parallax naik bersama difficulty.
    public void SetSpeed(float speed)
    {
        currentSpeed = speed;
    }
}
