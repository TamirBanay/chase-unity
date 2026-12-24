using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Chase
{
    /// <summary>
    /// A small round map that turns with the car: the way you drive is always up. Blocks and parks, police in red, and the
    /// goals in their own colours; anything further than the map shows on its rim.
    /// </summary>
    public class Minimap : MonoBehaviour
    {
        public const float Size = 250f;
        const float Range = 62f;                                    // world units from the centre to the rim
        const float Scale = Size / 2f / Range;
        const int Reach = 4;                                        // blocks drawn each way
        static readonly Color Road = new Color(.20f, .23f, .29f, .94f), Block = new Color(.075f, .09f, .125f), Park = new Color(.13f, .27f, .17f);

        RectTransform turner;
        Sprite dot;
        readonly List<Image> blocks = new List<Image>(), blips = new List<Image>();

        public static Minimap Create(RectTransform at, Sprite circle, Sprite block, Sprite arrow, Color you)
        {
            var map = at.gameObject.AddComponent<Minimap>();
            at.gameObject.AddComponent<Canvas>();                   // its own canvas: it moves every frame, the rest of the HUD doesn't
            map.dot = circle;
            Piece(at, circle, new Color(1f, 1f, 1f, .22f), Size + 8f);
            var disc = Piece(at, circle, Road, Size);
            disc.gameObject.AddComponent<Mask>();
            map.turner = new GameObject("Turner", typeof(RectTransform)).GetComponent<RectTransform>();
            map.turner.SetParent(disc.transform, false);
            for (int i = 0; i < (Reach * 2 + 1) * (Reach * 2 + 1); i++)
            {
                var b = Piece(map.turner, null, Block, (Cfg.Cell - 2f * Cfg.Road + 1f) * Scale);
                map.blocks.Add(b);
            }
            var car = Piece(at, arrow, you, 34f);
            car.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            return map;
        }

        static Image Piece(Transform parent, Sprite sprite, Color color, float size)
        {
            var img = new GameObject("Piece", typeof(RectTransform)).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.rectTransform.sizeDelta = Vector2.one * size;
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;                              // a finger on the map still steers
            return img;
        }

        public void Show(Vector2 player, float heading, List<(Vector2 pos, Color color, float size)> marks)
        {
            float turn = 90f - heading * Mathf.Rad2Deg;
            turner.localRotation = Quaternion.Euler(0f, 0f, turn);
            int ci = Mathf.FloorToInt(player.x / Cfg.Cell), cj = Mathf.FloorToInt(player.y / Cfg.Cell), k = 0;
            for (int i = ci - Reach; i <= ci + Reach; i++)
            for (int j = cj - Reach; j <= cj + Reach; j++)
            {
                var b = blocks[k++];
                b.rectTransform.anchoredPosition = (new Vector2(i + .5f, j + .5f) * Cfg.Cell - player) * Scale;
                b.color = CityGrid.IsPark(i, j) ? Park : Block;
            }
            while (blips.Count < marks.Count) blips.Add(Piece(transform, dot, Color.white, 20f));
            var rotate = Quaternion.Euler(0f, 0f, turn);
            for (int i = 0; i < blips.Count; i++)
            {
                bool on = i < marks.Count;
                blips[i].gameObject.SetActive(on);
                if (!on) continue;
                Vector2 at = rotate * ((marks[i].pos - player) * Scale);
                blips[i].rectTransform.anchoredPosition = Vector2.ClampMagnitude(at, Size / 2f - 6f);
                blips[i].rectTransform.sizeDelta = Vector2.one * marks[i].size;
                blips[i].color = marks[i].color;
            }
        }
    }
}
