using UnityEngine;
using System.Collections;

public class TerrainDisplayStep : IGeneratorStep
{
  public int Priority => 100;
  private Terrain _terrain;
  private float _heightMultiplier;

  public TerrainDisplayStep(Terrain terrain, float heightMultiplier = 50f)
  {
    _terrain = terrain;
    _heightMultiplier = heightMultiplier;
  }

  public IEnumerator Process(WorldContext context)
  {
    // context.HeightData теперь строго float[]
    if (_terrain == null || context.HeightData == null) yield break;

    TerrainData data = _terrain.terrainData;
    int res = data.heightmapResolution;
    int w = context.Width;
    int h = context.Height;

    float[,] heights = new float[res, res];
    float[] rawData = (float[])context.HeightData; // Кастуем к float[]

    for (int y = 0; y < res; y++)
    {
      for (int x = 0; x < res; x++)
      {
        // 1. ВМЕСТО GetBlurredHeight ИСПОЛЬЗУЕМ МАТЕМАТИЧЕСКИ ПЛАВНУЮ ВЫБОРКУ
        float sampleH = GetBilinearFilteredHeight(rawData, x, y, res, w, h);

        // 2. ЛОГИКА ВЫСОТЫ (Red Blob: возведение в степень для формы гор)
        // Отрезаем всё, что ниже уровня моря, и нормализуем остальное
        if (sampleH > context.Settings.SeaLevel)
        {
          float normalizedH = (sampleH - context.Settings.SeaLevel) / (1.0f - context.Settings.SeaLevel);
          // Pow(h, 2.0) делает равнины плоскими, а пики — острыми. 
          heights[y, x] = Mathf.Pow(Mathf.Clamp01(normalizedH), 2.0f);
        }
        else
        {
          heights[y, x] = 0f; // Вода в ноль
        }
      }

      if (y % 100 == 0) yield return null;
    }

    data.SetHeights(0, 0, heights);
    data.size = new Vector3(w, _heightMultiplier, h);

    // Цвета обсудим потом, сейчас чиним геометрию
    // yield return ApplyVisuals(context, data); 
  }

  // ТА САМАЯ МАГИЯ ПЛАВНОСТИ
  private float GetBilinearFilteredHeight(float[] data, int x, int y, int res, int w, int h)
  {
    // Вычисляем "плавающую" позицию на исходной карте
    float mapX = (float)x / (res - 1) * (w - 1);
    float mapY = (float)y / (res - 1) * (h - 1);

    // Находим 4 ближайших индекса пикселей
    int x0 = Mathf.FloorToInt(mapX);
    int x1 = Mathf.Min(x0 + 1, w - 1);
    int y0 = Mathf.FloorToInt(mapY);
    int y1 = Mathf.Min(y0 + 1, h - 1);

    // Дробная часть для смешивания
    float tx = mapX - x0;
    float ty = mapY - y0;

    // Берем 4 значения высоты
    float h00 = data[y0 * w + x0];
    float h10 = data[y0 * w + x1];
    float h01 = data[y1 * w + x0];
    float h11 = data[y1 * w + x1];

    // Билинейный лерп (сначала по X, потом результат по Y)
    float top = Mathf.Lerp(h00, h10, tx);
    float bottom = Mathf.Lerp(h01, h11, tx);

    return Mathf.Lerp(top, bottom, ty);
  }
}