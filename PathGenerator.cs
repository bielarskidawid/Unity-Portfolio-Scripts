using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class PathGenerator : MonoBehaviour
{
    [Header("Path Configuration")]
    public GameObject tilePrefab;
    public GameObject diamondPrefab;
    public GameObject[] powerUpPrefabs;

    public float tileSize = 1.0f;
    public float tileHeight = 0.5f;
    public int initialTilesCount = 8;
    [Range(0f, 1f)] public float diamondSpawnChance = 0.15f;

    [Header("Path Splits (Risk vs Reward)")]
    [Range(0f, 1f)] public float splitChance = 0.2f;
    public float narrowPathScale = 0.45f;

    [Header("Jump Pads")]
    public GameObject jumpPadPrefab;
    [Range(0f, 1f)] public float jumpPadChance = 0.05f;

    [Header("Spawning & Despawning")]
    public float tilePopSpeed = 12.0f;
    public int tilesAhead = 20;
    public int despawnDistance = 10;

    [Header("References")]
    public Transform ballTransform;

    private ObjectPool<GameObject> tilePool;
    private ObjectPool<GameObject> diamondPool;

    private List<GameObject> activeTiles = new List<GameObject>();
    private HashSet<GameObject> narrowTiles = new HashSet<GameObject>();
    private HashSet<GameObject> activeJumpPads = new HashSet<GameObject>();

    private Dictionary<GameObject, GameObject> activeDiamonds = new Dictionary<GameObject, GameObject>();
    private Dictionary<GameObject, GameObject> activePowerUps = new Dictionary<GameObject, GameObject>();

    private Vector3 currentSpawnPosition;
    private Vector3 currentDirection;
    private int tilesInCurrentSegment = 0;
    private int targetSegmentLength = 0;

    private int forcedNextSegmentLength = 0;
    private int segmentsSinceLastSplit = 0;

    private int tileCountSinceLastPowerUp = 0;
    private int lastScoredProgress = 0;

    void Start()
    {
        tilePool = new ObjectPool<GameObject>(
            createFunc: () => Instantiate(tilePrefab, transform),
            actionOnGet: (obj) => obj.SetActive(true),
            actionOnRelease: (obj) => obj.SetActive(false),
            actionOnDestroy: (obj) => Destroy(obj),
            collectionCheck: false,
            defaultCapacity: 50,
            maxSize: 150
        );

        diamondPool = new ObjectPool<GameObject>(
            createFunc: () => Instantiate(diamondPrefab, transform),
            actionOnGet: (obj) => obj.SetActive(true),
            actionOnRelease: (obj) => obj.SetActive(false),
            actionOnDestroy: (obj) => Destroy(obj),
            collectionCheck: false,
            defaultCapacity: 20,
            maxSize: 60
        );

        currentSpawnPosition = Vector3.zero;
        currentDirection = Vector3.forward;

        for (int i = 0; i < initialTilesCount; i++) SpawnTile(true);
        DetermineNextSegment();

        for (int i = 0; i < tilesAhead; i++) SpawnTile(false);

        if (ballTransform != null)
        {
            lastScoredProgress = Mathf.FloorToInt((ballTransform.position.x + ballTransform.position.z) / tileSize);
        }
    }

    void Update()
    {
        if (activeTiles.Count == 0 || ballTransform == null) return;

        // Score tracking based on forward progress
        int currentProgress = Mathf.FloorToInt((ballTransform.position.x + ballTransform.position.z) / tileSize);
        if (currentProgress > lastScoredProgress)
        {
            int scoreToAdd = currentProgress - lastScoredProgress;
            if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(scoreToAdd);
            lastScoredProgress = currentProgress;
        }

        bool isWidenerActive = PowerUpSystem.Instance != null && PowerUpSystem.Instance.IsPathWidenerActive;

        Vector3 normalScale = isWidenerActive ? new Vector3(2f, tileHeight, 2f) : new Vector3(1f, tileHeight, 1f);
        Vector3 riskScale = isWidenerActive ? new Vector3(1f, tileHeight, 1f) : new Vector3(narrowPathScale, tileHeight, narrowPathScale);

        // Tile pop-in animations & Path Widener logic
        foreach (var tile in activeTiles)
        {
            if (activeJumpPads.Contains(tile))
            {
                float jumpPadY = tile.transform.localScale.y;
                Vector3 jumpPadTargetScale = isWidenerActive ? new Vector3(2f, jumpPadY, 2f) : new Vector3(1f, jumpPadY, 1f);
                tile.transform.localScale = Vector3.Lerp(tile.transform.localScale, jumpPadTargetScale, Time.deltaTime * tilePopSpeed);
                continue;
            }

            Vector3 targetScale = narrowTiles.Contains(tile) ? riskScale : normalScale;
            tile.transform.localScale = Vector3.Lerp(tile.transform.localScale, targetScale, Time.deltaTime * tilePopSpeed);
        }

        float distanceAhead = (currentSpawnPosition.x + currentSpawnPosition.z) - (ballTransform.position.x + ballTransform.position.z);
        if (distanceAhead < (tilesAhead * tileSize))
        {
            SpawnTile(false);
        }

        GameObject oldestTile = activeTiles[0];
        float distanceBehind = (ballTransform.position.x - oldestTile.transform.position.x) +
                               (ballTransform.position.z - oldestTile.transform.position.z);

        if (distanceBehind > (despawnDistance * tileSize))
        {
            DespawnOldestTile();
        }
    }

    private void SpawnTile(bool isInitial)
    {
        GameObject tile = tilePool.Get();
        tile.transform.position = currentSpawnPosition;
        tile.transform.localScale = isInitial ? new Vector3(1f, tileHeight, 1f) : Vector3.zero;

        activeTiles.Add(tile);

        if (!isInitial)
        {
            tileCountSinceLastPowerUp++;

            // Power-Up Spawning Logic
            if (tileCountSinceLastPowerUp >= 120 && powerUpPrefabs != null && powerUpPrefabs.Length > 0)
            {
                tileCountSinceLastPowerUp = 0;
                GameObject puPrefab = powerUpPrefabs[Random.Range(0, powerUpPrefabs.Length)];
                float spawnY = (tileHeight / 1f);
                GameObject pu = Instantiate(puPrefab, currentSpawnPosition + new Vector3(0f, spawnY, 0f), puPrefab.transform.rotation);
                activePowerUps.Add(tile, pu);
            }
            // Diamond Spawning Logic
            else if (Random.value <= diamondSpawnChance)
            {
                GameObject diamond = diamondPool.Get();
                float spawnY = (tileHeight / 1f);
                diamond.transform.position = currentSpawnPosition + new Vector3(0f, spawnY, 0f);
                activeDiamonds.Add(tile, diamond);
            }

            tilesInCurrentSegment++;
            if (tilesInCurrentSegment >= targetSegmentLength)
            {
                // Jump Pad Spawning Logic
                if (jumpPadPrefab != null && Random.value <= jumpPadChance && activeTiles.Count > initialTilesCount + 10 && forcedNextSegmentLength == 0)
                {
                    Vector3 jumpPadPos = currentSpawnPosition + currentDirection * tileSize;
                    GameObject pad = Instantiate(jumpPadPrefab, jumpPadPos, jumpPadPrefab.transform.rotation, transform);
                    activeTiles.Add(pad);
                    activeJumpPads.Add(pad);

                    currentSpawnPosition += currentDirection * (3f * tileSize);
                    DetermineNextSegment();
                }
                else
                {
                    ChangePathDirection();
                    DetermineNextSegment();
                }
            }
        }

        currentSpawnPosition += currentDirection * tileSize;
    }

    private void DespawnOldestTile()
    {
        GameObject oldTile = activeTiles[0];
        activeTiles.RemoveAt(0);

        if (activeDiamonds.TryGetValue(oldTile, out GameObject diamond))
        {
            diamondPool.Release(diamond);
            activeDiamonds.Remove(oldTile);
        }

        if (activePowerUps.TryGetValue(oldTile, out GameObject powerUp))
        {
            if (powerUp != null) Destroy(powerUp);
            activePowerUps.Remove(oldTile);
        }

        if (activeJumpPads.Contains(oldTile))
        {
            activeJumpPads.Remove(oldTile);
            Destroy(oldTile);
        }
        else
        {
            narrowTiles.Remove(oldTile);
            tilePool.Release(oldTile);
        }
    }

    private void DetermineNextSegment()
    {
        tilesInCurrentSegment = 0;

        if (forcedNextSegmentLength > 0)
        {
            targetSegmentLength = forcedNextSegmentLength;
            forcedNextSegmentLength = 0;
        }
        else
        {
            targetSegmentLength = Random.Range(3, 8);
            segmentsSinceLastSplit++;

            if (segmentsSinceLastSplit >= 4 && activeTiles.Count > initialTilesCount + 10 && Random.value <= splitChance)
            {
                segmentsSinceLastSplit = 0;
                forcedNextSegmentLength = Random.Range(4, 7);
                SpawnSplitPath(targetSegmentLength, forcedNextSegmentLength);
            }
        }
    }

    private void ChangePathDirection()
    {
        if (currentDirection == Vector3.forward) currentDirection = Vector3.right;
        else currentDirection = Vector3.forward;
    }

    private void SpawnSplitPath(int lengthCurrentDir, int lengthNextDir)
    {
        Vector3 altDirection = (currentDirection == Vector3.forward) ? Vector3.right : Vector3.forward;
        Vector3 spawnPos = currentSpawnPosition;

        for (int i = 0; i < lengthNextDir; i++)
        {
            spawnPos += altDirection * tileSize;
            SpawnSpecialTile(spawnPos, true);
        }

        for (int i = 0; i < lengthCurrentDir - 1; i++)
        {
            spawnPos += currentDirection * tileSize;
            SpawnSpecialTile(spawnPos, true);
        }
    }

    private void SpawnSpecialTile(Vector3 pos, bool hasDiamond)
    {
        GameObject tile = tilePool.Get();
        tile.transform.position = pos;
        tile.transform.localScale = Vector3.zero;

        activeTiles.Add(tile);
        narrowTiles.Add(tile);

        if (hasDiamond)
        {
            GameObject diamond = diamondPool.Get();
            float spawnY = (tileHeight / 1f);
            diamond.transform.position = pos + new Vector3(0f, spawnY, 0f);
            activeDiamonds.Add(tile, diamond);
        }
    }
}