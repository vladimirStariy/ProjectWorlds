using Assets.Scripts.WorldGenerator;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Assets.Scripts.EntryPoint
{
    public class EntryPoint : MonoBehaviour
    {
        [SerializeField] GameObject Obj;

        [Header("Параметры генерации")]
        [SerializeField] Vector2Int Size = new Vector2Int(1500, 1500);
        [SerializeField] float Scale = 4.5f;
        [SerializeField] float Persistance = 1f;
        [SerializeField] float Lacunarity = 1f;
        [SerializeField] int Octaves = 3;
        [SerializeField] int Seed = 28374;

        private void Start()
        {
            WorldDataGenerator worldDataGenerator = new WorldDataGenerator();
            var tiles = worldDataGenerator.GenerateWorldData(Size.x, Size.y, Scale, Persistance, Lacunarity, Octaves, Seed);
            var textureMap = CreateTextureFromMap(tiles);

            Sprite sprite = Sprite.Create(textureMap, new Rect(0, 0, textureMap.width, textureMap.height), new Vector2(0.5f, 0.5f));
            Obj.GetComponent<SpriteRenderer>().sprite = sprite;
        }

        private Color GetColorForTile(TileTypeEnum tile)
        {
            switch (tile)
            {
                // Вода
                case TileTypeEnum.OCEAN_DEEP_WATER: return new Color(0.05f, 0.15f, 0.35f); // Темно-синий
                case TileTypeEnum.OCEAN_COAST_WATER: return new Color(0.15f, 0.4f, 0.7f);   // Лазурный
                case TileTypeEnum.DEEP_WATER:       return new Color(0.1f, 0.2f, 0.45f);
                case TileTypeEnum.COAST_WATER:      return new Color(0.2f, 0.5f, 0.8f);

                // Холодные биомы
                case TileTypeEnum.ICE:              return new Color(0.85f, 0.95f, 1.0f);  // Почти белый голубой
                case TileTypeEnum.SNOW:             return new Color(0.95f, 0.95f, 0.95f); // Чисто белый
                case TileTypeEnum.TUNDRA:           return new Color(0.6f, 0.65f, 0.5f);   // Грязно-зеленый/серый

                // Умеренные биомы
                case TileTypeEnum.BOREAL_FOREST:    return new Color(0.15f, 0.35f, 0.2f);  // Хвойный (темно-зеленый)
                case TileTypeEnum.FOREST:           return new Color(0.25f, 0.5f, 0.2f);   // Лиственный зеленый
                case TileTypeEnum.GRASSLAND:        return new Color(0.45f, 0.65f, 0.3f);  // Светло-зеленый

                // Жаркие биомы
                case TileTypeEnum.SAVANNA: return new Color(0.65f, 0.75f, 0.4f); // Оливково-желтый
                case TileTypeEnum.DESERT:  return new Color(0.95f, 0.85f, 0.5f);
                case TileTypeEnum.TROPICAL_RAINFOREST: return new Color(0.05f, 0.4f, 0.1f); // Ярко-зеленый

                default: return Color.magenta; // Для отладки (если забыли тайл)
            }
        }

        private Texture2D CreateTextureFromMap(TileTypeEnum[,] tileMap)
        {
            int width = tileMap.GetLength(0);
            int height = tileMap.GetLength(1);
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = GetColorForTile(tileMap[x, y]);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }
    }
}
