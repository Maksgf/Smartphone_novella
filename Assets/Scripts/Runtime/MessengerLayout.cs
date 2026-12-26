using System;
using UnityEngine;
using UnityEngine.UI;

namespace SmartphoneNovella
{
    public sealed partial class FantasyMessengerBootstrap
    {
        private RectTransform Scrollable(RectTransform parent, out ScrollRect scroll, float bottom = 0, float top = 0)
        {
            var host = Box(parent, "Прокрутка", Color.clear);
            host.raycastTarget = true;
            Fill(host.rectTransform, 0, bottom, 0, top);
            host.gameObject.AddComponent<RectMask2D>();
            scroll = host.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = host.rectTransform;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32;
            var contentRoot = RectNode(host.rectTransform, "Содержимое");
            contentRoot.pivot = new Vector2(.5f, 1);
            Top(contentRoot, 0, 0);
            var layout = contentRoot.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 9;
            layout.padding = new RectOffset(0, 0, 3, 10);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fit = contentRoot.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = contentRoot;
            return contentRoot;
        }

        private RectTransform Card(RectTransform parent, float height, Color? color = null)
        {
            RectTransform rect = Box(parent, "Карточка", color ?? Panel, rounded).rectTransform;
            Row(rect, height);
            return rect;
        }

        private static void Row(RectTransform rect, float height)
        {
            var layout = rect.gameObject.AddComponent<LayoutElement>();
            layout.minHeight = height;
            layout.preferredHeight = height;
        }

        private RectTransform ActionButton(Transform parent, string title, Action action, Color background, Color foreground, int size = 17)
        {
            var box = Box(parent, title, background, rounded);
            box.raycastTarget = true;
            var button = box.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.13f, 1.13f, 1.13f, 1);
            colors.pressedColor = new Color(.82f, .82f, .82f, 1);
            colors.disabledColor = new Color(.74f, .74f, .74f, 1);
            button.colors = colors;
            button.targetGraphic = box;
            if (action != null) button.onClick.AddListener(() => action());
            else button.interactable = false;
            Fill(Label(box.rectTransform, title, size, foreground, TextAnchor.MiddleCenter, bold: true).rectTransform, 9, 3, 9, 3);
            return box.rectTransform;
        }

        private Text Label(Transform parent, string value, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool serif = false, bool bold = false)
        {
            var rect = RectNode(parent, "Текст");
            var text = rect.gameObject.AddComponent<Text>();
            text.font = serif ? titleFont : bodyFont;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.text = value;
            text.color = color;
            text.alignment = align;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }

        private Image Box(Transform parent, string name, Color color, Sprite sprite = null)
        {
            var rect = RectNode(parent, name);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            if (sprite == rounded) image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        private void AddCover(RectTransform parent, string name, Sprite sprite, float aspect = 0)
        {
            if (sprite == null) return;
            var image = Box(parent, name, Color.white, sprite);
            Fill(image.rectTransform);
            var fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = aspect > 0 ? aspect : sprite.rect.width / sprite.rect.height;
        }

        private void Avatar(Transform parent, CharacterDefinitionProxy data, float x, float y, float diameter)
        {
            var ring = Box(parent, "Рамка портрета", Gold, circle);
            Place(ring.rectTransform, x, y, diameter, diameter);
            var mask = Box(ring.rectTransform, "Портрет", Ink, circle);
            Fill(mask.rectTransform, 2, 2, 2, 2);
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            if (data.sprite == null)
                Fill(Label(mask.rectTransform, data.fallback, (int)diameter / 3, Gold, TextAnchor.MiddleCenter).rectTransform);
            else AddCover(mask.rectTransform, "Аватар", data.sprite);
        }

        private void Avatar(Transform parent, Data.CharacterDefinition girl, float x, float y, float diameter) =>
            Avatar(parent, new CharacterDefinitionProxy(Portrait(girl), girl.displayName.Substring(0, 1)), x, y, diameter);

        private readonly struct CharacterDefinitionProxy
        {
            public readonly Sprite sprite;
            public readonly string fallback;
            public CharacterDefinitionProxy(Sprite sprite, string fallback)
            {
                this.sprite = sprite;
                this.fallback = fallback;
            }
        }

        private void Section(RectTransform parent, string category, string title, string detail = null)
        {
            var item = RectNode(parent, title);
            Row(item, detail == null ? 68 : 103);
            Top(Label(item, category, 12, Gold, bold: true).rectTransform, 0, 20);
            Top(Label(item, title, 36, TextColor, serif: true).rectTransform, 18, 49);
            if (detail != null) Top(Label(item, detail, 15, Muted).rectTransform, 65, 34);
        }

        private static RectTransform RectNode(Transform parent, string name)
        {
            var node = new GameObject(name, typeof(RectTransform));
            node.transform.SetParent(parent, false);
            return (RectTransform)node.transform;
        }

        private static void Clear(Transform parent)
        {
            while (parent.childCount > 0)
            {
                Transform child = parent.GetChild(parent.childCount - 1);
                child.gameObject.SetActive(false);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
        }

        private static void Fill(RectTransform rect, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void Top(RectTransform rect, float margin, float height, float left = 0, float right = 0)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, -margin - height);
            rect.offsetMax = new Vector2(-right, -margin);
        }

        private static void Bottom(RectTransform rect, float margin, float height, float inset = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1, 0);
            rect.offsetMin = new Vector2(inset, margin);
            rect.offsetMax = new Vector2(-inset, margin + height);
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(x, y);
            rect.pivot = Vector2.one * .5f;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = Vector2.zero;
        }

        private static void Edge(RectTransform rect, bool right, float offset, float width, float height)
        {
            Place(rect, right ? 1 : 0, .5f, width, height);
            rect.anchoredPosition = new Vector2((right ? -1 : 1) * (width / 2 + offset), 0);
        }

        private static void Column(RectTransform rect, float from, float to, float y, float height)
        {
            rect.anchorMin = new Vector2(from, 0);
            rect.anchorMax = new Vector2(to, 0);
            rect.offsetMin = new Vector2(0, y);
            rect.offsetMax = new Vector2(0, y + height);
        }

        private static Sprite Shape(string name, int size, int radius, bool slice)
        {
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0, radius - Mathf.Min(x + .5f, size - x - .5f));
                float dy = Mathf.Max(0, radius - Mathf.Min(y + .5f, size - y - .5f));
                float opacity = Mathf.Clamp01(radius + .3f - Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * opacity));
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 100, 0,
                SpriteMeshType.FullRect, slice ? Vector4.one * (radius + 1) : Vector4.zero);
        }

        private static Sprite Gradient()
        {
            var texture = new Texture2D(2, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < texture.height; y++)
            {
                var shade = new Color(.039f, .063f, .114f, Mathf.Pow(1 - y / 127f, 1.35f));
                texture.SetPixel(0, y, shade);
                texture.SetPixel(1, y, shade);
            }
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, 2, 128), Vector2.one * .5f);
        }
    }
}
