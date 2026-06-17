using System;
using Unity.Collections;

public class WorldData : IDisposable
{
  public readonly int Width;
  public readonly int Height;

  public NativeArray<byte> TerrainTypes;
  public NativeArray<byte> Heights;
  public NativeArray<int> EntityIds;

  public WorldData(int width, int height)
  {
    Width = width;
    Height = height;
    int size = width * height;
    TerrainTypes = new NativeArray<byte>(size, Allocator.Persistent);
    Heights = new NativeArray<byte>(size, Allocator.Persistent);
    EntityIds = new NativeArray<int>(size, Allocator.Persistent);
  }

  public int GetIndex(int x, int y) => y * Width + x;

  public int GetEntityAt(int x, int y)
  {
    if (x < 0 || x >= Width || y < 0 || y >= Height) return -1;
    return EntityIds[y * Width + x];
  }

  public void SetEntityAt(int x, int y, int entityId)
  {
    if (x < 0 || x >= Width || y < 0 || y >= Height) return;
    EntityIds[y * Width + x] = entityId;
  }

  public void Dispose()
  {
    if (TerrainTypes.IsCreated) TerrainTypes.Dispose();
    if (Heights.IsCreated) Heights.Dispose();
    if (EntityIds.IsCreated) EntityIds.Dispose();
  }
}