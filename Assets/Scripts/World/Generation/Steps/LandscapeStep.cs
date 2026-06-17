using System.Collections;
using UnityEngine;

public class LandscapeStep : IGeneratorStep
{
  public int Priority => 0;
  private bool _isDone = false;

  private readonly DefaultLandscapeSettings _settings;

  public LandscapeStep(DefaultLandscapeSettings settings)
  {
    _settings = settings;
  }

  public IEnumerator Process(WorldContext context)
  {
    var gpuGen = new GPUWorldGenerator(
        context.Width, context.Height,
        _settings.SeaLevel, _settings.LandMassSize,
        _settings.RegionCount, _settings.SubPointsPerRegion,
        _settings.shader, context.Seed
    );

    gpuGen.GenerateMapOnGPU();

    bool isDone = false;
    gpuGen.DownloadHeightMapAsync((heightArray) =>
    {
      context.HeightData = heightArray;
      context.HeightMap = new FastHeightMapLayer(heightArray, context.Width);
      isDone = true;
    });

    // Ждем, пока GPU скачает данные, не блокируя основной поток
    while (!isDone)
    {
      yield return null;
    }

    gpuGen.Release();
    Debug.Log("LandscapeStep завершен.");
  }
}