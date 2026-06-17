using Assets.Domain.Plugins;
using System.Collections.Generic;
using System;

namespace Assets.Scripts.WorldGenerator
{
    public class WorldDataGenerator
    {
        public UnityEngine.ComputeShader riverShader;

        public TileTypeEnum[,] GenerateWorldData(int width, int height, float scale, float persistance, float lacunarity, int octaves, int seed)
        {
            var tileMap = CreateMapGrid(width, height, scale, persistance, lacunarity, octaves, seed);

            return tileMap;
        }

        public TileTypeEnum[,] CreateMapGrid(int width, int height, float scale, float persistance, float lacunarity, int octaves, int seed)
        {
            // 1. Генерируем два разных шума: для рельефа и для локальной влажности
            float[,] elevationMap = CreateNoiseMap(width, height, scale, persistance, lacunarity, octaves, seed);
            float[,] moistureNoise = CreateNoiseMap(width, height, scale, persistance, lacunarity, octaves, seed + 123);

            TileTypeEnum[,] mapTiles = new TileTypeEnum[width, height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float elevation = elevationMap[x, y];

                    // --- РАСЧЕТ ТЕМПЕРАТУРЫ ---
                    // latitude: 0 на экваторе (центр Y), 1 на полюсах (края Y)
                    float latitude = MathF.Abs(y - height / 2f) / (height / 2f);
                    float temperature = 1.0f - latitude; 

                    // Горный эффект: каждые 0.1 высоты выше уровня моря "охлаждают" тайл
                    if (elevation > 0.4f)
                    {
                        temperature -= (elevation - 0.4f) * 1.2f;
                    }
                    
                    // Легкий шум, чтобы границы климата не были идеально прямыми линиями
                    temperature += (moistureNoise[x, y] - 0.5f) * 0.12f;
                    temperature = Math.Clamp(temperature, 0, 1);


                    // --- РАСЧЕТ ВЛАЖНОСТИ ---
                    // Используем синусоиду для создания влажного экватора и сухих субтропиков
                    // MathF.PI * 2 делает полный цикл: Влажно (экватор) -> Сухо (тропики) -> Влажно (умеренный пояс)
                    float latFactor = latitude; 
                    float climateMoisture = 0.4f + 0.6f * MathF.Cos(latFactor * MathF.PI * 1.5f);

                    // Смешиваем глобальный климат (широту) и локальный шум
                    // 0.1f — это "базовая сухость", подкрутите её, если пустынь слишком много/мало
                    float moisture = (moistureNoise[x, y] * 0.45f) + (climateMoisture * 0.35f) - 0.01f;
                    moisture = Math.Clamp(moisture, 0, 1);

                    // Получаем финальный биом на основе 3 параметров
                    mapTiles[x, y] = GetBiomeType(elevation, temperature, moisture);
                }
            }

            bool[,] visited = new bool[width, height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (!visited[x, y] && IsWater(mapTiles[x, y]))
                    {
                        bool isOcean = FloodFill(x, y, width, height, visited, mapTiles[x, y]);

                        if (isOcean)
                        {
                            MarkAsOcean(x, y, width, height, mapTiles);
                        }
                    }
                }
            }

            //GenerateRivers(mapTiles, elevationMap, 15);

