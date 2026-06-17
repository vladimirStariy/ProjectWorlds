public class MapSettings
{
  public int Width { get; }
  public int Height { get; }
  public int Seed { get; }

  public MapSettings(int width, int height, int seed)
  {
    Width = width;
    Height = height;
    Seed = seed;
  }
}