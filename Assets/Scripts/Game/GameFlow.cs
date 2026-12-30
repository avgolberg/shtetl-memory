using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

//The frame of the game: main menu → prologue → play → epilogue → credits, and the single-scene story pictures.
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance { get; private set; }
    static bool startAtOnce; //New Game reloads the scene and goes straight to the prologue

    //A talk, a popup, a mini-game or a story scene has the player's attention: other screens must not open
    public static bool Busy => PauseController.IsGamePaused || MainMenu.IsOpen || PaperTheatre.IsOpen ||
        GraveInfoUI.Instance != null && GraveInfoUI.Instance.IsOpen || Instance != null && Instance.Letter != null && Instance.Letter.IsPlaying;

    CinematicTextController letter;
    public CinematicTextController Letter => letter;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => startAtOnce = false;

    void Awake()
    {
        Instance = this;
        letter = FindFirstObjectByType<CinematicTextController>(FindObjectsInactive.Include);
    }

    void Start()
    {
        bool testing = false;
#if UNITY_EDITOR
        testing = !string.IsNullOrEmpty(UnityEditor.SessionState.GetString(SaveController.TestSavePathKey, "")) &&
                  !UnityEditor.SessionState.GetBool("Shtetl.TestWithMenu", false);
#endif
        if (startAtOnce || testing) Begin();
        else MainMenu.Instance.Show();
        startAtOnce = false;
    }

    //Said goodbye to Semen: the ending starts when the talk is over
    void Update()
    {
        if (Busy || !SaveController.Instance.HasFlag("go_home")) return;
        SaveController.Instance.ClearFlag("go_home");
        PlayEpilogue();
    }

    //Leaves the menu: the prologue the first time, otherwise straight on from the save
    public void Begin()
    {
        if (!SaveController.Instance.HasSeenIntro) StartCoroutine(Prologue());
        else PlayPlaceMusic();
    }

    public void NewGame()
    {
        SaveController.Instance.ResetSave();
        PlayerCharacterState.SelectedCharacter = PlayerCharacterType.Girl;
        startAtOnce = true;
        Reload();
    }

    public static void Reload()
    {
        PauseController.SetPause(false);
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public static void PlayPlaceMusic()
    {
        Location place = SaveController.Instance.CurrentLocation;
        if (place != null) SoundEffectManager.PlayMusic(place.MusicClip, place.MusicVolume, 1.5f);
    }

    public static string Hero => PlayerCharacterState.SelectedCharacter == PlayerCharacterType.Boy ? "boy" : "girl";

    // ---------- Prologue ----------

    IEnumerator Prologue()
    {
        PaperTheatre theatre = PaperTheatre.Instance;
        SoundEffectManager.PlayMusic(Sfx.Clip("mus_memory"), .4f, .5f);
        yield return theatre.Open();
        yield return theatre.Scene("habits");
        yield return theatre.Say(
            "My great-grandmother had her own small habits.",
            "She fasted a few days every year.",
            "In spring, she baked strange, flat bread.",
            "And she never mixed milk and meat.",
            "We never asked why.",
            "She didn't like talking about the past. And we didn't push.");
        theatre.StepBack(true);
        bool chosen = false;
        void Chosen() => chosen = true;
        CharacterSelectionUI.Chosen += Chosen;
        FindFirstObjectByType<CharacterSelectionUI>(FindObjectsInactive.Include).Show();
        while (!chosen) yield return null;
        CharacterSelectionUI.Chosen -= Chosen;
        theatre.StepBack(false);

        yield return theatre.Scene("farewell_" + Hero);
        yield return theatre.Say(
            "She passed away at the age of 94.",
            "I knew her well. Or at least, I thought I did.",
            "Who was she, really?",
            "And if I find the answers... who does that make me?");
        yield return theatre.Scene("box_" + Hero);
        yield return theatre.Say(
            "After she was gone, I found a box.",
            "Everything she never talked about was inside.");
        theatre.StepBack(true);
        bool found = false;
        FindFirstObjectByType<CinematicSequenceEvents>(FindObjectsInactive.Include).OpenBox(() => found = true);
        while (!found) yield return null;
        yield return null;
        yield return BoxContents();
        SaveController.Instance.MarkIntroSeen();
        theatre.StepBack(false);
        PlayPlaceMusic();
        yield return theatre.Close();
        StoryDirector.MarkVisited();
        Hud.Instance.ShowControls();
    }

    IEnumerator BoxContents()
    {
        var pages = new List<(string picture, string title, string text)>
        {
            ("@house", "A house", "On the back, in her hand: \"My home. Ladanivka.\" She never told us about a home there."),
            ("passport", "Her passport", "Faina Anatoliivna. Born in Ladanivka in 1922. That is the only name we ever knew."),
            ("prayerbook", "Prayer book", "An old book in letters I can't read. The corners are soft from her fingers."),
            ("candlesticks", "Candlesticks", "Two small candlesticks with old wax. I remember them. She lit them on Fridays and said nothing."),
            ("envelope", "Sealed letter", "A letter that was never sent. The same strange letters. I will not open it until I know who it is for."),
        };
        for (int i = 0; i < pages.Count; i++)
        {
            var page = pages[i];
            bool closed = false;
            Sprite sprite = page.picture == "@house" ? GameTheme.Get.housePhoto : Evidence.Picture(page.picture);
            GraveInfoUI.Instance.Show(sprite, page.title, page.text, () => closed = true, i < pages.Count - 1 ? "Next" : "Go", () => closed = true);
            Sfx.Play("sfx_page");
            while (!closed) yield return null;
            yield return null;
        }
    }

    // ---------- Market memories ----------

    public void ShowMemory(string art, string[] lines, string flag) => StartCoroutine(Memory(art, lines, flag));

    IEnumerator Memory(string art, string[] lines, string flag)
    {
        PaperTheatre theatre = PaperTheatre.Instance;
        theatre.AllowSkip(true);
        SoundEffectManager.PlayMusic(Sfx.Clip("mus_klezmer"), art == "women" || art == "tailor" ? .22f : .34f, .5f);
        yield return theatre.Open();
        yield return theatre.Scene(art);
        yield return theatre.Say(lines);
        PlayPlaceMusic();
        yield return theatre.Close();
        QuestController.Instance.CompleteObjective(flag);
        Sfx.Play("sfx_find");
    }

    // ---------- Epilogue ----------

    public void PlayEpilogue() => StartCoroutine(Epilogue());

    IEnumerator Epilogue()
    {
        SaveController save = SaveController.Instance;
        PaperTheatre theatre = PaperTheatre.Instance;
        theatre.AllowSkip(true);
        SoundEffectManager.PlayMusic(Sfx.Clip("mus_memory"), .42f, .8f);
        yield return theatre.Open();
        yield return theatre.Scene("childhood");
        yield return theatre.Say(Only(
            "Feiga Shapiro was born in Ladanivka in 1922.",
            "Her father Natan was a tailor. Their home had flowers under the windows.",
            save.HasFlag("kashrut_known") ? "On Fridays the pot was full, and milk was never near the meat." : null,
            save.HasFlag("memory_friday") ? "Before every Shabbat, her mother bought fish at the market." : null,
            save.HasFlag("wall_told") ? "One square of the wall stayed bare, to remember Jerusalem." : null,
            save.HasFlag("prof_saw_vytynanka") ? "For Shavuot, paper roses bloomed in the windows." : null,
            save.HasFlag("mikvah_known") ? "Women walked to the river house, and came back with wet hair." : null,
            "She learned to read and write at the Jewish school."));
        yield return theatre.Scene("war");
        yield return theatre.Say(Only(
            "Her father died in the last winter before the war.",
            "Her mother sent her to a friend's family for a few weeks.",
            "Those few weeks saved her life.",
            "Petro's family hid her for three years, in a house and in a cellar.",
            save.HasFlag("petro_told") ? "\"If anyone found her, they would all die. They knew that,\" his grandson told me." : null,
            "Her mother, her brothers, her friends were murdered with the Jews of the town."));
        yield return theatre.Scene("hospital");
        yield return theatre.Say(
            "After the war she worked in a hospital.",
            "She was twenty-two. In her papers she was now Faina.",
            "She had answered to that name for so long.");
        yield return theatre.Scene("newlife");
        yield return theatre.Say(
            "She married. She had a daughter.",
            "She sang while she sewed, but she never told anyone where the songs came from.");
        yield return theatre.Scene("silence");
        yield return theatre.Say(Only(
            "And on some days she would disappear into herself.",
            "She fasted. She lit two candles. She baked flat bread in spring.",
            "She never explained. She only kept doing it.",
            save.HasFlag("semen_is_s") ? "Semen says his mother was the same. The whole street was silent in the same way." : null,
            "It was not a strange habit. It was everything she had left."));
        theatre.AllowSkip(false);
        yield return theatre.Scene("candles");
        yield return theatre.Say("It is Friday evening. I put her candlesticks on the table.", "Light the candles.");
        yield return theatre.HideCaption();
        yield return LightCandles(theatre.Overlay);
        yield return theatre.Say(Only(
            "For Feiga. For Natan. For all who have nobody left to say their names.",
            save.HasAllFlags("memory_tailor,memory_klezmer,memory_friday,memory_peddler,memory_women") ? "For the tailor and the fiddler, the peddler and the women by the well." : null,
            "I was looking for my great-grandmother.",
            "I found a father, a street, a school, a song.",
            "She was silent so that she could have a normal life.",
            "Now I look at my own life in a different way.",
            "I want to find the Jewish community in the town where I live.",
            "The traditions she kept in secret can live on in the open.",
            "This is my story now. I will keep it, and I will pass it on.",
            "I will start with her name.",
            "Feiga."));
        save.SetFlag("epilogue_seen");
        save.SaveGame();
        yield return theatre.Close();
        MainMenu.Instance.ShowCredits(true);
    }

    static string[] Only(params string[] lines) => System.Array.FindAll(lines, l => l != null);

    //Wicks on the "candles" papercut, measured from its centre
    static readonly Vector2[] Wicks = { new Vector2(-100, 116), new Vector2(100, 116) };

    IEnumerator LightCandles(RectTransform overlay)
    {
        int lit = 0;
        var buttons = new List<Button>();
        foreach (Vector2 wick in Wicks)
        {
            RectTransform spot = UIKit.Rect(overlay, "Candle", UIKit.Center, wick + new Vector2(0, -30), new Vector2(170, 330));
            Image area = UIKit.Box(spot, UIKit.Clear, null, true);
            RectTransform glow = UIKit.Rect(spot, "Glow", UIKit.Center, new Vector2(0, 62), new Vector2(520, 520));
            RawImage glowImage = UIKit.Pic(glow, "Story/UI/glow");
            glowImage.color = new Color(1f, .85f, .5f, .22f);
            RectTransform flame = UIKit.Rect(spot, "Flame", UIKit.Center, new Vector2(0, 62), new Vector2(46, 92));
            RawImage flameImage = UIKit.Pic(flame, "Story/UI/flame");
            flame.gameObject.SetActive(false);
            Button button = null;
            button = UIKit.Clickable(spot, area, () =>
            {
                button.interactable = false;
                flame.gameObject.SetActive(true);
                Sfx.Play("sfx_match");
                StartCoroutine(Burn(flameImage, glowImage));
                lit++;
                UIKit.Select(buttons.Find(b => b.interactable));
            });
            buttons.Add(button);
        }
        UIKit.Select(buttons[0]);
        while (lit < Wicks.Length) yield return null;
        yield return new WaitForSecondsRealtime(1.6f);
    }

    static IEnumerator Burn(RawImage flame, RawImage glow)
    {
        for (float t = 0; flame != null; t += Time.unscaledDeltaTime)
        {
            float flicker = .9f + .1f * Mathf.PerlinNoise(t * 5f, flame.GetInstanceID() % 97);
            flame.rectTransform.localScale = new Vector3(flicker, Mathf.Min(1f, t * 2f) * (1.9f - flicker), 1f);
            glow.color = new Color(1f, .82f, .45f, Mathf.Min(.75f, .22f + t * .5f) * flicker);
            yield return null;
        }
    }
}
