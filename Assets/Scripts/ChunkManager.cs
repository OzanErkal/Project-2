using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChunkManager : MonoBehaviour
{
    [Header("Ayarlar")]
    public Transform player;              // PlayerArmature buraya sürüklenmeli
    public string[] chunkPrefabNames = { "Chunk_Base" }; // Resources içindeki prefab adları
    public int chunkSize = 50;            // Her chunk'ın boyutu (50x50 metre)
    public int viewDistance = 1;          // 1 = 3x3 chunk, 2 = 5x5 chunk
    public bool enableRandomRotation = true; // 0, 90, 180, 270 derece döndürme

    private Dictionary<Vector2Int, GameObject> activeChunks = new Dictionary<Vector2Int, GameObject>();
    private HashSet<Vector2Int> loadingChunks = new HashSet<Vector2Int>();

    private Vector2Int lastPlayerChunk = new Vector2Int(int.MaxValue, int.MaxValue);

    void Update()
    {
        if (player == null || chunkPrefabNames == null || chunkPrefabNames.Length == 0) return;

        Vector2Int currentChunk = GetChunkCoord(player.position);

        if (currentChunk != lastPlayerChunk)
        {
            lastPlayerChunk = currentChunk;
            UpdateChunks(currentChunk);
        }
    }

    Vector2Int GetChunkCoord(Vector3 position)
    {
        int x = Mathf.FloorToInt(position.x / chunkSize);
        int z = Mathf.FloorToInt(position.z / chunkSize);
        return new Vector2Int(x, z);
    }

    // Koordinata göre sabit (deterministik) bir sayı üretir
    int GetDeterministicHash(Vector2Int coord)
    {
        unchecked
        {
            int hash = coord.x * 73856093 ^ coord.y * 19349663;
            return Mathf.Abs(hash);
        }
    }

    void UpdateChunks(Vector2Int centerChunk)
    {
        HashSet<Vector2Int> neededChunks = new HashSet<Vector2Int>();

        for (int x = -viewDistance; x <= viewDistance; x++)
        {
            for (int z = -viewDistance; z <= viewDistance; z++)
            {
                Vector2Int coord = new Vector2Int(centerChunk.x + x, centerChunk.y + z);
                neededChunks.Add(coord);

                if (!activeChunks.ContainsKey(coord) && !loadingChunks.Contains(coord))
                {
                    StartCoroutine(LoadChunkAsync(coord));
                }
            }
        }

        List<Vector2Int> chunksToRemove = new List<Vector2Int>();
        foreach (var kvp in activeChunks)
        {
            if (!neededChunks.Contains(kvp.Key))
            {
                Destroy(kvp.Value);
                chunksToRemove.Add(kvp.Key);
            }
        }

        foreach (var coord in chunksToRemove)
        {
            activeChunks.Remove(coord);
        }
    }

    IEnumerator LoadChunkAsync(Vector2Int coord)
    {
        loadingChunks.Add(coord);

        int hash = GetDeterministicHash(coord);

        // Havuzdan koordinata özel prefab seçimi
        string selectedPrefab = chunkPrefabNames[hash % chunkPrefabNames.Length];

        // Koordinata özel 0, 90, 180 veya 270 derece dönüş açısı
        Quaternion rotation = Quaternion.identity;
        if (enableRandomRotation)
        {
            float yAngle = ((hash / 7) % 4) * 90f;
            rotation = Quaternion.Euler(0f, yAngle, 0f);
        }

        ResourceRequest request = Resources.LoadAsync<GameObject>(selectedPrefab);
        yield return request;

        if (request.asset != null)
        {
            Vector3 spawnPos = new Vector3(coord.x * chunkSize, 0, coord.y * chunkSize);
            GameObject chunkObj = Instantiate((GameObject)request.asset, spawnPos, rotation, transform);
            chunkObj.name = $"Chunk_{coord.x}_{coord.y}_{selectedPrefab}";
            activeChunks.Add(coord, chunkObj);
        }

        loadingChunks.Remove(coord);
    }
}