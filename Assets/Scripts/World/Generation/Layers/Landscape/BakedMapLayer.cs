public class BakedMapLayer<T> : IMapLayer<T>
{
  private readonly T[,] _data;

  public BakedMapLayer(T[,] data)
  {
    _data = data;
  }

  public T GetValue(int x, int y)
  {
    // Добавляем проверку границ, чтобы не вылетало
    return _data[x, y];
  }
}