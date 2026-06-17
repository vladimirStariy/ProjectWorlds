using System.Collections.Generic;

public class ProvinceRegistry
{
  private readonly Dictionary<int, Province> _provinces = new();

  public void AddProvince(Province province)
  {
    _provinces[province.Id] = province;
  }

  public Province Get(int id)
  {
    if (_provinces.TryGetValue(id, out var data)) return data;
    return null;
  }

  public IEnumerable<Province> All => _provinces.Values;

  public int Count => _provinces.Count;

  public void Connect(int idA, int idB)
  {
    if (idA == idB || idA < 0 || idB < 0) return;

    var a = Get(idA);
    var b = Get(idB);

    if (a != null && b != null)
    {
      a.Neighbors.Add(idB);
      b.Neighbors.Add(idA);
    }
  }
}