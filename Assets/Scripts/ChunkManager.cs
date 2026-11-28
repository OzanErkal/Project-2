using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChunkManager : MonoBehaviour
{
    [Header("Temel Ayarlar")]
    public Transform player;                  // PlayerArmature buraya sürüklenmeli
    public string chunksFolder = "MapChunks"; // Assets/Resources/MapChunks klasörü
    public string chunkPrefix = "Chunk_";     // Prefab ön eki (Örn: Chunk_0_0)
    public int chunkSize = 50;                // Her chunk'ın boyutu (50x50 metre)
    public int viewDistance = 1;              // 1 = 3x3 chunk, 2 = 5x5 chunk

    // Ekranda aktif olan chunk'lar
    private Dictionary<Vector2Int, GameObject> activeChunks = new Dictionary<Vector2Int, GameObject>();
    // Şu an asenkron yüklenmekte olan chunk'lar
    private HashSet<Vector2Int> loadingChunks = new HashSet<Vector2Int>();
    // Yapay zeka veya ışınlanma tahminiyle önceden yüklenmiş (korunan) chunk'lar
    private HashSet<Vector2Int> predictedChunks = new HashSet<Vector2Int>();

    private Vector2Int lastPlayerChunk = new Vector2Int(int.MaxValue, int.MaxValue);

    void Update()
    {
        if (player == null) return;

        Vector2Int currentChunk = GetChunkCoord(player.position);

        if (currentChunk != lastPlayerChunk)
        {
            lastPlayerChunk = currentChunk;
            UpdateChunks(currentChunk);
        }
    }

    public Vector2Int GetChunkCoord(Vector3 position)
    {
        int x = Mathf.FloorToInt(position.x / chunkSize);
        int z = Mathf.FloorToInt(position.z / chunkSize);
        return new Vector2Int(x, z);
    }

    void UpdateChunks(Vector2Int centerChunk)
    {
        HashSet<Vector2Int> neededChunks = new HashSet<Vector2Int>();

        // 1. Oyuncunun etrafındaki standart (Baseline) görünüm alanı
        for (int x = -viewDistance; x <= viewDistance; x++)
        {
            for (int z = -viewDistance; z <= viewDistance; z++)
            {
                Vector2Int coord = new Vector2Int(centerChunk.x + x, centerChunk.y + z);
                neededChunks.Add(coord);
                RequestChunkLoad(coord);
            }
        }

        // 2. Öngörülen (Predictive) chunk'ları da silinmemesi için listeye ekle
        foreach (var predCoord in predictedChunks)
        {
            neededChunks.Add(predCoord);
            RequestChunkLoad(predCoord);
        }

        // 3. İhtiyaç duyulmayan chunk'ları bellekten sil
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

    /// <summary>
    /// İleride yapay zeka veya ışınlanma sistemi bir hedef chunk tahmin ettiğinde
    /// bu metodu çağırarak chunk'ı önceden asenkron olarak yükleyebilir.
    /// </summary>
    public void PreloadChunk(Vector2Int coord)
    {
        if (predictedChunks.Add(coord))
        {
            RequestChunkLoad(coord);
        }
    }

    /// <summary>
    /// Eski tahminleri temizlemek için kullanılır.
    /// </summary>
    public void ClearPredictions()
    {
        predictedChunks.Clear();
        if (player != null)
        {
            UpdateChunks(GetChunkCoord(player.position));
        }
    }

    private void RequestChunkLoad(Vector2Int coord)
    {
        if (!activeChunks.ContainsKey(coord) && !loadingChunks.Contains(coord))
        {
            StartCoroutine(LoadChunkAsync(coord));
        }
    }

    IEnumerator LoadChunkAsync(Vector2Int coord)
    {
        loadingChunks.Add(coord);

        string path = string.IsNullOrEmpty(chunksFolder)
            ? $"{chunkPrefix}{coord.x}_{coord.y}"
            : $"{chunksFolder}/{chunkPrefix}{coord.x}_{coord.y}";

        ResourceRequest request = Resources.LoadAsync<GameObject>(path);
        yield return request;

        // Harita sınırları dışındaki (prefabı olmayan) koordinatlar sessizce atlanır
        if (request.asset != null && !activeChunks.ContainsKey(coord))
        {
            Vector3 spawnPos = new Vector3(coord.x * chunkSize, 0f, coord.y * chunkSize);
            GameObject chunkObj = Instantiate((GameObject)request.asset, spawnPos, Quaternion.identity, transform);
            chunkObj.name = $"{chunkPrefix}{coord.x}_{coord.y}";
            activeChunks.Add(coord, chunkObj);
        }

        loadingChunks.Remove(coord);
    }
}