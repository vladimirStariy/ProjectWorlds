using System.Collections.Generic;
using UnityEngine;
using System.Collections;

public class ProvinceStep : IGeneratorStep
{
  public int Priority => 1;
  private int _targetCount;

  public ProvinceStep(int targetCount) => _targetCount = targetCount;

  public IEnumerator Process(WorldContext context)
  {
    while (context.HeightMap == null) yield return null;

    int w = context.Width;
    int h = context.Height;
    float seaLevel = context.Settings.SeaLevel;

    int[] provinceMap = new int[w * h];
    for (int i = 0; i < provinceMap.Length; i++) provinceMap[i] = -1;

    // 1. Поиск островов (Connected Components)
    bool[] visited = new bool[w * h];
    List<List<Vector2Int>> islands = new List<List<Vector2Int>>();

    for (int y = 0; y < h; y++)
    {
      for (int x = 0; x < w; x++)
      {
        int idx = y * w + x;
        if (!visited[idx] && context.HeightMap.GetValue(x, y) > seaLevel)
        {
          List<Vector2Int> island = new List<Vector2Int>();
          FloodFillFindIsland(context, x, y, visited, island, w, h, seaLevel);
          islands.Add(island);
        }
      }
    }
    yield return null;

    // 2. Генерация центров с улучшенным распределением
    List<SubPoint> centers = new List<SubPoint>();
    int currentId = 0;

    foreach (var island in islands)
    {
      // Увеличил множитель плотности, чтобы провинции были кучнее
      int islandProvinces = Mathf.Max(1, Mathf.RoundToInt((float)island.Count / (w * h) * _targetCount * 8));

      // На маленьких островах не плодим лишнего
      if (island.Count < 300) islandProvinces = 1;

      // Используем Poisson-like распределение для каждого острова
      float minDist = Mathf.Sqrt(island.Count / (float)islandProvinces) * 0.9f;

      for (int i = 0; i < island.Count && i < islandProvinces * 10 && centers.Count < currentId + islandProvinces; i++)
      {
        Vector2Int candidate = island[Random.Range(0, island.Count)];
        bool ok = true;
        for (int j = centers.Count - 1; j >= 0 && j >= currentId; j--)
        {
          if (Vector2.SqrMagnitude(candidate - centers[j].pos) < minDist * minDist)
          {
            ok = false;
            break;
          }
        }
        if (ok)
        {
          centers.Add(new SubPoint { id = centers.Count, pos = candidate, parentId = centers.Count });
          //context.ProvinceRegistry.AddProvince(new Province { Id = centers.Count - 1, Center = candidate });
        }
      }
      currentId = centers.Count;
    }

    // 3. Flood Fill с "весом" (чтобы формы были более округлыми)
    // Используем очередь с приоритетом dist, чтобы провинции росли равномерно
    PriorityQueue<ExpansionNode> queue = new PriorityQueue<ExpansionNode>();
    foreach (var c in centers)
    {
      Vector2Int ip = Vector2Int.RoundToInt(c.pos);
      queue.Enqueue(new ExpansionNode { pos = ip, provinceId = c.id, dist = 0 });
      provinceMap[ip.y * w + ip.x] = c.id;
    }

    Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
    int processed = 0;

    while (queue.Count > 0)
    {
      var current = queue.Dequeue();

      foreach (var dir in dirs)
      {
        Vector2Int next = current.pos + dir;
        if (next.x < 0 || next.x >= w || next.y < 0 || next.y >= h) continue;

        int nextIdx = next.y * w + next.x;
        if (provinceMap[nextIdx] == -1 && context.HeightMap.GetValue(next.x, next.y) > seaLevel)
        {
          provinceMap[nextIdx] = current.provinceId;
          // Добавляем небольшой рандом в dist, чтобы границы были живыми
          int cost = (dir.x != 0 && dir.y != 0) ? 14 : 10;
          queue.Enqueue(new ExpansionNode { pos = next, provinceId = current.provinceId, dist = current.dist + cost });
        }
      }

      if (processed++ % 15000 == 0) yield return null;
    }

    context.ProvinceMap = new BakedProvinceLayer(provinceMap, centers, w, h);
  }

  private void FloodFillFindIsland(WorldContext ctx, int startX, int startY, bool[] visited, List<Vector2Int> island, int w, int h, float seaLevel)
  {
    Stack<Vector2Int> stack = new Stack<Vector2Int>();
    stack.Push(new Vector2Int(startX, startY));
    visited[startY * w + startX] = true;
    while (stack.Count > 0)
    {
      Vector2Int p = stack.Pop();
      island.Add(p);
      if (island.Count > 1000000) break; // Защита от бесконечного цикла

      Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
      foreach (var d in dirs)
      {
        Vector2Int n = p + d;
        if (n.x >= 0 && n.x < w && n.y >= 0 && n.y < h && !visited[n.y * w + n.x] && ctx.HeightMap.GetValue(n.x, n.y) > seaLevel)
        {
          visited[n.y * w + n.x] = true;
          stack.Push(n);
        }
      }
    }
  }

  private struct ExpansionNode : System.IComparable<ExpansionNode>
  {
    public Vector2Int pos;
    public int provinceId;
    public int dist;
    public int CompareTo(ExpansionNode other) => dist.CompareTo(other.dist);
  }
}

// Простая реализация PriorityQueue, чтобы не тянуть лишние либы
public class PriorityQueue<T> where T : System.IComparable<T>
{
  private List<T> data = new List<T>();
  public int Count => data.Count;
  public void Enqueue(T item)
  {
    data.Add(item);
    int ci = data.Count - 1;
    while (ci > 0)
    {
      int pi = (ci - 1) / 2;
      if (data[ci].CompareTo(data[pi]) >= 0) break;
      T tmp = data[ci]; data[ci] = data[pi]; data[pi] = tmp;
      ci = pi;
    }
  }
  public T Dequeue()
  {
    int li = data.Count - 1;
    T frontItem = data[0];
    data[0] = data[li];
    data.RemoveAt(li);
    --li;
    int pi = 0;
    while (true)
    {
      int ci = pi * 2 + 1;
      if (ci > li) break;
      int rc = ci + 1;
      if (rc <= li && data[rc].CompareTo(data[ci]) < 0) ci = rc;
      if (data[pi].CompareTo(data[ci]) <= 0) break;
      T tmp = data[pi]; data[pi] = data[ci]; data[ci] = tmp;
      pi = ci;
    }
    return frontItem;
  }
}