            return mapTiles;
        }

        public void GenerateHydrology(TileTypeEnum[,] mapTiles, float[,] elevationMap, float[,] temperatureMap)
        {
            
        }

        private TileTypeEnum GetBiomeType(float elevation, float temperature, float moisture)
        {
            if (elevation < 0.25f) return TileTypeEnum.DEEP_WATER;
            if (elevation < 0.45f) return TileTypeEnum.COAST_WATER;

            // Полярные шапки
            if (temperature < 0.18f) return TileTypeEnum.ICE;
            if (temperature < 0.28f) return TileTypeEnum.SNOW;

            // Жаркий пояс (Тропики и Экватор)
            if (temperature >= 0.7f)
            {
                if (moisture < 0.22f) return TileTypeEnum.DESERT; // Пустыни появятся здесь
                if (moisture < 0.45f) return TileTypeEnum.SAVANNA; 
                if (moisture < 0.75f) return TileTypeEnum.FOREST;
                return TileTypeEnum.TROPICAL_RAINFOREST;
            }

            // Умеренный пояс
            if (temperature >= 0.45f)
            {
                if (moisture < 0.20f) return TileTypeEnum.DESERT; // Холодные пустыни/степи
                if (moisture < 0.50f) return TileTypeEnum.GRASSLAND;
                return TileTypeEnum.FOREST;
            }

            // Холодный пояс (Тайга)
            if (moisture < 0.35f) return TileTypeEnum.TUNDRA;
            return TileTypeEnum.BOREAL_FOREST;
        }

        private float[,] SmoothNoiseMap(float[,] noiseMap, int width, int height, int kernelSize = 3)
        {
            float[,] smoothedMap = new float[width, height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float sum = 0;
                    int count = 0;

                    for (int ky = -kernelSize / 2; ky <= kernelSize / 2; ky++)
                    {
                        for (int kx = -kernelSize / 2; kx <= kernelSize / 2; kx++)
                        {
                            int nx = (int)MathFloat.Clamp(x + kx, 0, width - 1);
                            int ny = (int)MathFloat.Clamp(y + ky, 0, height - 1);

                            sum += noiseMap[nx, ny];
                            count++;
                        }
                    }

                    smoothedMap[x, y] = sum / count;
                }
            }

            return smoothedMap;
        }

        private float[,] CreateNoiseMap(int width, int height, float scale, float persistance, float lacunarity, int octaves, int seed)
        {
            var noiseMap = new float[width, height];
            var noise = new FastNoiseLite(seed);
            noise.SetNoiseType(FastNoiseLite.NoiseType.Perlin);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float sampleX = x / (float)width * scale * 2 - 1;
                    float sampleY = y / (float)height * scale * 2 - 1;

                    float noiseValue = 0f;
                    float amplitude = 1f;
                    float frequency = scale;
                    float noiseHeight = 0;

                    for (int i = 0; i < octaves; i++)
                    {
                        noiseValue += noise.GetNoise(sampleX * frequency, sampleY * frequency) * amplitude;
                        frequency *= 2f;
                        amplitude *= 0.5f;
                        noiseHeight += noiseValue * amplitude;
                    }

                    noiseMap[x, y] = (noiseValue + 1f) / 2f;
                }
            }

            float falloffXOffset = 0.8f;
            float falloffYOffset = 0.75f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float xv = x / (float)width * 2 - 1;
                    float yv = y / (float)height * 2 - 1;

                    float xvScaled = xv * falloffXOffset;
                    float yvScaled = yv * falloffYOffset;

                    float v = MathF.Max(MathF.Abs(xvScaled), MathF.Abs(yvScaled));
                    noiseMap[x, y] -= MathF.Pow(v, 3f) / (MathF.Pow(v, 3f) + MathF.Pow(2.2f - 2.2f * v, 3f));
                }
            }

            return noiseMap;
        }

        private bool IsWater(TileTypeEnum tile)
        {
            return tile == TileTypeEnum.COAST_WATER || tile == TileTypeEnum.DEEP_WATER;
        }

        private bool FloodFill(int startX, int startY, int width, int height, bool[,] visited, TileTypeEnum tile)
        {
            Queue<(int x, int y)> queue = new Queue<(int x, int y)>();
            queue.Enqueue((startX, startY));
            visited[startX, startY] = true;

            bool isOcean = false;

            while (queue.Count > 0)
            {
                var (x, y) = queue.Dequeue();

                if (x == 0 || x == width - 1 || y == 0 || y == height - 1)
                {
                    isOcean = true;
                }

                foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                {
                    int nx = x + dx;
                    int ny = y + dy;

                    if (nx >= 0 && nx < width && ny >= 0 && ny < height && !visited[nx, ny] && IsWater(tile))
                    {
                        visited[nx, ny] = true;
                        queue.Enqueue((nx, ny));
                    }
                }
            }

            return isOcean;
        }

        private void MarkAsOcean(int x, int y, int width, int height, TileTypeEnum[,] tileMap)
        {
            Queue<(int x, int y)> queue = new Queue<(int x, int y)>();
            queue.Enqueue((x, y));

            while (queue.Count > 0)
            {
                var (cx, cy) = queue.Dequeue();
                if (tileMap[cx, cy] == TileTypeEnum.DEEP_WATER) tileMap[cx, cy] = TileTypeEnum.OCEAN_DEEP_WATER;
                if (tileMap[cx, cy] == TileTypeEnum.COAST_WATER) tileMap[cx, cy] = TileTypeEnum.OCEAN_COAST_WATER;


                foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
                {
                    int nx = cx + dx;
                    int ny = cy + dy;

                    if (nx >= 0 && nx < width && ny >= 0 && ny < height && IsWater(tileMap[nx, ny]))
                    {
                        if (tileMap[nx, ny] == TileTypeEnum.DEEP_WATER) tileMap[nx, ny] = TileTypeEnum.OCEAN_DEEP_WATER;
                        if (tileMap[nx, ny] == TileTypeEnum.COAST_WATER) tileMap[nx, ny] = TileTypeEnum.OCEAN_COAST_WATER;
                        queue.Enqueue((nx, ny));
                    }
                }
            }
        }
    }
}
