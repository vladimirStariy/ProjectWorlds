#pragma kernel CSGenerateWorld

// Выходные текстуры (информация о мире)
RWTexture2D<float4> WorldData; // R: Высота, G: Температура, B: Влажность
RWTexture2D<int> TileMap;      // Индексы твоих TileTypeEnum

int Width;
int Height;
int Seed;

float hash(float2 p) {
    p = Math.frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float noise(float2 p) {
    float2 i = floor(p);
    float2 f = frac(p);
    float a = hash(i);
    float b = hash(i + float2(1.0, 0.0));
    float c = hash(i + float2(0.0, 1.0));
    float d = hash(i + float2(1.0, 1.0));
    float2 u = f * f * (3.0 - 2.0 * f);
    return lerp(a, b, u.x) + (c - a) * u.y * (1.0 - u.x) + (d - b) * u.x * u.y;
}

float fbm(float2 p, int octaves, int seed) {
    float v = 0.0;
    float a = 0.5;
    float2 shift = float2(100.0 + seed, 100.0 + seed);
    for (int i = 0; i < octaves; ++i) {
        v += a * noise(p);
        p = p * 2.0 + shift;
        a *= 0.5;
    }
    return v;
}

[numthreads(8, 8, 1)]
void CSGenerateWorld(uint3 id : SV_DispatchThreadID)
{
    if (id.x >= (uint)Width || id.y >= (uint)Height) return;

    float2 uv = float2(id.x / (float)Width, id.y / (float)Height);

    // 1. ГЕНЕРАЦИЯ ВЫСОТЫ (ELEVATION)
    float e = fbm(uv, 4.0, 6, Seed); 
    // Делаем океаны глубже, а горы острее через степени
    e = pow(e, 1.2); 

    // 2. ГЕНЕРАЦИЯ ТЕМПЕРАТУРЫ (HEAT)
    // Экватор в центре (y=0.5), полюса на краях (0 и 1)
    float lat = abs(uv.y - 0.5) * 2.0; 
    float temp = 1.0 - lat;
    // Охлаждение от высоты (горы)
    if (e > 0.7) temp -= (e - 0.7) * 2.0;

    // 3. ГЕНЕРАЦИЯ ВЛАЖНОСТИ (MOISTURE)
    float m = GetNoise(uv, 3.0, 4, Seed + 555);
    // Влажный экватор, сухие тропики (математика из твоего кода)
    float climateMoisture = 0.4 + 0.6 * cos(lat * 3.1415 * 1.5);
    m = lerp(m, climateMoisture, 0.5);

    // Сохраняем "сырые" данные
    WorldData[id.xy] = float4(e, temp, m, 1.0);

    // 4. ОПРЕДЕЛЕНИЕ БИОМА
    int tile = 0; // OCEAN по умолчанию
    
    if (e < 0.4) {
        tile = (e < 0.2) ? 0 : 1; // OCEAN_DEEP или COAST
    } else {
        // Логика биомов (Земная матрица Уиттекера)
        if (temp < 0.2) {
            tile = (m < 0.3) ? 5 : 6; // TUNDRA или SNOW
        } else if (temp > 0.7) {
            if (m < 0.3) tile = 7;      // DESERT
            else if (m < 0.6) tile = 8; // SAVANNA
            else tile = 9;              // RAINFOREST
        } else {
            if (m < 0.4) tile = 10;     // GRASSLAND
            else tile = 11;             // FOREST
        }
    }

    TileMap[id.xy] = tile;
}