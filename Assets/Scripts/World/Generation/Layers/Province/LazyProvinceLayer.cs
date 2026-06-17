using System.Collections.Generic;
using UnityEngine;

public class ProvinceMapLayer : IMapLayer<int>
{
  private readonly List<SubPoint> _subPoints;
  private readonly List<int>[,] _grid;
  private readonly int _gridRes = 128; // Оптимально для быстрого поиска
  private readonly int _w, _h;

  public ProvinceMapLayer(List<SubPoint> points, int w, int h)
  {
    _subPoints = points;
    _w = w; _h = h;
    _grid = new List<int>[_gridRes, _gridRes];

    for (int i = 0; i < _subPoints.Count; i++)
    {
      int gx = Mathf.Clamp((int)(_subPoints[i].pos.x * _gridRes / _w), 0, _gridRes - 1);
      int gy = Mathf.Clamp((int)(_subPoints[i].pos.y * _gridRes / _h), 0, _gridRes - 1);
      if (_grid[gx, gy] == null) _grid[gx, gy] = new List<int>();
      _grid[gx, gy].Add(i);
    }
  }

  public int GetValue(int x, int y)
  {
    float nx = (Mathf.PerlinNoise(x * 0.02f, y * 0.02f) - 0.5f) * 25f;
    float ny = (Mathf.PerlinNoise(y * 0.02f, x * 0.02f) - 0.5f) * 25f;
    float dx = x + nx;
    float dy = y + ny;

    int gx = Mathf.Clamp((int)(dx * _gridRes / _w), 0, _gridRes - 1);
    int gy = Mathf.Clamp((int)(dy * _gridRes / _h), 0, _gridRes - 1);

    float minDist = float.MaxValue;
    int bestId = -1;

    // Ищем кольцами: если нашли хоть одну точку в малом радиусе,
    // то нет смысла проверять ячейки на другом конце карты.
    for (int r = 0; r <= 15; r++)
    {
      bool foundAnyInRing = false;

      for (int ix = -r; ix <= r; ix++)
      {
        for (int iy = -r; iy <= r; iy++)
        {
          // Оптимизация: проверяем только внешнюю кромку кольца
          if (r > 0 && Mathf.Abs(ix) < r && Mathf.Abs(iy) < r) continue;

          int cx = gx + ix;
          int cy = gy + iy;

          if (cx < 0 || cx >= _gridRes || cy < 0 || cy >= _gridRes) continue;

          var cell = _grid[cx, cy];
          if (cell == null) continue;

          foundAnyInRing = true;
          foreach (int idx in cell)
          {
            float dist = (dx - _subPoints[idx].pos.x) * (dx - _subPoints[idx].pos.x) +
                         (dy - _subPoints[idx].pos.y) * (dy - _subPoints[idx].pos.y);
            if (dist < minDist)
            {
              minDist = dist;
              bestId = _subPoints[idx].id;
            }
          }
        }
      }
      // Если в этом кольце нашли точки — выходим из поиска
      if (foundAnyInRing && bestId != -1) break;
    }

    if (bestId == -1) return GetFallbackNearest(dx, dy);
    return bestId;
  }

  private int GetFallbackNearest(float dx, float dy)
  {
    float dMin = float.MaxValue;
    int id = -1;
    for (int i = 0; i < _subPoints.Count; i++)
    {
      float d = (dx - _subPoints[i].pos.x) * (dx - _subPoints[i].pos.x) +
               (dy - _subPoints[i].pos.y) * (dy - _subPoints[i].pos.y);
      if (d < dMin) { dMin = d; id = _subPoints[i].id; }
    }
    return id;
  }
}