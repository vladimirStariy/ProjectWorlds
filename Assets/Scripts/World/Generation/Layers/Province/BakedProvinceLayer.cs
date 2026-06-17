using System.Collections.Generic;
using UnityEngine;

public class BakedProvinceLayer : IMapLayer<int>
{
  private readonly int[] _data;
  private readonly List<SubPoint> _points;
  private readonly int _w, _h;

  public BakedProvinceLayer(int[] data, List<SubPoint> points, int w, int h)
  {
    _data = data;
    _points = points;
    _w = w; _h = h;
  }

  public int GetValue(int x, int y)
  {
    // 1. Сначала берем чистый ID без шума
    int originalIdx = y * _w + x;
    int originalId = _data[originalIdx];

    // 2. Считаем шум
    float nx = (Mathf.PerlinNoise(x * 0.04f, y * 0.04f) - 0.5f) * 6f;
    float ny = (Mathf.PerlinNoise(y * 0.04f, x * 0.04f) - 0.5f) * 6f;

    int tx = Mathf.Clamp(x + (int)nx, 0, _w - 1);
    int ty = Mathf.Clamp(y + (int)ny, 0, _h - 1);
    int noisyIdx = ty * _w + tx;
    int noisyId = _data[noisyIdx];

    // 3. ПРОВЕРКА: Если шум выкинул нас в воду (-1), возвращаем оригинал.
    // Это уберет черные точки на берегах.
    if (noisyId == -1) return originalId;

    return noisyId;
  }
}