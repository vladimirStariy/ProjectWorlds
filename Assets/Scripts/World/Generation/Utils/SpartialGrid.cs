using System.Collections.Generic;
using UnityEngine;

public class SpatialGrid
{
  private int _cellSize;
  private Dictionary<Vector2Int, List<SeedInfo>> _cells = new();

  public SpatialGrid(int w, int h, int cellSize) => _cellSize = cellSize;

  public void AddSeed(int id, Vector2Int pos)
  {
    var key = new Vector2Int(pos.x / _cellSize, pos.y / _cellSize);
    if (!_cells.ContainsKey(key)) _cells[key] = new List<SeedInfo>();
    _cells[key].Add(new SeedInfo { Id = id, Pos = pos });
  }

  public int GetClosestId(int x, int y)
  {
    int cellX = x / _cellSize;
    int cellY = y / _cellSize;
    float minDist = float.MaxValue;
    int bestId = -1;

    for (int ix = -1; ix <= 1; ix++)
    {
      for (int iy = -1; iy <= 1; iy++)
      {
        var key = new Vector2Int(cellX + ix, cellY + iy);
        if (_cells.TryGetValue(key, out var seeds))
        {
          foreach (var s in seeds)
          {
            float d = (x - s.Pos.x) * (x - s.Pos.x) + (y - s.Pos.y) * (y - s.Pos.y);
            if (d < minDist) { minDist = d; bestId = s.Id; }
          }
        }
      }
    }
    return bestId;
  }

  struct SeedInfo { public int Id; public Vector2Int Pos; }
}