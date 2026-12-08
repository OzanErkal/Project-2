using UnityEngine;
using UnityEditor;
using System.IO;

public class TerrainChunkExporter : EditorWindow
{
    private int chunkSize = 50;
    private string outputFolder = "Assets/Resources/MapChunks";
    private string chunkPrefix = "Chunk_";

    [MenuItem("Tools/Terrain Chunk Exporter")]
    public static void ShowWindow()
    {
        GetWindow<TerrainChunkExporter>("Chunk Exporter");
    }

    void OnGUI()
    {
        GUILayout.Label("15x15 Terrain Chunk Dışa Aktarıcı", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        chunkSize = EditorGUILayout.IntField("Chunk Boyutu (m)", chunkSize);
        chunkPrefix = EditorGUILayout.TextField("Prefab Ön Eki", chunkPrefix);
        outputFolder = EditorGUILayout.TextField("Kayıt Klasörü", outputFolder);

        EditorGUILayout.Space();

        if (GUILayout.Button("Sahnedeki Tüm Terrain'leri Prefab Yap", GUILayout.Height(40)))
        {
            ExportAllTerrains();
        }
    }

    void ExportAllTerrains()
    {
        Terrain[] terrains = FindObjectsOfType<Terrain>();
        if (terrains.Length == 0)
        {
            EditorUtility.DisplayDialog("Hata", "Sahnede hiç Terrain bulunamadı!", "Tamam");
            return;
        }

        // Hedef klasör yoksa oluştur
        if (!Directory.Exists(outputFolder))
        {
            Directory.CreateDirectory(outputFolder);
            AssetDatabase.Refresh();
        }

        int count = 0;
        try
        {
            for (int i = 0; i < terrains.Length; i++)
            {
                Terrain t = terrains[i];
                Vector3 pos = t.transform.position;

                // Konuma göre ızgara koordinatını hesapla
                int gridX = Mathf.RoundToInt(pos.x / chunkSize);
                int gridZ = Mathf.RoundToInt(pos.z / chunkSize);
                string chunkName = $"{chunkPrefix}{gridX}_{gridZ}";

                // İlerleme çubuğu göster
                EditorUtility.DisplayProgressBar("Chunk'lar Dışa Aktarılıyor", $"{chunkName} kaydediliyor... ({i + 1}/{terrains.Length})", (float)i / terrains.Length);

                // Sahnedeki orijinal Terrain'in adını da düzenli tut
                t.gameObject.name = chunkName;

                // Orijinal sahneyi bozmamak için geçici kopya oluştur ve pozisyonunu sıfırla
                GameObject tempCopy = Instantiate(t.gameObject);
                tempCopy.name = chunkName;
                tempCopy.transform.position = Vector3.zero;

                string prefabPath = $"{outputFolder}/{chunkName}.prefab";
                PrefabUtility.SaveAsPrefabAsset(tempCopy, prefabPath);

                DestroyImmediate(tempCopy);
                count++;
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        EditorUtility.DisplayDialog("Tamamlandı", $"{count} adet chunk başarıyla '{outputFolder}' klasörüne kaydedildi!", "Harika");
    }
}