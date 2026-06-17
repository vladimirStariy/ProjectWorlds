using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class WorldPipeline
{
  private readonly List<IGeneratorStep> _steps = new();
  public float Progress { get; private set; }
  public string CurrentStepName { get; private set; } = "Ожидание...";

  public void AddStep(IGeneratorStep step) => _steps.Add(step);

  public IEnumerator BuildAsync(DefaultLandscapeSettings settings, Action<WorldContext> onComplete)
  {
    var ctx = new WorldContext
    {
      Width = settings.Width,
      Height = settings.Height,
      Seed = settings.Seed,
      Settings = settings
    };

    foreach (var step in _steps.OrderBy(s => s.Priority))
    {
      yield return step.Process(ctx);
    }

    int w = ctx.Width;
    int h = ctx.Height;
    ctx.HeightData = new float[w * h];
    ctx.ProvinceData = new int[w * h];

    for (int y = 0; y < h; y++)
    {
      for (int x = 0; x < w; x++)
      {
        int idx = y * w + x;
        float nh = ctx.HeightMap.GetValue(x, y);
        ctx.HeightData[idx] = nh;

        if (nh > settings.SeaLevel)
        {
          int pId = ctx.ProvinceMap.GetValue(x, y);
          ctx.ProvinceData[idx] = (pId != -1) ? pId : -2;
        }
        else
        {
          ctx.ProvinceData[idx] = -1;
        }
      }
      // Обновляем прогресс и даем кадру отрисоваться каждые 100 строк
      if (y % 100 == 0)
      {
        Progress = (float)y / h;
        yield return null;
      }
    }

    Progress = 1f;
    onComplete?.Invoke(ctx);
  }
}