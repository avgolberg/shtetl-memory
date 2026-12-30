using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//Main menu, pause menu, settings, credits and the yes/no question. One canvas, one page at a time.
public class MainMenu : MonoBehaviour
{
    public static MainMenu Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.canvas != null && Instance.canvas.gameObject.activeSelf;

    Canvas canvas;
    RectTransform art, page;
    readonly RectTransform[] layers = new RectTransform[4];
    Image dim;
    Action back;
    int openedFrame;
    Coroutine roll;

    void Awake()
    {
        Instance = this;
        canvas = UIKit.Canvas("Main Menu", 70, transform);
        dim = UIKit.Box(UIKit.Fill(UIKit.Rect(canvas.transform, "Dim", UIKit.Center, Vector2.zero, Vector2.zero)), Color.black, null, true);
        art = UIKit.Rect(canvas.transform, "Art", UIKit.Center, Vector2.zero, new Vector2(1920, 1080));
        art.gameObject.AddComponent<RectMask2D>();
        string[] names = { "bg", "back", "mid", "front" };
        for (int i = 0; i < 4; i++)
        {
            layers[i] = UIKit.Rect(art, names[i], UIKit.Center, Vector2.zero, new Vector2(1920, 1080));
            UIKit.Pic(layers[i], "Story/Papercuts/menu_" + names[i]);
        }
        page = UIKit.Fill(UIKit.Rect(canvas.transform, "Page", UIKit.Center, Vector2.zero, Vector2.zero));
        canvas.gameObject.SetActive(false);
    }

    void Begin(bool withArt, Action onBack)
    {
        if (roll != null) StopCoroutine(roll);
        roll = null;
        if (!canvas.gameObject.activeSelf) PauseController.SetPause(true);
        canvas.gameObject.SetActive(true);
        openedFrame = Time.frameCount;
        UIKit.Empty(page);
        art.gameObject.SetActive(withArt);
        dim.color = withArt ? new Color32(30, 21, 24, 255) : new Color(.08f, .05f, .06f, .78f);
        back = onBack;
    }

    void Leave()
    {
        canvas.gameObject.SetActive(false);
        PauseController.SetPause(false);
    }

    Button MenuButton(string label, int row, UnityEngine.Events.UnityAction action) =>
        UIKit.Button(page, label, UIKit.Center, new Vector2(-520, 60 - row * 98), new Vector2(460, 82), action, 38);

    // ---------- Main menu ----------

    public void Show()
    {
        Begin(true, null);
        SoundEffectManager.PlayMusic(Sfx.Clip("mus_memory"), .35f, 1f);
        UIKit.Text(UIKit.Rect(page, "Title", UIKit.Center, new Vector2(-520, 330), new Vector2(900, 130)), "Shtetl Memory", 104, UIKit.Ink);
        UIKit.Pic(UIKit.Rect(page, "Ornament", UIKit.Center, new Vector2(-520, 236), new Vector2(560, 72)), "Story/UI/ornament");
        UIKit.Text(UIKit.Rect(page, "Line", UIKit.Center, new Vector2(-520, 172), new Vector2(760, 50)), "A house, a letter, a name nobody told me", 32, UIKit.Wood);
        bool started = SaveController.Instance.HasSeenIntro;
        int row = 0;
        Button first = null;
        if (started) first = MenuButton("Continue", row++, () => { Leave(); GameFlow.Instance.Begin(); });
        Button fresh = MenuButton("New Game", row++, () =>
        {
            if (!started) { Leave(); GameFlow.Instance.Begin(); return; }
            Ask("Start again from the beginning? Your current game will be replaced.", "New Game", GameFlow.Instance.NewGame, "Back", Show);
        });
        MenuButton("Settings", row++, () => ShowSettings(Show));
        MenuButton("Credits", row++, () => ShowCredits(false));
        MenuButton("Quit", row, Application.Quit);
        UIKit.Text(UIKit.Rect(page, "Version", UIKit.BottomRight, new Vector2(-70, 60), new Vector2(400, 30)), "Version " + Application.version, 20, UIKit.Paper, TextAlignmentOptions.Right);
        UIKit.Select(first != null ? first : fresh);
    }

    // ---------- Pause ----------

    public void ShowPause()
    {
        Begin(false, Leave);
        Transform panel = UIKit.Panel(page, "Panel", UIKit.Center, Vector2.zero, new Vector2(640, 640)).transform;
        UIKit.Text(UIKit.Rect(panel, "Title", UIKit.Top, new Vector2(0, -46), new Vector2(560, 80)), "Paused", 60, UIKit.Ink);
        Button first = UIKit.Button(panel, "Resume", UIKit.Top, new Vector2(0, -160), new Vector2(440, 82), Leave, 36);
        UIKit.Button(panel, "Settings", UIKit.Top, new Vector2(0, -262), new Vector2(440, 82), () => ShowSettings(ShowPause), 36);
        UIKit.Button(panel, "Save and go to menu", UIKit.Top, new Vector2(0, -364), new Vector2(440, 82), () => { SaveController.Instance.SaveGame(); GameFlow.Reload(); }, 32);
        UIKit.Button(panel, "Save and quit", UIKit.Top, new Vector2(0, -466), new Vector2(440, 82), () => { SaveController.Instance.SaveGame(); Application.Quit(); }, 36);
        UIKit.Select(first);
    }

    // ---------- Settings ----------

