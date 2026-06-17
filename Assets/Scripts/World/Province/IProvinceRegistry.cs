using System.Collections.Generic;

public interface IProvinceRegistry
{
  Province GetById(int id);
  IEnumerable<Province> GetAll();
}