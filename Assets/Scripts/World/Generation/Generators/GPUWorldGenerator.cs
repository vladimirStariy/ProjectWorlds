using System.Threading.Tasks;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

public class GPUWorldGenerator
{
  private int Width, Height, Seed, RegionCount, SubPointsPerRegion;
  private float SeaLevel, LandMassSize;
  private ComputeShader MapCompute;

  private ComputeBuffer subBuffer, gridBuffer, gridCountBuffer, centerBuffer, vectorBuffer, idBuffer;
  private RenderTexture rt;
  private const int GRID_RES = 32;

  public GPUWorldGenerator(int width, int height, float seaLevel, float landMassSize, int regionCount, int subPointsPerRegion, ComputeShader computeShader, int seed)
  {
    Width = width; Height = height; Seed = seed;
    MapCompute = computeShader;
    RegionCount = regionCount; SubPointsPerRegion = subPointsPerRegion;
    SeaLevel = seaLevel; LandMassSize = landMassSize;
  }

  public void GenerateMapOnGPU()
  {
    int totalPoints = RegionCount * SubPointsPerRegion;
    int seedCount = RegionCount * 6;
    InitializeResources(totalPoints, seedCount);

    // --- Подготовка данных (как в прошлом шаге) ---
    Random.InitState(Seed);
    Vector2[] centers = new Vector2[seedCount];
    int[] finalPlateIds = new int[seedCount];
    Vector2[] masterVectors = new Vector2[RegionCount];
    for (int i = 0; i < RegionCount; i++) masterVectors[i] = Random.insideUnitCircle.normalized;
    for (int i = 0; i < seedCount; i++)
    {
      centers[i] = new Vector2(Random.value, Random.value);
      finalPlateIds[i] = i % RegionCount;
    }

    centerBuffer.SetData(centers);
    idBuffer.SetData(finalPlateIds);
    Vector2[] plateVectors = new Vector2[seedCount];
    for (int i = 0; i < seedCount; i++) plateVectors[i] = masterVectors[finalPlateIds[i]];
    vectorBuffer.SetData(plateVectors);

    SubPoint[] subPointsArray = new SubPoint[totalPoints];
    for (int i = 0; i < totalPoints; i++)
      subPointsArray[i] = new SubPoint { pos = new Vector2(Random.value, Random.value) };
    subBuffer.SetData(subPointsArray);

    // --- Настройка шейдера ---
    MapCompute.SetInt("_Width", Width);
    MapCompute.SetInt("_Height", Height);
    MapCompute.SetInt("_GridRes", GRID_RES);
    MapCompute.SetInt("_SubPointCount", totalPoints);
    MapCompute.SetInt("_RegionCount", seedCount);
    MapCompute.SetVector("_Seed", new Vector2(Seed % 1000, Seed / 123.45f));
    MapCompute.SetFloat("_SeaLevel", SeaLevel);
    MapCompute.SetFloat("_LandMassSize", LandMassSize);

    RunKernels(totalPoints);
  }

  private void RunKernels(int totalPoints)
  {
    // Последовательный запуск ядер (как в вашем коде)
    int kClear = MapCompute.FindKernel("ClearGrid");
    MapCompute.SetBuffer(kClear, "_GridCountBuffer", gridCountBuffer);
    MapCompute.Dispatch(kClear, (GRID_RES * GRID_RES + 63) / 64, 1, 1);

    int kGen = MapCompute.FindKernel("GenerateSubPoints");
    MapCompute.SetBuffer(kGen, "_SubPoints", subBuffer);
    MapCompute.SetBuffer(kGen, "_RegionCenters", centerBuffer);
    MapCompute.SetBuffer(kGen, "_FinalPlateIds", idBuffer);
    MapCompute.SetBuffer(kGen, "_PlateVectors", vectorBuffer);
    MapCompute.Dispatch(kGen, (totalPoints + 63) / 64, 1, 1);

    int kGrid = MapCompute.FindKernel("BuildGrid");
    MapCompute.SetBuffer(kGrid, "_SubPoints", subBuffer);
    MapCompute.SetBuffer(kGrid, "_GridBuffer", gridBuffer);
    MapCompute.SetBuffer(kGrid, "_GridCountBuffer", gridCountBuffer);
    MapCompute.Dispatch(kGrid, (totalPoints + 63) / 64, 1, 1);

    int kRender = MapCompute.FindKernel("RenderMap");
    MapCompute.SetTexture(kRender, "Result", rt);
    MapCompute.SetBuffer(kRender, "_SubPoints", subBuffer);
    MapCompute.SetBuffer(kRender, "_GridBuffer", gridBuffer);
    MapCompute.SetBuffer(kRender, "_GridCountBuffer", gridCountBuffer);
    MapCompute.Dispatch(kRender, Mathf.CeilToInt(Width / 8f), Mathf.CeilToInt(Height / 8f), 1);
  }

  // АСИНХРОННОЕ СКАЧИВАНИЕ: Самый важный метод
  public void DownloadHeightMapAsync(System.Action<float[]> callback)
  {
    AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32, async (request) =>
    {
      if (request.hasError)
      {
        Debug.LogError("GPU Readback error!");
        return;
      }

      // 1. Получаем временные данные
      var nativeData = request.GetData<Color32>();

      // 2. КОПИРУЕМ данные в обычный массив в основном потоке.
      // Это происходит очень быстро, так как это просто копирование байтов.
      // Теперь у нас есть своя копия данных, которую Unity не удалит.
      Color32[] managedData = nativeData.ToArray();

      float[] heights = new float[Width * Height];

      // 3. Теперь безопасно уходим в Task.Run
      await Task.Run(() =>
      {
        for (int i = 0; i < managedData.Length; i++)
        {
          // Используем нашу копию managedData
          heights[i] = managedData[i].a / 255f;
        }
      });

      callback?.Invoke(heights);
    });
  }

  private void InitializeResources(int totalPoints, int seedCount)
  {
    if (rt == null)
    {
      // ARGB32 гарантирует наличие 8 бит на канал, включая альфу
      rt = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32)
      {
        enableRandomWrite = true,
        filterMode = FilterMode.Point,
        useMipMap = false
      };
      rt.Create();
    }
    if (subBuffer == null)
    {
      subBuffer = new ComputeBuffer(totalPoints, 24);
      gridBuffer = new ComputeBuffer(GRID_RES * GRID_RES * 64, 4);
      gridCountBuffer = new ComputeBuffer(GRID_RES * GRID_RES, 4);
      centerBuffer = new ComputeBuffer(seedCount, 8);
      vectorBuffer = new ComputeBuffer(seedCount, 8);
      idBuffer = new ComputeBuffer(seedCount, 4);
    }
  }

  public void Release()
  {
    subBuffer?.Release(); gridBuffer?.Release(); gridCountBuffer?.Release();
    centerBuffer?.Release(); vectorBuffer?.Release(); idBuffer?.Release();
    if (rt != null) rt.Release();
  }
}