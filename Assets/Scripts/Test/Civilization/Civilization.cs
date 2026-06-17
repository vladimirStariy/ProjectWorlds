using System.Collections.Generic;

public class Civilization
{
  public int Id { get; }
  public NativeColor Color { get; }
  public List<int> Provinces { get; }

  public Civilization(int id, NativeColor color)
  {
    Id = id;
    Color = color;
    Provinces = new List<int>();
  }

  public void OccupyProvince(int provinceId)
  {
    Provinces.Add(provinceId);
  }

  public void DeoccupyProvince(int provinceId)
  {
    Provinces.Remove(provinceId);
  }
}