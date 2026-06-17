using Unity.Collections;
using Unity.Jobs;
using UnityEngine;

public struct HeightConvertJob : IJobParallelFor
{
  [ReadOnly] public NativeArray<Color32> RawData;
  public NativeArray<float> OutputHeights;

  public void Execute(int index)
  {
    OutputHeights[index] = RawData[index].a / 255f;
  }
}