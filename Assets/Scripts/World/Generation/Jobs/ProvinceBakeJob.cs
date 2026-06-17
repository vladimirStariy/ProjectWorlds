using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

[BurstCompile]
public struct ProvinceBakeJob : IJobParallelFor
{
  [ReadOnly] public int Width;
  [ReadOnly] public int Height;
  [ReadOnly] public float SeaLevel;

  [ReadOnly] public NativeArray<Vector2> PointPositions;
  [ReadOnly] public NativeArray<float> RawHeights;

  [WriteOnly] public NativeArray<int> ProvinceData;

  public void Execute(int i)
  {
    float h = RawHeights[i];
    if (h <= SeaLevel)
    {
      ProvinceData[i] = -1;
      return;
    }

    int x = i % Width;
    int y = i / Width;

    // Используем обычный Mathf.PerlinNoise (в Burst он работает)
    float nx = (Mathf.PerlinNoise(x * 0.02f, y * 0.02f) - 0.5f) * 25f;
    float ny = (Mathf.PerlinNoise(y * 0.02f, x * 0.02f) - 0.5f) * 25f;
    float dx = x + nx;
    float dy = y + ny;

    float minDist = float.MaxValue;
    int bestId = -1;

    // Честный перебор всех точек
    for (int p = 0; p < PointPositions.Length; p++)
    {
      Vector2 pPos = PointPositions[p];
      float distX = dx - pPos.x;
      float distY = dy - pPos.y;
      float dSq = distX * distX + distY * distY;

      if (dSq < minDist)
      {
        minDist = dSq;
        bestId = p;
      }
    }
    ProvinceData[i] = bestId;
  }
}