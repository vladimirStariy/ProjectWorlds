using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using TMPro;

public class MapEngine : MonoBehaviour
{
  [Header("Map Settings")]
  public int gridWidth = 10;
  public int gridHeight = 10;
  public int textureSize = 500;

  [Header("Province window test")]
  public GameObject ProvinceWindow;
  public TMP_Text ProvinceHeader;
  public TMP_Text ProvinceSupplyLimit;
  public TMP_Text ProvinceCost;

  [Header("Colors")]
  public Color neutralColor = Color.gray;
  public Color gridColor = Color.black;

  private Dictionary<int, Province> allProvinces = new Dictionary<int, Province>();
  private Dictionary<int, Civilization> civs = new Dictionary<int, Civilization>();
  private Texture2D mapTexture;
  private Material mapMaterial;

  public class Civilization
  {
    public int Id;
    public Color Color;
    public Civilization(int id, Color color) { Id = id; Color = color; }
  }

  void Start()
  {
    ProvinceWindow.SetActive(false);
    InitMaterial();
    GenerateGraph();
    CreateInitialCivs();

    Occupy(1, 0);

    Redraw();
  }

  void InitMaterial()
  {
    Renderer rend = GetComponent<Renderer>();
    mapMaterial = new Material(Shader.Find("Unlit/Texture"));
    rend.material = mapMaterial;

    mapTexture = new Texture2D(textureSize, textureSize);
    mapTexture.filterMode = FilterMode.Point;
    mapTexture.wrapMode = TextureWrapMode.Clamp;
    mapMaterial.mainTexture = mapTexture;
  }

  void GenerateGraph()
  {
    // 1. Сначала создаем все узлы (провинции), как и раньше
    for (int i = 0; i < gridWidth * gridHeight; i++)
    {
      allProvinces.Add(i, new Province(i));
    }

    // 2. Заполняем связи (ребра)
    for (int y = 0; y < gridHeight; y++)
    {
      for (int x = 0; x < gridWidth; x++)
      {
        int currentId = y * gridWidth + x;

        // --- ПРЯМЫЕ СВЯЗИ (уже были) ---
        if (x > 0) AddEdge(currentId, currentId - 1);             // Слева
        if (x < gridWidth - 1) AddEdge(currentId, currentId + 1);  // Справа
        if (y > 0) AddEdge(currentId, currentId - gridWidth);     // Снизу
        if (y < gridHeight - 1) AddEdge(currentId, currentId + gridWidth); // Сверху

        // --- ДИАГОНАЛЬНЫЕ СВЯЗИ (добавляем) ---

        // Верх-лево
        if (x > 0 && y < gridHeight - 1)
          AddEdge(currentId, (y + 1) * gridWidth + (x - 1));

        // Верх-право
        if (x < gridWidth - 1 && y < gridHeight - 1)
          AddEdge(currentId, (y + 1) * gridWidth + (x + 1));

        // Низ-лево
        if (x > 0 && y > 0)
          AddEdge(currentId, (y - 1) * gridWidth + (x - 1));

        // Низ-право
        if (x < gridWidth - 1 && y > 0)
          AddEdge(currentId, (y - 1) * gridWidth + (x + 1));
      }
    }
  }

  void AddEdge(int from, int to)
  {
    allProvinces[from].Neighbors.Add(to);
    allProvinces[to].Neighbors.Add(from);
  }

  void CreateInitialCivs()
  {
    civs.Add(1, new Civilization(1, Color.blue));
  }

  void Update()
  {
    // ЛКМ (0) - обычный захват по графу, ПКМ (1) - принудительный
    if (Input.GetMouseButtonDown(0)) ShowProvinceData();
    if (Input.GetMouseButtonDown(1)) HandleInput(true);
  }

  void HandleInput(bool forceOccupy)
  {
    Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
    if (Physics.Raycast(ray, out RaycastHit hit))
    {
      if (hit.collider.gameObject != this.gameObject) return;

      // UV координаты (0...1) переводим в ID
      int x = Mathf.FloorToInt(hit.textureCoord.x * gridWidth);
      int y = Mathf.FloorToInt(hit.textureCoord.y * gridHeight);
      int clickedId = Mathf.Clamp(y * gridWidth + x, 0, (gridWidth * gridHeight) - 1);

      if (forceOccupy)
      {
        Occupy(1, clickedId);
        Redraw();
      }
      else if (CanOccupy(1, clickedId))
      {
        Occupy(1, clickedId);
        Redraw();
      }
    }
  }

