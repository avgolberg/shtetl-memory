using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//The past, told as a layered papercut: four paper layers that drift apart a little, with captions below.
//Used by the prologue, the market memories and the epilogue. Run its coroutines from GameFlow.
public class PaperTheatre : MonoBehaviour
{
    static readonly string[] Layers = { "bg", "back", "mid", "front" };
    static readonly float[] Depth = { 0f, 7f, 18f, 34f };

    public static PaperTheatre Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.open;

    Canvas canvas;
    CanvasGroup group, picture, captionGroup;
    readonly RectTransform[] layers = new RectTransform[4];
    readonly RawImage[] images = new RawImage[4];
    TMP_Text caption, hint;
    Button skipButton;
    RectTransform overlay;
    bool open, skipping, advance, typing;
    float sceneTime;
    public RectTransform Overlay => overlay; //Extra objects on the picture (the candle flames)
    public bool WaitingForPlayer { get; private set; }

    void Awake()
    {
        Instance = this;
        canvas = UIKit.Canvas("Paper Theatre", 60, transform);
        group = canvas.GetComponent<CanvasGroup>();
        UIKit.Box(UIKit.Fill(UIKit.Rect(canvas.transform, "Black", UIKit.Center, Vector2.zero, Vector2.zero)), new Color32(20, 14, 16, 255), null, true);
        RectTransform stage = UIKit.Rect(canvas.transform, "Stage", UIKit.Center, Vector2.zero, new Vector2(1920, 1080));
        stage.gameObject.AddComponent<RectMask2D>();
        picture = stage.gameObject.AddComponent<CanvasGroup>();
        for (int i = 0; i < 4; i++)
        {
            layers[i] = UIKit.Rect(stage, "Layer " + Layers[i], UIKit.Center, Vector2.zero, new Vector2(1920, 1080));
            images[i] = layers[i].gameObject.AddComponent<RawImage>();
            images[i].raycastTarget = false;
        }
        overlay = UIKit.Rect(layers[3], "Overlay", UIKit.Center, Vector2.zero, new Vector2(1920, 1080));

        RectTransform band = UIKit.Rect(canvas.transform, "Caption", UIKit.Bottom, new Vector2(0, 34), new Vector2(1420, 142));
        UIKit.Box(band, new Color32(28, 19, 22, 225));
        captionGroup = band.gameObject.AddComponent<CanvasGroup>();
        captionGroup.blocksRaycasts = false;
        caption = UIKit.Text(UIKit.Fill(UIKit.Rect(band, "Text", UIKit.Center, Vector2.zero, Vector2.zero), 50, 18, 50, 18), "", 42, UIKit.Paper, TextAlignmentOptions.Center, 28);
        hint = UIKit.Text(UIKit.Rect(band, "Hint", UIKit.BottomRight, new Vector2(-18, 8), new Vector2(420, 30)), "Click or press Space", 20, new Color(1, .95f, .85f, .6f), TextAlignmentOptions.Right);
        skipButton = UIKit.Button(canvas.transform, "Skip", UIKit.TopRight, new Vector2(-40, -40), new Vector2(170, 62), () => skipping = advance = true, 28);
        canvas.gameObject.SetActive(false);
    }

    public IEnumerator Open()
    {
        open = true;
        skipping = advance = false;
        PauseController.SetPause(true);
        canvas.gameObject.SetActive(true);
        UIKit.Empty(overlay);
        picture.alpha = captionGroup.alpha = 0;
        group.blocksRaycasts = true;
        yield return Fade(group, 1, .7f);
    }

    public IEnumerator Close()
    {
        yield return Fade(group, 0, .8f);
        canvas.gameObject.SetActive(false);
        open = false;
        PauseController.SetPause(false);
    }

    //Leaves only black behind other screens (the character choice, the memory box)
    public void StepBack(bool back)
    {
        canvas.sortingOrder = back ? -5 : 60;
        picture.alpha = back ? 0 : picture.alpha;
        captionGroup.alpha = 0;
        skipButton.gameObject.SetActive(!back);
        if (!back) skipping = false;
    }

    //False: no skip button (short scenes that the player asked for keep it)
    public void AllowSkip(bool allow) { skipButton.gameObject.SetActive(allow); skipping = false; }

    public IEnumerator Scene(string art)
    {
        if (skipping) yield break;
        yield return Fade(captionGroup, 0, .2f);
        yield return Fade(picture, 0, .45f);
        for (int i = 0; i < 4; i++)
        {
            images[i].texture = Resources.Load<Texture2D>($"Story/Papercuts/{art}_{Layers[i]}");
            if (images[i].texture == null) Debug.LogError($"Papercut layer not found: {art}_{Layers[i]}");
        }
        sceneTime = 0;
        Sfx.Play("sfx_paper_open");
        yield return Fade(picture, 1, .9f);
    }

    public IEnumerator Say(params string[] lines)
    {
        foreach (string line in lines)
        {
            if (skipping) yield break;
            string text = Loc.T(line);
            caption.text = text;
            caption.maxVisibleCharacters = 0;
            hint.alpha = 0;
            if (captionGroup.alpha < 1) yield return Fade(captionGroup, 1, .25f);
            typing = true;
            advance = false;
            float shown = 0;
            while (shown < text.Length && !advance)
            {
                shown += Prefs.TypingFactor <= 0 ? text.Length : Time.unscaledDeltaTime / (.034f * Prefs.TypingFactor);
                caption.maxVisibleCharacters = Mathf.FloorToInt(shown);
                yield return null;
            }
            caption.maxVisibleCharacters = int.MaxValue;
            typing = advance = false;
            WaitingForPlayer = true;
            for (float t = 0; !advance; t += Time.unscaledDeltaTime)
            {
                hint.alpha = Mathf.Clamp01(t - 1.2f) * .7f;
                yield return null;
            }
            WaitingForPlayer = advance = false;
        }
    }

    public IEnumerator HideCaption() { yield return Fade(captionGroup, 0, .3f); }

    void Update()
    {
        if (!open || canvas.sortingOrder < 0) return;
        sceneTime += Time.unscaledDeltaTime;
        Vector2 mouse = Mouse.current != null ? Mouse.current.position.ReadValue() : new Vector2(Screen.width, Screen.height) / 2f;
        Vector2 look = new Vector2(Mathf.Clamp(mouse.x / Screen.width - .5f, -.5f, .5f), Mathf.Clamp(mouse.y / Screen.height - .5f, -.5f, .5f));
        for (int i = 0; i < 4; i++)
        {
            Vector2 target = new Vector2(Mathf.Sin(sceneTime * .22f) * .6f - look.x, -look.y * .35f) * Depth[i];
            layers[i].anchoredPosition = Vector2.Lerp(layers[i].anchoredPosition, target, 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime));
            layers[i].localScale = Vector3.one * (1f + Depth[i] * .0021f + Mathf.Min(sceneTime, 40f) * Depth[i] * .00003f);
        }
        bool overButton = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject() && PointerOnSkip(mouse);
        if (Mouse.current?.leftButton.wasPressedThisFrame == true && !overButton || Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
            Keyboard.current?.enterKey.wasPressedThisFrame == true || Gamepad.current?.buttonSouth.wasPressedThisFrame == true)
            advance = true;
    }

    bool PointerOnSkip(Vector2 mouse) =>
        skipButton.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)skipButton.transform, mouse, null);

    static IEnumerator Fade(CanvasGroup target, float to, float seconds)
    {
        float from = target.alpha;
        for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
        {
            target.alpha = Mathf.Lerp(from, to, t / seconds);
            yield return null;
        }
        target.alpha = to;
    }
}
