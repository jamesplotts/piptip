using System.Collections.Generic;
using Model;
using UnityEngine;
using UnityEngine.UI;

namespace PipTip
{
    // A row of car icons in the callout, drawn like Map Enhancer's map: the game's locomotive
    // map icon for engines, an outlined box for each car tinted by where it's going.
    internal sealed class ConsistStrip : MonoBehaviour
    {
        private const int PerRow = 12;
        private const float CarWidth = 24f;
        private const float CarHeight = 10f;
        private const float Gap = 3f;
        private const float RowGap = 4f;

        private static Sprite _carSprite;

        private RectTransform _rect;
        private LayoutElement _layout;
        private readonly List<Image> _icons = new List<Image>();

        public static ConsistStrip Create(Transform parent, int siblingIndex)
        {
            GameObject go = new GameObject("PipTip Consist", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(siblingIndex);
            ConsistStrip strip = go.AddComponent<ConsistStrip>();
            strip._rect = (RectTransform)go.transform;
            strip._layout = go.AddComponent<LayoutElement>();
            go.SetActive(false);
            return strip;
        }

        public void Show(List<Car> cars)
        {
            gameObject.SetActive(true);
            Sprite locoSprite = LocoSprite();
            int firstEngine = cars.FindIndex(c => c.IsLocomotive);
            for (int i = 0; i < cars.Count; i++)
            {
                Image icon = Icon(i);
                Car car = cars[i];
                RectTransform rt = icon.rectTransform;
                float x = (i % PerRow) * (CarWidth + Gap) + CarWidth / 2f;
                float y = -((i / PerRow) * (CarHeight + RowGap) + CarHeight / 2f);
                rt.anchoredPosition = new Vector2(x, y);
                if (car.IsLocomotive && locoSprite != null)
                {
                    // The map icon points down; turn it to point along the row, toward the
                    // nearer end of the train.
                    icon.sprite = locoSprite;
                    rt.sizeDelta = new Vector2(CarHeight + 2f, CarWidth);
                    bool pointLeft = firstEngine >= 0 && firstEngine <= cars.Count - 1 - firstEngine;
                    rt.localRotation = Quaternion.Euler(0f, 0f, pointLeft ? -90f : 90f);
                    icon.color = Color.white;
                }
                else
                {
                    icon.sprite = CarSprite();
                    rt.sizeDelta = new Vector2(CarWidth, CarHeight);
                    rt.localRotation = Quaternion.identity;
                    icon.color = ConsistInfo.TryGetDestination(car, out _, out Color color, out _) ? color : Color.white;
                }
                icon.gameObject.SetActive(true);
            }
            for (int i = cars.Count; i < _icons.Count; i++)
                _icons[i].gameObject.SetActive(false);

            int columns = Mathf.Min(cars.Count, PerRow);
            int rows = (cars.Count + PerRow - 1) / PerRow;
            float width = Mathf.Max(0f, columns * (CarWidth + Gap) - Gap);
            float height = Mathf.Max(0f, rows * (CarHeight + RowGap) - RowGap);
            _layout.minWidth = _layout.preferredWidth = width;
            _layout.minHeight = _layout.preferredHeight = height;
            _rect.sizeDelta = new Vector2(width, height);
        }

        public void Hide() => gameObject.SetActive(false);

        private Image Icon(int index)
        {
            while (_icons.Count <= index)
            {
                GameObject go = new GameObject("Car", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                Image image = go.AddComponent<Image>();
                image.raycastTarget = false;
                image.preserveAspect = false;
                RectTransform rt = image.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                _icons.Add(image);
            }
            return _icons[index];
        }

        private static Sprite LocoSprite()
        {
            TrainController trains = TrainController.Shared;
            Image image = trains != null && trains.locomotiveMapIconPrefab != null
                ? trains.locomotiveMapIconPrefab.GetComponentInChildren<Image>(true)
                : null;
            return image != null ? image.sprite : null;
        }

        // A white rounded-corner outline, tinted per car.
        private static Sprite CarSprite()
        {
            if (_carSprite != null)
                return _carSprite;
            const int w = 48, h = 20, border = 3;
            const float radius = 5f;
            Texture2D texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float inside = Coverage(x + 0.5f, y + 0.5f, 0f, 0f, w, h, radius);
                    float hole = Coverage(x + 0.5f, y + 0.5f, border, border, w - border, h - border, radius - border);
                    pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(inside - hole));
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;
            _carSprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            _carSprite.hideFlags = HideFlags.HideAndDontSave;
            return _carSprite;
        }

        // How much of the pixel at (px, py) is inside the rounded rectangle, 0..1.
        private static float Coverage(float px, float py, float x0, float y0, float x1, float y1, float r)
        {
            r = Mathf.Max(r, 0.5f);
            float cx = Mathf.Clamp(px, x0 + r, x1 - r);
            float cy = Mathf.Clamp(py, y0 + r, y1 - r);
            float distance = Mathf.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
            return Mathf.Clamp01(r - distance + 0.5f);
        }

        public static void ReleaseSprite()
        {
            if (_carSprite == null)
                return;
            Destroy(_carSprite.texture);
            Destroy(_carSprite);
            _carSprite = null;
        }
    }
}
