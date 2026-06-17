public class FastHeightMapLayer : IMapLayer<float>
{
  private readonly float[] _data;
  private readonly int _w;

  public FastHeightMapLayer(float[] data, int width)
  {
    _data = data;
    _w = width;
  }

  public float GetValue(int x, int y)
  {
    // Формула индекса для одномерного массива: y * ширина + x
    return _data[y * _w + x];
  }

  public float[] GetRawData() => _data;
}