  void ShowProvinceData()
  {
    Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
    if (Physics.Raycast(ray, out RaycastHit hit))
    {
      if (hit.collider.gameObject != this.gameObject) return;

      // UV координаты (0...1) переводим в ID
      int x = Mathf.FloorToInt(hit.textureCoord.x * gridWidth);
      int y = Mathf.FloorToInt(hit.textureCoord.y * gridHeight);
      int clickedId = Mathf.Clamp(y * gridWidth + x, 0, (gridWidth * gridHeight) - 1);

      var province = allProvinces[clickedId];
      ProvinceHeader.text = $"Province #{province.Id}";
      ProvinceSupplyLimit.text = $"Supply {province.LogisticLimit}";
      ProvinceCost.text = $"Cost {province.MovementCost}";

      ProvinceWindow.SetActive(true);
    }
  }

  // ЛОГИКА ГРАФА: проверка соседства через HashSet
  bool CanOccupy(int civId, int provinceId)
  {
    Province p = allProvinces[provinceId];
    if (p.OwnerId == civId) return false;

    return p.Neighbors.Any(nId => allProvinces[nId].OwnerId == civId);
  }

  void Occupy(int civId, int provinceId)
  {
    allProvinces[provinceId].SetOwner(civId);
    Debug.Log($"Провинция {provinceId} теперь принадлежит Civ {civId}");
  }

  void Redraw()
  {
    Color[] pixels = new Color[textureSize * textureSize];
    int cellSize = textureSize / gridWidth;

    for (int y = 0; y < textureSize; y++)
    {
      for (int x = 0; x < textureSize; x++)
      {
        int cellX = x / cellSize;
        int cellY = y / cellSize;
        int id = Mathf.Clamp(cellY * gridWidth + cellX, 0, (gridWidth * gridHeight) - 1);

        int pixelIdx = y * textureSize + x;

        // Рисуем сетку
        if (x % cellSize == 0 || y % cellSize == 0 || x == textureSize - 1 || y == textureSize - 1)
        {
          pixels[pixelIdx] = gridColor;
        }
        else
        {
          Province p = allProvinces[id];
          pixels[pixelIdx] = (p.OwnerId == -1) ? neutralColor : civs[p.OwnerId].Color;
        }
      }
    }
    mapTexture.SetPixels(pixels);
    mapTexture.Apply();
  }

  void OnDrawGizmos()
  {
    // Проверяем, инициализирован ли граф и есть ли данные
    if (allProvinces == null || allProvinces.Count == 0) return;

    Gizmos.color = Color.yellow;

    // Шаг ячейки в мировых координатах (для Plane 10x10 в Unity это обычно 1 единица)
    // Но так как Plane имеет размер 10 единиц, а сетка 10x10, шаг = 1.
    // Если ты менял Scale плейна, это тоже учтется.
    float worldStepX = transform.localScale.x;
    float worldStepY = transform.localScale.z;

    foreach (var province in allProvinces.Values)
    {
      // Рассчитываем позицию текущей провинции (центр ячейки)
      Vector3 posFrom = GetWorldPos(province.Id);

      foreach (int neighborId in province.Neighbors)
      {
        // Чтобы не рисовать одну и ту же линию дважды, рисуем только к ID побольше
        if (neighborId > province.Id)
        {
          Vector3 posTo = GetWorldPos(neighborId);
          Gizmos.DrawLine(posFrom, posTo);
        }
      }
    }
  }

  // Вспомогательный метод для перевода ID в мировые координаты Plane
  Vector3 GetWorldPos(int id)
  {
    int x = id % gridWidth;
    int y = id / gridWidth;

    // Локальные координаты на Plane (от центра)
    // Plane по умолчанию 10x10 метров при Scale 1.
    float localX = (x + 0.5f) / gridWidth - 0.5f;
    float localY = (y + 0.5f) / gridHeight - 0.5f;

    // Переводим в мировые координаты с учетом позиции и вращения объекта
    Vector3 localPos = new Vector3(localX * 10f, 0.1f, localY * 10f);
    return transform.TransformPoint(localPos);
  }
}