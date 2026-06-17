using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class WorldManager : MonoBehaviour
{
  public DefaultLandscapeSettings settings;
  public RawImage display;
  public Slider loadBar;
  public TMP_Text loadText;
  public Terrain targetTerrain;
  private WorldContext _world = new WorldContext();
  private Color32[] _cachedPalette;

  void Start()
  {
    _world.Settings = settings;
    PrepareColors(8192);

    var pipe = new WorldPipeline();
    pipe.AddStep(new LandscapeStep(settings));
    pipe.AddStep(new ProvinceStep(3000));

    // ДОБАВЛЯЕМ ШАГ ТЕРРЕЙНА
    pipe.AddStep(new TerrainDisplayStep(targetTerrain));

    StartCoroutine(pipe.BuildAsync(settings, OnComplete));
  }

  IEnumerator UpdateUI(WorldPipeline p)
  {
    while (p.Progress < 1f)
    {
      if (loadBar != null) loadBar.value = p.Progress;
      if (loadText != null) loadText.text = $"Генерация: {(p.Progress * 100):0}%";
      yield return null;
    }
    if (loadBar != null) loadBar.gameObject.SetActive(false);
  }

  void OnComplete(WorldContext ctx)
  {
    _world = ctx;
    display.texture = Render(ctx);
    display.texture.filterMode = FilterMode.Point;
  }

  private void PrepareColors(int count)
  {
    _cachedPalette = new Color32[count];
    Random.InitState(42);
    for (int i = 0; i < count; i++)
      _cachedPalette[i] = Color.HSVToRGB(Random.value, 0.8f, 0.9f);
  }

  Texture2D Render(WorldContext ctx)
  {
    int w = ctx.Width;
    int h = ctx.Height;
    Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
    Color32[] px = new Color32[w * h];

    for (int i = 0; i < px.Length; i++)
    {
      if (ctx.HeightData[i] <= settings.SeaLevel)
      {
        px[i] = new Color32(35, 65, 110, 255);
        continue;
      }

      int pId = ctx.ProvinceData[i];
      if (pId == -1) px[i] = Color.blue;
      else if (pId == -2) px[i] = Color.black;
      else px[i] = _cachedPalette[pId % _cachedPalette.Length];
    }

    tex.SetPixels32(px);
    tex.Apply();
    return tex;
  }
}