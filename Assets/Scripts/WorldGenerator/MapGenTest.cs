using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class TectonicWorldMap : MonoBehaviour
{
    public RawImage displayImage;
    public int width = 512;
    public int height = 512;

    [Header("Тектоника (Твоя основа)")]
    public int regionCount = 25;       
    public int subPointsPerRegion = 25; 
    public float minRegionRadius = 40f; 

    [Header("Параметры Планеты")]
    [Range(0.1f, 0.9f)] public float seaLevel = 0.55f; 
    [Range(1f, 8f)] public float landMassSize = 3.5f;  
    [Range(0f, 1f)] public float plateAlpha = 0.2f;    

    [Header("Настройки Островов")]
    [Range(0f, 1f)] public float islandThreshold = 0.82f; // Чем выше, тем меньше островов
    [Range(0f, 0.5f)] public float islandPower = 0.25f;    // Размер/высота островов

    public Color oceanColor = new Color(0.1f, 0.2f, 0.4f);
    public Color landColor = new Color(0.3f, 0.55f, 0.25f);

    void Start() => GenerateMap();

    public void GenerateMap()
    {
        Texture2D texture = new Texture2D(width, height);
        texture.filterMode = FilterMode.Point;

        // 1. Генерируем центры регионов (Твой оригинал)
        Vector2[] regions = GenerateUniformPoints(regionCount, minRegionRadius);
        Color[] regionColors = new Color[regions.Length];
        for (int i = 0; i < regions.Length; i++)
            regionColors[i] = Color.HSVToRGB((float)i / regions.Length, 0.4f, 0.7f);

        // 2. Генерируем саб-точки (Фрактальный шум + Слой островов)
        List<SubPoint> allSubPoints = new List<SubPoint>();
        float seedX = Random.Range(0f, 1000f);
        float seedY = Random.Range(0f, 1000f);

        for (int i = 0; i < regions.Length; i++)
        {
            int count = 0;
            while (count < subPointsPerRegion)
            {
                Vector2 pos = new Vector2(Random.Range(0, width), Random.Range(0, height));
                if (GetClosestIdx(pos, regions) == i)
                {
                    float nx = pos.x / (float)width;
                    float ny = pos.y / (float)height;

                    // Слой 1: Континенты (крупный шум)
                    float baseNoise = Mathf.PerlinNoise(nx * landMassSize + seedX, ny * landMassSize + seedY);
                    // Слой 2: Детали берега (средний шум)
                    float detailNoise = Mathf.PerlinNoise(nx * landMassSize * 3f + seedX, ny * landMassSize * 3f + seedY);
                    // Слой 3: Острова (очень мелкий шум)
                    float islandNoise = Mathf.PerlinNoise(nx * landMassSize * 12f + seedX, ny * landMassSize * 12f + seedY);
                    
                    // Смешивание основных материков
                    float finalElevation = (baseNoise * 0.75f) + (detailNoise * 0.25f);
                    
                    // ДОБАВЛЕНИЕ ОСТРОВОВ:
                    // Если мелкий шум превышает порог, он "выталкивает" саб-точку над водой
                    if (islandNoise > islandThreshold)
                    {
                        finalElevation += islandPower;
                    }
                    
                    // Квадратная маска: гарантирует глубокий океан у краев
                    float edgeMask = Mathf.Min(Mathf.Min(nx, 1-nx), Mathf.Min(ny, 1-ny)) * 10f;
                    finalElevation *= Mathf.Clamp01(edgeMask);

                    allSubPoints.Add(new SubPoint { 
                        pos = pos, 
                        parentId = i, 
                        elevation = finalElevation 
                    });
                    count++;
                }
            }
        }

        // 3. ОТРИСОВКА
        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 p = new Vector2(x, y);
                int closestSubIdx = GetClosestSubIndex(p, allSubPoints);
                SubPoint sp = allSubPoints[closestSubIdx];
                
                bool isLand = sp.elevation > seaLevel;
                Color baseCol = isLand ? landColor : oceanColor;

                pixels[y * width + x] = Color.Lerp(baseCol, regionColors[sp.parentId], plateAlpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();
        displayImage.texture = texture;
    }

    // --- ТВОИ ОРИГИНАЛЬНЫЕ МЕТОДЫ ПОИСКА ---
    int GetClosestSubIndex(Vector2 pos, List<SubPoint> subs) {
        float minDist = float.MaxValue; int index = 0;
        for (int i = 0; i < subs.Count; i++) {
            float d = (pos.x - subs[i].pos.x) * (pos.x - subs[i].pos.x) + (pos.y - subs[i].pos.y) * (pos.y - subs[i].pos.y);
            if (d < minDist) { minDist = d; index = i; }
        }
        return index;
    }
    Vector2[] GenerateUniformPoints(int count, float minDist) {
        List<Vector2> pts = new List<Vector2>(); int att = 0;
        while (pts.Count < count && att < 2000) {
            Vector2 p = new Vector2(Random.Range(50, width-50), Random.Range(50, height-50));
            bool ok = true; foreach (var e in pts) if (Vector2.Distance(p, e) < minDist) ok = false;
            if (ok) pts.Add(p); att++;
        }
        return pts.ToArray();
    }
    int GetClosestIdx(Vector2 pos, Vector2[] pts) {
        float m = float.MaxValue; int id = 0;
        for (int i = 0; i < pts.Length; i++) { float d = (pos - pts[i]).sqrMagnitude; if (d < m) { m = d; id = i; } }
        return id;
    }
    struct SubPoint { public Vector2 pos; public int parentId; public float elevation; }
}