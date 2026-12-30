using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

//Small building blocks for the screens made in code. All sizes are in a 1920 x 1080 space that always fits the window.
public static class UIKit
{
    public static readonly Color Ink = new Color32(62, 44, 36, 255), Paper = new Color32(243, 230, 203, 255),
        Wood = new Color32(122, 81, 56, 255), Dark = new Color32(38, 27, 30, 255), Accent = new Color32(156, 59, 50, 255),
        Green = new Color32(76, 111, 105, 255), Glow = new Color32(255, 222, 130, 255), Clear = new Color(0, 0, 0, 0);

    public static Canvas Canvas(string name, int order, Transform parent = null)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        if (parent != null) go.transform.SetParent(parent, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return canvas;
    }

    //Anchored to one point of the parent (0..1), measured from there
    public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        return rect;
    }

    public static RectTransform Fill(RectTransform rect, float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
        return rect;
    }

    public static readonly Vector2 Center = new Vector2(.5f, .5f), TopLeft = new Vector2(0, 1), TopRight = new Vector2(1, 1),
        Top = new Vector2(.5f, 1), Bottom = new Vector2(.5f, 0), BottomLeft = Vector2.zero, BottomRight = new Vector2(1, 0);

    public static Image Box(RectTransform rect, Color color, Sprite sprite = null, bool blocks = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.type = sprite != null && sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = blocks;
        return image;
    }

    public static Image Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        Image image = Box(Rect(parent, name, anchor, pos, size), Color.white, GameTheme.Get.panel, true);
        image.pixelsPerUnitMultiplier = 0.6f;
        return image;
    }

    public static RawImage Pic(RectTransform rect, string resource)
    {
        var image = rect.gameObject.AddComponent<RawImage>();
        image.texture = Resources.Load<Texture2D>(resource);
        image.raycastTarget = false;
        if (image.texture == null) Debug.LogError("Picture not found: Resources/" + resource);
        return image;
    }

    public static TMP_Text Text(RectTransform rect, string text, float size, Color color,
                                TextAlignmentOptions align = TextAlignmentOptions.Center, float minSize = 0)
    {
        var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = GameTheme.Get.font;
        tmp.text = Loc.T(text);
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.raycastTarget = false;
        if (minSize > 0)
        {
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = minSize;
            tmp.fontSizeMax = size;
        }
        return tmp;
    }

    public static Button Button(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, UnityAction onClick, float fontSize = 32)
    {
        RectTransform rect = Rect(parent, "Button " + label, anchor, pos, size);
        Button button = Clickable(rect, Box(rect, Color.white, GameTheme.Get.button, true), onClick);
        Text(Fill(Rect(rect, "Label", Center, Vector2.zero, Vector2.zero), 18, 6, 18, 6), label, fontSize, Paper, TextAlignmentOptions.Center, 16);
        return button;
    }

    public static Button Clickable(RectTransform rect, Graphic target, UnityAction onClick)
    {
        target.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = target;
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(.92f, .92f, .92f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = new Color(1f, .93f, .72f);
        colors.pressedColor = new Color(.75f, .72f, .68f);
        colors.disabledColor = new Color(.6f, .6f, .6f, .55f);
        colors.fadeDuration = .08f;
        button.colors = colors;
        button.onClick.AddListener(() => Sfx.Play("sfx_click"));
        button.onClick.AddListener(onClick);
        return button;
    }

    public static Button Close(Transform panel, UnityAction onClick)
    {
        RectTransform rect = Rect(panel, "Close", TopRight, new Vector2(-18, -18), new Vector2(64, 64));
        Image image = Box(rect, Color.white, GameTheme.Get.closeButton, true);
        image.preserveAspect = true;
        return Clickable(rect, image, onClick);
    }

    public static void Select(Button button)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button != null ? button.gameObject : null);
    }

    public static void Empty(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            child.gameObject.SetActive(false); //Gone for this frame's layout and clicks too
            Object.Destroy(child.gameObject);
        }
    }

    public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
}