    void ShowSettings(Action from)
    {
        Begin(from == Show, from);
        Transform panel = UIKit.Panel(page, "Panel", UIKit.Center, Vector2.zero, new Vector2(1000, 800)).transform;
        UIKit.Text(UIKit.Rect(panel, "Title", UIKit.Top, new Vector2(0, -44), new Vector2(700, 80)), "Settings", 60, UIKit.Ink);
        Step(panel, "Music", 0, () => Percent(SoundEffectManager.MusicVolume), d => SoundEffectManager.ChangeVolumes(0, d * .1f));
        Step(panel, "Sounds", 1, () => Percent(SoundEffectManager.SFXVolume), d => { SoundEffectManager.ChangeVolumes(d * .1f, 0); Sfx.Play("sfx_page"); });
        Step(panel, "Text speed", 2, () => Loc.T(Prefs.SpeedNames[Prefs.TextSpeed]), d => Prefs.TextSpeed += d);
        Step(panel, "Talk moves on by itself", 3, () => Loc.T(Prefs.AutoContinue ? "On" : "Off"), d => Prefs.AutoContinue = !Prefs.AutoContinue);
        Step(panel, "Full screen", 4, () => Loc.T(Screen.fullScreen ? "On" : "Off"), d => Screen.fullScreen = !Screen.fullScreen);
        UIKit.Select(UIKit.Button(panel, "Back", UIKit.Bottom, new Vector2(0, 50), new Vector2(340, 82), () => from(), 36));
    }

    static string Percent(float value) => Mathf.RoundToInt(value * 100) + " %";

    static void Step(Transform panel, string label, int row, Func<string> value, Action<int> change)
    {
        float y = -160 - row * 96;
        UIKit.Text(UIKit.Rect(panel, label, UIKit.TopLeft, new Vector2(90, y), new Vector2(430, 72)), label, 34, UIKit.Ink, TextAlignmentOptions.Left, 24);
        TMP_Text shown = UIKit.Text(UIKit.Rect(panel, label + " value", UIKit.TopRight, new Vector2(-170, y), new Vector2(210, 72)), value(), 34, UIKit.Accent);
        void Go(int d) { change(d); shown.text = value(); }
        UIKit.Button(panel, "-", UIKit.TopRight, new Vector2(-385, y), new Vector2(72, 72), () => Go(-1), 40).name = label + " less";
        UIKit.Button(panel, "+", UIKit.TopRight, new Vector2(-90, y), new Vector2(72, 72), () => Go(1), 40).name = label + " more";
    }

    void Update()
    {
        if (!IsOpen) return;
        for (int i = 0; i < 4; i++)
        {
            layers[i].anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * .2f) * i * 7f, 0);
            layers[i].localScale = Vector3.one * (1f + i * .009f); //Wide enough to cover the edges while it sways
        }
        if (back != null && Time.frameCount > openedFrame && Keyboard.current?.escapeKey.wasPressedThisFrame == true) back();
    }

    // ---------- Question ----------

    public void Ask(string question, string yes, Action onYes, string no, Action onNo = null)
    {
        Begin(false, onNo ?? Leave);
        Transform panel = UIKit.Panel(page, "Panel", UIKit.Center, Vector2.zero, new Vector2(1000, 460)).transform;
        UIKit.Text(UIKit.Rect(panel, "Question", UIKit.Top, new Vector2(0, -60), new Vector2(860, 210)), question, 40, UIKit.Ink, TextAlignmentOptions.Center, 26);
        UIKit.Button(panel, yes, UIKit.Bottom, new Vector2(-210, 60), new Vector2(380, 88), () => { Leave(); onYes(); }, 36);
        UIKit.Select(UIKit.Button(panel, no, UIKit.Bottom, new Vector2(210, 60), new Vector2(380, 88), () => back(), 36));
    }

    // ---------- Credits ----------

    const string CreditsText =
        "<size=70>Shtetl Memory</size>\n\n" +
        "In memory of the Jewish communities of Ukraine's small towns,\nand of the neighbours who hid them.\n\n" +
        "<size=30>Ladanivka and its people are invented.\nWhat happened to them is not.</size>\n\n\n" +
        "<color=#ffde82>Idea, story and direction</color>\nAlyona Berezorutska\n\n" +
        "<color=#ffde82>Programming, added art, sound and music</color>\nmade with Claude (Anthropic)\n\n" +
        "<color=#ffde82>Characters</color>\nEasyChara, Casual Collection\n\n" +
        "<color=#ffde82>Village and nature art, interface</color>\nKenney (kenney.nl), CC0\n\n" +
        "<color=#ffde82>More music and sounds</color>\n\"First Light Particles\"\n\"Peaceful Theme\"\n\n" +
        "<color=#ffde82>Font</color>\nVeteran Typewriter\n\n" +
        "<color=#ffde82>Made with</color>\nUnity\n\n\n" +
        "Thank you for playing.\n\nAsk your grandparents one more question.";

    public void ShowCredits(bool afterEpilogue)
    {
        Action leave = afterEpilogue ? GameFlow.Reload : Show;
        Begin(false, leave);
        dim.color = new Color32(26, 18, 21, 255);
        TMP_Text text = UIKit.Text(UIKit.Rect(page, "Credits", UIKit.Top, Vector2.zero, new Vector2(1300, 2300)), CreditsText, 40, UIKit.Paper, TextAlignmentOptions.Top);
        UIKit.Select(UIKit.Button(page, "Back to menu", UIKit.BottomRight, new Vector2(-40, 40), new Vector2(320, 74), () => leave(), 30));
        roll = StartCoroutine(Roll(text.rectTransform));
    }

    static IEnumerator Roll(RectTransform text)
    {
        for (float y = -900; text != null; y += Time.unscaledDeltaTime * 62f)
        {
            text.anchoredPosition = new Vector2(0, Mathf.Min(y, 1240));
            yield return null;
        }
    }
}
