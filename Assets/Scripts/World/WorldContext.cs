public class WorldContext
{
  public int Width { get; set; }
  public int Height { get; set; }
  public int Seed { get; set; }

  public DefaultLandscapeSettings Settings { get; set; }

  public float[] HeightData;
  public int[] ProvinceData;

  public IMapLayer<float> HeightMap { get; set; }
  public IMapLayer<int> ProvinceMap { get; set; }
  public ProvinceRegistry ProvinceRegistry = new ProvinceRegistry();
}