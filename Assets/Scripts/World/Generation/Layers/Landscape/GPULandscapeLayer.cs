using System.Collections.Generic;
using UnityEngine;


public class GPULandscapeLayer : IMapLayer<float>
{
  private readonly SubPoint[] _points;
  private readonly List<int>[,] _grid;
  private readonly int _gridRes;
  private readonly int _w, _h;

  public GPULandscapeLayer(SubPoint[] points, int w, int h, int gridRes)
  {
    _points = points; _w = w; _h = h; _gridRes = gridRes;
    _grid = new List<int>[gridRes, gridRes];

    for (int i = 0; i < _points.Length; i++)
    {
      int gx = Mathf.Clamp((int)(_points[i].pos.x * _gridRes), 0, _gridRes - 1);
      int gy = Mathf.Clamp((int)(_points[i].pos.y * _gridRes), 0, _gridRes - 1);
      if (_grid[gx, gy] == null) _grid[gx, gy] = new List<int>();
      _grid[gx, gy].Add(i);
    }
  }

  public float GetValue(int x, int y)
  {
    float u = (float)x / _w;
    float v = (float)y / _h;
    int gx = Mathf.Clamp((int)(u * _gridRes), 0, _gridRes - 1);
    int gy = Mathf.Clamp((int)(v * _gridRes), 0, _gridRes - 1);

    float minDist = float.MaxValue;
    float height = 0;

    for (int ix = -1; ix <= 1; ix++)
    {
      for (int iy = -1; iy <= 1; iy++)
      {
        int nx = gx + ix; int ny = gy + iy;
        if (nx < 0 || nx >= _gridRes || ny < 0 || ny >= _gridRes) continue;
        var cell = _grid[nx, ny];
        if (cell == null) continue;

        foreach (int idx in cell)
        {
          float d = Vector2.SqrMagnitude(new Vector2(u, v) - _points[idx].pos);
          if (d < minDist) { minDist = d; height = _points[idx].elevation; }
        }
      }
    }
    return height;
  }
}