[System.Serializable]
public class BaseLandscapeSettings : ILandscapeSettings
{
  public int Width => _Width;
  public int _Width = 1000;
  public int Height => _Height;
  public int _Height = 500;
  public int Seed => _Seed;
  public int _Seed = 9999;
}