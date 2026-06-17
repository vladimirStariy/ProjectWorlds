using UnityEngine;

[System.Serializable]
public struct SubPoint
{
  public int id;
  public Vector2 pos;
  public int parentId;
  public float elevation;
  public int isWater;
}