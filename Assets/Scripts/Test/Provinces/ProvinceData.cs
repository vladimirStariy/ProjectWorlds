using UnityEngine;

[System.Serializable]
public struct ProvinceData
{
  public int id;
  public int ownerId;
  public Vector2D pos;
  public int[] neighbors;

  public ProvinceData(int id, int x, int y, int[] neighbors)
  {
    this.id = id;
    this.ownerId = 0;
    this.pos = new Vector2D(x, y);
    this.neighbors = neighbors;
  }
}

[System.Serializable]
public class ProvinceT
{
  public Vector2 center;
  public int ownerId; // 0 = нейтральная
}

[System.Serializable]
public class Country
{
  public int id;
  public string name;
  public Color color;
}