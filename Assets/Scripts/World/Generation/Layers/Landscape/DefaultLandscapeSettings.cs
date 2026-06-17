using UnityEngine;

[System.Serializable]
public class DefaultLandscapeSettings : BaseLandscapeSettings
{
  public float LandMassSize;
  public ComputeShader shader;
  public int RegionCount;
  public int SubPointsPerRegion;
  public float SeaLevel;
}