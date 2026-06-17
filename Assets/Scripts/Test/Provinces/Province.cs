using System;
using System.Collections.Generic;

public class Province
{
  // Свойства
  public int Id { get; }
  public int OwnerId { get; private set; } = -1;
  public HashSet<int> Neighbors = new HashSet<int>();
  public float MovementCost { get; private set; } = 1f;
  public float LogisticLimit { get; private set; } = 10f;

  // Конструкторы
  public Province(int id) { Id = id; }

  // Здания
  private Dictionary<BuildingType, List<BaseBuilding>> Buildings = new Dictionary<BuildingType, List<BaseBuilding>>();

  // Методы
  public void SetOwner(int ownerId)
  {
    OwnerId = ownerId;
  }

  public void AddBuilding(BuildingType type, BaseBuilding building)
  {
    Buildings[type].Add(building);
  }

  public void RecalculateLogistics()
  {
    float totalLogisticsBonus = 0;
    float totalMovementModifier = 0;

    foreach (var _log in Buildings[BuildingType.Logistics])
    {
      var log = _log as LogisticsBuilding;
      totalLogisticsBonus += log.GetLogisticsBonus();
      totalMovementModifier += log.GetMovementModifier();
    }

    LogisticLimit = 10.0f + totalLogisticsBonus;
    MovementCost = Math.Max(1.0f, 10.0f - totalMovementModifier);
  }
}