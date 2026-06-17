#pragma kernel CSMain

RWStructuredBuffer<float> ElevationMap;
RWStructuredBuffer<float> FlowMap;
RWStructuredBuffer<int> TileMap; // Результат биомов

int Width;
int Height;

[numthreads(8, 8, 1)]
void CSMain (uint3 id : SV_DispatchThreadID)
{
    if (id.x >= (uint)Width || id.y >= (uint)Height) return;

    int idx = id.y * Width + id.x;
    float currentHeight = ElevationMap[idx];
    
    // Игнорируем океан (допустим уровень моря 0.4)
    if (currentHeight < 0.4f) return;

    int lowestX = id.x;
    int lowestY = id.y;
    float minH = currentHeight;

    // Ищем самого низкого соседа
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            int cx = id.x + x;
            int cy = id.y + y;
            if (cx >= 0 && cx < Width && cy >= 0 && cy < Height)
            {
                float h = ElevationMap[cy * Width + cx];
                if (h < minH)
                {
                    minH = h;
                    lowestX = cx;
                    lowestY = cy;
                }
            }
        }
    }

    // Если нашли соседа ниже — передаем ему "порцию воды"
    // В реальном симуляторе это делается итеративно, здесь — упрощенный сток
    if (lowestX != id.x || lowestY != id.y)
    {
        int targetIdx = lowestY * Width + lowestX;
        // Используем InterlockedAdd для потокобезопасности (только для целых чисел)
        // Поэтому умножаем на 1000 для точности
        InterlockedAdd(FlowMap[targetIdx], 100); 
    }
}