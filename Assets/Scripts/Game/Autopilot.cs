#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

//Development builds only: plays the game by itself, from the main menu to the credits, as a player would:
//it holds the walking keys, presses E next to things and clicks only what is really on top of the screen.
//  ShtetlMemory.exe -autopilot full|short|girl|early -shots <folder> [-speed 4] [-frames]
//Writes <folder>/result.txt ("PASS" or "FAIL: reason"), log.txt and numbered screenshots, then quits.
public class Autopilot : MonoBehaviour
{
    static string route, folder;
    static float speed = 4f;
    static bool frames;
    readonly List<string> report = new();
    readonly HashSet<string> pressed = new();
    int shot, errors;
    float started, stepStarted;
    string step = "start";
    bool finished;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Launch()
    {
        string[] args = Environment.GetCommandLineArgs();
        string Arg(string name) { int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        route = Arg("-autopilot");
        if (route == null) return;
        folder = Arg("-shots") ?? Path.Combine(Application.persistentDataPath, "autopilot");
        if (Arg("-speed") != null) speed = float.Parse(Arg("-speed"), System.Globalization.CultureInfo.InvariantCulture);
        frames = args.Contains("-frames");
        Directory.CreateDirectory(folder);
        var go = new GameObject("Autopilot");
        DontDestroyOnLoad(go);
        go.AddComponent<Autopilot>();
    }

    void Awake()
    {
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Application.logMessageReceived += OnLog;
        started = stepStarted = Time.realtimeSinceStartup;
        StartCoroutine(Guarded(Play()));
        if (frames) StartCoroutine(Film());
    }

    void OnLog(string text, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        errors++;
        report.Add($"ERROR during '{step}': {text}\n{stack}");
    }

    IEnumerator Film()
    {
        Directory.CreateDirectory(Path.Combine(folder, "film"));
        for (int i = 0; !finished; i++)
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "film", $"{i:00000}.png"));
            yield return new WaitForSecondsRealtime(.2f);
        }
    }

    // ---------- Running and reporting ----------

    IEnumerator Guarded(IEnumerator routine)
    {
        var stack = new Stack<IEnumerator>();
        stack.Push(routine);
        while (stack.Count > 0)
        {
            object current = null;
            string failure = null;
            try
            {
                if (Time.realtimeSinceStartup - stepStarted > 120f) throw new Exception("step took more than 120 s");
                if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                current = stack.Peek().Current;
            }
            catch (Exception e) { failure = $"FAIL: {step}: {e.Message}\n{e.StackTrace}"; }
            if (failure != null)
            {
                yield return Shot("FAILED");
                Finish(failure);
                yield break;
            }
            if (current is IEnumerator inner) stack.Push(inner);
            else yield return current;
        }
        Finish(errors == 0 ? "PASS" : $"FAIL: {errors} logged errors");
    }

    void Finish(string result)
    {
        finished = true;
        report.Add($"Finished after {Time.realtimeSinceStartup - started:0} s");
        File.WriteAllLines(Path.Combine(folder, "log.txt"), report);
        File.WriteAllText(Path.Combine(folder, "result.txt"), result);
        Debug.Log("[autopilot] " + result);
        Application.Quit(result == "PASS" ? 0 : 1);
    }

    void Step(string name)
    {
        report.Add($"{Time.realtimeSinceStartup - started,6:0.0} s  {name}  (fps {1f / Mathf.Max(.0001f, Time.smoothDeltaTime) * Time.timeScale:0})");
        step = name;
        stepStarted = Time.realtimeSinceStartup;
        File.WriteAllLines(Path.Combine(folder, "log.txt"), report);
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{shot++:00}_{name}.png"));
        yield return null;
        yield return null;
    }

    static void Check(bool ok, string what) { if (!ok) throw new Exception(what); }

    IEnumerator Until(Func<bool> done, string what, float seconds = 20f)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!done())
        {
            Check(Time.realtimeSinceStartup < end, "waited too long for: " + what);
            yield return null;
        }
    }

    static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }

    // ---------- Keys and mouse ----------

    readonly HashSet<Key> held = new();
    void Send() => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(held.ToArray()));

    IEnumerator Press(Key key)
    {
        held.Add(key);
        Send();
        yield return null;
        yield return null;
        held.Remove(key);
        Send();
        yield return null;
        yield return null;
    }

    //Clicks an interface element, and fails if something else covers it or it is off the screen
    IEnumerator Click(Component target)
    {
        yield return null;
        var rect = (RectTransform)target.transform;
        Vector2 at = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        Check(at.x > 0 && at.y > 0 && at.x < Screen.width && at.y < Screen.height, $"{target.name} is outside the screen at {at}");
        var data = new PointerEventData(EventSystem.current) { position = at, button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        Check(hits.Count > 0, $"nothing can be clicked at {target.name}");
        Check(hits[0].gameObject.transform.IsChildOf(target.transform), $"{target.name} is covered by {hits[0].gameObject.name}");
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, data, ExecuteEvents.pointerClickHandler);
        yield return null;
    }

    static Button FindButton(string label) =>
        FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .FirstOrDefault(b => b.IsInteractable() && (b.name == label || b.GetComponentsInChildren<TMP_Text>().Any(t => t.text == label)));

    IEnumerator ClickButton(string label)
    {
        yield return Until(() => FindButton(label) != null, "button " + label);
        yield return Click(FindButton(label));
    }

    // ---------- Walking and using ----------

    static Transform Player => PlayerMovement.Current.transform;
    static bool Flag(string f) => SaveController.Instance.HasFlag(f);
    static string Here => SaveController.Instance.CurrentLocation.LocationID;

    IEnumerator WalkTo(float x, float near = .8f)
    {
        yield return Until(() => !GameFlow.Busy, "being free to walk");
        Time.timeScale = speed;
        float lastX = Player.position.x, stuck = Time.realtimeSinceStartup;
        while (Mathf.Abs(Player.position.x - x) > near)
        {
            float distance = Mathf.Abs(Player.position.x - x);
            held.Clear();
            held.Add(Player.position.x < x ? Key.D : Key.A);
            if (distance > 12) held.Add(Key.LeftShift);
            Send();
            if (distance < 5) Time.timeScale = 1;
            if (Mathf.Abs(Player.position.x - lastX) > .3f) { lastX = Player.position.x; stuck = Time.realtimeSinceStartup; }
            if (distance < 4 && Time.realtimeSinceStartup - stuck > .8f) break; //A wall next to the thing: close enough for a player
            Check(Time.realtimeSinceStartup - stuck < 6, $"stuck at {Player.position} in place {Here} on the way to x {x:0.#}");
            yield return null;
        }
        held.Clear();
        Send();
        Time.timeScale = 1;
        yield return Wait(.35f);
    }

    //Walks to a thing and presses E. Fails if E reaches something else.
    IEnumerator Use(Component thing, Func<bool> worked, string what)
    {
        yield return WalkTo(thing.GetComponent<Collider2D>() != null ? thing.GetComponent<Collider2D>().bounds.center.x : thing.transform.position.x);
        for (int i = 0; i < 4 && !worked(); i++)
        {
            yield return Press(Key.E);
            yield return Wait(.25f);
            if (!worked() && !GameFlow.Busy) yield return WalkTo(thing.transform.position.x, .4f);
        }
        Check(worked(), $"E next to {thing.name} at {thing.transform.position} didn't work: {what}; player at {Player.position}, busy {GameFlow.Busy}, " +
            $"icon {FindFirstObjectByType<InteractionDetector>().interactionIcon.activeSelf}, scheme {FindFirstObjectByType<PlayerInput>().currentControlScheme}, talking {DialogueController.Instance.ActiveNPC?.npcId}");
    }

    static T Named<T>(string name) where T : Component
    {
        T found = FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(c => c.name == name);
        Check(found != null, $"{typeof(T).Name} '{name}' not found");
        return found;
    }

    IEnumerator Road(string name, string to)
    {
        Step($"{name} → {to}");
        yield return Use(Named<MapTransition>(name), () => PauseController.IsGamePaused || Here == to, "road");
        yield return Until(() => Here == to && !GameFlow.Busy, "arriving in " + to);
        yield return Wait(.5f);
        yield return Shot("place_" + to);
    }

    IEnumerator Travel(string title, string to)
    {
        Step("map → " + title);
        yield return Until(() => !GameFlow.Busy, "map");
        yield return Press(Key.M);
        Check(TownMap.Instance.IsOpen, "the map didn't open");
        yield return Wait(.2f);
        if (pressed.Add("map")) yield return Shot("map");
        yield return ClickButton("Pin " + title);
        yield return Until(() => Here == to && !GameFlow.Busy, "travelling to " + title);
        yield return Wait(.5f);
    }

    //Talks with Space and clicks; stops when the talk is over
    IEnumerator Talk(string npcId, params string[] answers)
    {
        Step($"talk to {npcId}: {string.Join(" | ", answers)}");
        NPC npc = FindObjectsByType<NPC>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Single(n => n.npcId == npcId);
        int next = 0;
        bool pictured = false;
        do //An answer usually ends the talk: the player comes back for the next question
        {
        int before = next;
        yield return Use(npc, () => DialogueController.Instance.ActiveNPC == npc, "talk");
        while (DialogueController.Instance.ActiveNPC == npc)
        {
            Button[] buttons = DialogueController.Instance.choiceContainer.GetComponentsInChildren<Button>(false);
            if (buttons.Length > 0)
            {
                yield return Wait(.25f); //The panel slides up
                if (!pictured) { pictured = true; yield return Shot("talk_" + npcId.Replace(" ", "")); }
                string wanted = next < answers.Length ? answers[next] : "Goodbye.";
                Button pick = buttons.FirstOrDefault(b => b.GetComponentInChildren<TMP_Text>().text == wanted);
                Check(pick != null, $"'{wanted}' isn't offered: {string.Join(" | ", buttons.Select(b => b.GetComponentInChildren<TMP_Text>().text))}");
                next++;
                yield return Click(pick);
            }
            else yield return Press(Key.Space);
        }
        if (next == before) break;
        yield return Wait(.2f);
        } while (next < answers.Length);
        Check(next >= answers.Length, $"the talk ended before '{(next < answers.Length ? answers[next] : "")}'");
        yield return Wait(.2f);
    }

    IEnumerator Popups(string shotName = null, params string[] labels)
    {
        yield return Until(() => GraveInfoUI.Instance.IsOpen, "popup");
        yield return Wait(.2f);
        if (shotName != null) yield return Shot(shotName);
        for (int i = 0; GraveInfoUI.Instance.IsOpen; i++)
        {
            yield return Press(Key.E);
            yield return Wait(.15f);
            Check(i < 12, "a popup never closes");
        }
    }

    IEnumerator Theatre(string name)
    {
        yield return Until(() => PaperTheatre.IsOpen, "papercut scene " + name);
        yield return Until(() => PaperTheatre.Instance.WaitingForPlayer || Advance(), "caption", 25);
        yield return Shot("paper_" + name);
        while (PaperTheatre.IsOpen) yield return Press(Key.Space);
        bool Advance() => false;
    }

    IEnumerator SearchBook(string desk, string flag, string wrong, string right)
    {
        Step("search " + desk);
        yield return Use(Named<DocumentDesk>(desk), () => DocumentSearch.Instance.IsOpen, "book");
        yield return ClickButton("Row " + wrong);
        Check(!Flag(flag), "a wrong line was accepted");
        yield return Shot("book_" + flag);
        yield return ClickButton("Row " + right);
        Check(Flag(flag), "the right line wasn't accepted");
        yield return Shot("book_found_" + flag);
        yield return ClickButton("Close the book");
        yield return Wait(.4f);
    }

    IEnumerator Connect(string question, string a, string b, bool wrongFirst = false)
    {
        Step("connect " + question);
        yield return Until(() => !GameFlow.Busy, "board");
        yield return Press(Key.B);
        Check(EvidenceBoard.Instance.IsOpen, "the board didn't open");
        yield return ClickButton("Question " + question);
        if (wrongFirst)
        {
            yield return ClickButton("Card habits");
            yield return ClickButton("Card passport");
            Check(!Flag("board_" + question), "a wrong pair was accepted");
        }
        yield return ClickButton("Card " + a);
        yield return ClickButton("Card " + b);
        Check(Flag("board_" + question), "the right pair wasn't accepted");
        yield return Shot("board_" + question);
        yield return Press(Key.B);
        Check(!EvidenceBoard.Instance.IsOpen, "the board didn't close");
        yield return Wait(.3f);
    }

    // ---------- The routes ----------

    bool Full => route == "full";

    IEnumerator Play()
    {
        yield return Wait(1.5f);
        Prefs.Forced = 3;
        Step("main menu");
        Check(MainMenu.IsOpen, "no main menu");
        yield return Shot("menu");
        if (Full)
        {
            yield return ClickButton("Settings");
            yield return Wait(.2f);
            yield return Shot("settings");
            yield return ClickButton("Back");
        }
        //-from <n>: goes on from a save made at that part (parts/<n>.json of an earlier run)
        IEnumerator[] parts = { Prologue(), House(), route == "early" ? EarlyVisits() : null, HouseOfCulture(), Evidence1(), Grave(), Ending() };
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-from"), from = at >= 0 ? int.Parse(args[at + 1]) : 0;
        if (from > 0) { yield return ClickButton("Continue"); yield return Wait(.8f); }
        for (int i = from; i < parts.Length; i++)
        {
            if (i > 0)
            {
                SaveController.Instance.SaveGame();
                Directory.CreateDirectory(Path.Combine(folder, "parts"));
                File.Copy(args[Array.IndexOf(args, "-save") + 1], Path.Combine(folder, "parts", i + ".json"), true);
            }
            if (parts[i] != null) yield return parts[i];
        }
    }

    IEnumerator Prologue()
    {
        Step("prologue");
        yield return ClickButton("New Game");
        yield return Wait(.5f);
        if (MainMenu.IsOpen) yield return ClickButton("New Game"); //A save existed: confirm
        yield return Until(() => PaperTheatre.IsOpen, "prologue");
        yield return Until(() => PaperTheatre.Instance.WaitingForPlayer, "caption");
        yield return Shot("prologue");
        var choice = FindFirstObjectByType<CharacterSelectionUI>(FindObjectsInactive.Include);
        string hero = route == "girl" || route == "early" ? "SelectGirl" : "SelectBoy";
        Button Hero() => FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(b =>
            Enumerable.Range(0, b.onClick.GetPersistentEventCount()).Any(i => b.onClick.GetPersistentMethodName(i) == hero));
        while (Hero() == null) yield return Press(Key.Space);
        yield return Wait(.3f);
        yield return Shot("choose");
        yield return Click(Hero());
        if (route == "short") yield return ClickButton("Skip");
        Step("memory box");
        yield return BoxItems(true);
        for (int i = 0; i < 5; i++)
        {
            yield return Until(() => GraveInfoUI.Instance.IsOpen, "box page " + i);
            yield return Wait(.15f);
            yield return Shot("box_" + i);
            yield return Press(Key.E);
        }
        yield return Until(() => !GameFlow.Busy, "start of the game", 30);
        Check(SaveController.Instance.HasSeenIntro, "the prologue isn't remembered");
        Check(PlayerCharacterState.SelectedCharacter == (hero == "SelectBoy" ? PlayerCharacterType.Boy : PlayerCharacterType.Girl), "wrong character");
        yield return Wait(.8f);
        yield return Shot("forest");
    }

    //Hidden object windows: clicks every wanted thing (things may lie under others: those are dragged away by a player)
    IEnumerator BoxItems(bool throughPrologue)
    {
        HiddenObjectItem[] Items() => FindObjectsByType<HiddenObjectItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        while (Items().Length == 0) yield return throughPrologue ? Press(Key.Space) : null;
        yield return Wait(.5f);
        yield return Shot("hidden_objects");
        while (Items().Length > 0)
        {
            HiddenObjectItem item = Items()[0];
            var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(item.gameObject, data, ExecuteEvents.pointerClickHandler);
            yield return Wait(.2f);
        }
    }

    IEnumerator House()
    {
        if (route != "short")
        {
            yield return Talk("NPC Arnold", "Excuse me... is this the way to Ladanivka?");
            if (Full) yield return Talk("NPC Josh", "I’ll take a look.");
        }
        yield return Road("L1->L2 Waypoint", "2");
        yield return Talk("NPC Hisa Teacher", "Sorry. I'm looking for this house.", "It was my great-grandmother's.", "Sure!");
        Step("flowers");
        for (int guard = 0; guard < 40 && !FlowersDone(); guard++)
        {
            Item flower = FindObjectsByType<Item>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(i => i.itemId is >= 5 and <= 7 && i.GetComponentInParent<Canvas>() == null && Wanted(i.itemId))
                .OrderBy(i => Mathf.Abs(i.transform.position.x - Player.position.x)).FirstOrDefault();
            Check(flower != null, "no more flowers to pick");
            float x = flower.transform.position.x;
            yield return WalkTo(x, .5f);
            stepStarted = Time.realtimeSinceStartup;
            yield return Wait(.2f);
            if (flower != null) yield return WalkTo(x + 2.5f, .4f); //Through it
        }
        Check(FlowersDone(), "not enough flowers");
        yield return Talk("NPC Hisa Teacher", "I'll look for them.");
        Step("key box");
        MiniGameItem box = FindObjectsByType<MiniGameItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(m => m.name.StartsWith("Box"));
        yield return Use(box, () => FindObjectsByType<HiddenObjectItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length > 0, "key box");
        yield return BoxItems(false);
        yield return Until(() => !GameFlow.Busy, "closing the box");
        yield return Talk("NPC Hisa Teacher", "Thank you, Halyna!");
        yield return Road("Halyna House Door", "4");
        Step("chest of drawers");
        yield return Use(Named<MiniGameItem>("Chest of Drawers"), () => KeyButtons().Length > 0, "chest");
        yield return Shot("keys");
        while (KeyButtons().Length > 0 && !Flag("open_chest_of_drawers")) //Tries key after key
        {
            Button key = KeyButtons().FirstOrDefault(k => k.GetComponent<CanvasGroup>().interactable);
            if (key != null) yield return Click(key);
            yield return Wait(.3f);
        }
        yield return Popups("drawer");
        yield return Until(() => Flag("house_finds_seen"), "things in the drawer");
        yield return Road("House Interior Exit", "2");
        yield return Talk("NPC Hisa Teacher");
        Check(Evidence.Questions.Count(q => q.Ready) >= 2, "the first questions aren't ready");
        yield return Connect("home", "photo", "halyna", true);
        yield return Connect("habits", "habits", "prayerbook");
    }

    static Button[] KeyButtons() => FindObjectsByType<KeyChoiceButton>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Select(k => k.GetComponent<Button>()).ToArray();
    static QuestProgress Flowers => QuestController.Instance.activeQuests.FirstOrDefault(q => q.QuestID.StartsWith("Collect_Flowers"));
    static bool FlowersDone() => Flowers != null && Flowers.IsCompleted;
    static bool Wanted(int id) => Flowers != null && Flowers.objectives.Any(o => o.objectiveID == id.ToString() && !o.IsCompleted);

    //Another order: the cemetery, the college and the library before the House of Culture
    IEnumerator EarlyVisits()
    {
        yield return Road("L2->L3 Waypoint", "3");
        yield return Talk("NPC Semen", "I found this wedding invitation.", "Can you read this letter?");
        yield return Travel("Village street", "2");
    }

    IEnumerator HouseOfCulture()
    {
        if (Full) yield return Talk("NPC Maria", "That smells wonderful… is that borscht?", "My great-grandma made it without meat.", "By the way… where is the market?");
        yield return Road("L2->Market Square Waypoint", "5");
        if (route == "short") yield break;
        yield return Road("House of Culture Door", "6");
        yield return Talk("NPC Oksana", "I found an old wedding invitation.", route == "early" ? "I met Semen. Would he know more?" : "Who could tell me more about it?");
        if (Full)
        {
            Step("clues");
            yield return Use(Named<InspectPoint>("Visitors' Book"), () => GraveInfoUI.Instance.IsOpen, "book");
            yield return Popups("visitors_book");
            yield return Papercut();
            yield return Talk("NPC Oksana", "Look, I made a vytynanka!");
        }
        yield return Road("House of Culture Exit", "5");
        if (!Full) yield break;
        yield return Talk("NPC Zina", "How much is the violin?");
        foreach (string thing in new[] { "Peddler's Case", "Violin", "Old Iron", "Fish Scales", "Bundle by the Well" })
        {
            Step("memory " + thing);
            yield return Use(Named<MemoryObject>(thing), () => PaperTheatre.IsOpen, "memory");
            yield return Theatre(thing.Replace(" ", "").Replace("'", ""));
        }
        yield return Until(() => Flag("memory_women"), "the last memory");
        yield return Talk("NPC Zina", "I looked at all of them.");
    }

    IEnumerator MouseTo(Vector2 at, bool down)
    {
        InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = at }.WithButton(MouseButton.Left, down));
        yield return null;
    }

    //Cuts the whole papercut by hand: holds the mouse button and follows every line
    IEnumerator Papercut()
    {
        Step("papercut");
        yield return Use(Named<MiniGameItem>("Vytynanka Workshop Table"), () => VytynankaMiniGame.Instance.IsOpen, "workshop table");
        yield return Wait(.3f);
        yield return Shot("papercut_start");
        VytynankaMiniGame game = VytynankaMiniGame.Instance;
        yield return Click(game.GetComponentsInChildren<Button>().First(b => b.name.StartsWith("cream", StringComparison.OrdinalIgnoreCase)));
        yield return Wait(.3f);
        const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        object Get(object o, string name) => o.GetType().GetField(name, Any)?.GetValue(o) ?? o.GetType().GetProperty(name, Any)?.GetValue(o);
        var area = (RectTransform)Get(game, "drawLineContainer");
        var lines = ((IEnumerable)Get(game, "lines")).Cast<object>().ToArray();
        Check(lines.Length > 0, "no lines to cut");
        for (int l = 0; l < lines.Length; l++)
        {
            stepStarted = Time.realtimeSinceStartup;
            var point = lines[l].GetType().GetMethod("PointAt", new[] { typeof(float) });
            Vector2 At(float s) => RectTransformUtility.WorldToScreenPoint(null, area.TransformPoint((Vector2)point.Invoke(lines[l], new object[] { s })));
            float length = (float)Get(lines[l], "Length");
            for (int tries = 0; tries < 6 && !(bool)Get(lines[l], "Done"); tries++)
            {
                yield return MouseTo(At((float)Get(lines[l], "progress")), false);
                yield return null;
                for (float s = (float)Get(lines[l], "progress"); s < length + 12 && !(bool)Get(lines[l], "Done"); s += 12) yield return MouseTo(At(s), true);
                yield return MouseTo(At(length), false);
            }
            Check((bool)Get(lines[l], "Done"), $"line {l} can't be cut to the end: {Get(lines[l], "progress")} of {length}");
            if (l == lines.Length / 2) yield return Shot("papercut_cutting");
        }
        yield return Wait(.8f);
        yield return ClickButton("Unfold");
        yield return Until(() => FindButton("Keep it") != null, "mounting", 30);
        yield return Wait(.4f);
        yield return Shot("papercut_done");
        yield return ClickButton("Keep it");
        yield return Wait(.5f);
        Check(Flag("vytynanka_made"), "the papercut wasn't kept");
    }

    IEnumerator Evidence1()
    {
        yield return Road("Road to School Street", "7");
        yield return Road("Art College Door", "8");
        yield return Talk("NPC Professor", "This class photo: was it taken here?");
        if (Full) yield return Talk("NPC Professor", "Look, I made a vytynanka!");
        yield return SearchBook("Register Cupboard", "register_found", "Fania Hurvits, 1922", "Feiga Shapiro, 1922");
        yield return Connect("name", "passport", "register");
        yield return Road("Art College Exit", "7");
        if (route != "early" && route != "short")
        {
            yield return Road("Road to Market Square", "5");
            yield return Travel("Village street", "2");
            yield return Road("L2->L3 Waypoint", "3");
            if (Full) yield return Talk("NPC Nollan");
            yield return Talk("NPC Semen", "Oksana says you know the old synagogue.");
            yield return Talk("NPC Semen", "I found this wedding invitation.");
            if (Full)
            {
                yield return Talk("NPC Semen", "Why is the wall in this photo bare?");
                yield return Talk("NPC Semen", "Why do you come here every day?");
                yield return Talk("NPC Semen", "Are you the S. in the visitors' book?");
                yield return Talk("NPC Semen", "The river gives life back?");
                yield return Connect("wall", "familyphoto", "semen_words");
            }
            yield return SaveAndContinue();
            yield return Travel("School Street", "7");
        }
        yield return Road("Library Door", "9");
        yield return Talk("NPC Nadiia", route == "short" ? "Is there anything from before the war?" : "Who helped with a wedding in 1937?");
        yield return SearchBookNotebook();
        yield return Connect("natan", "register", "notebook");
        if (Full) yield return Connect("wedding", "invitation", "notebook");
        yield return Road("Library Exit", "7");
    }

    IEnumerator SearchBookNotebook()
    {
        Step("search the notebook");
        yield return Use(Named<DocumentDesk>("Reading Table"), () => DocumentSearch.Instance.IsOpen, "notebook");
        yield return Shot("notebook");
        Button right = FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Single(b => b.GetComponentsInChildren<TMP_Text>().Any(t => t.text.StartsWith("Natan ben Shlomo")));
        yield return Click(right);
        Check(Flag("notebook_found"), "the notebook line wasn't accepted");
        yield return ClickButton("Close the book");
        yield return Wait(.4f);
    }

    //Pause → menu → Continue: everything must still be there
    IEnumerator SaveAndContinue()
    {
        Step("save, menu, continue");
        yield return Until(() => !GameFlow.Busy, "pause");
        string place = Here;
        float x = Player.position.x;
        int quests = QuestController.Instance.activeQuests.Count;
        yield return Press(Key.Escape);
        yield return Wait(.2f);
        yield return Shot("pause");
        yield return ClickButton("Save and go to menu");
        yield return Wait(1.5f);
        yield return Until(() => MainMenu.IsOpen, "menu after saving");
        yield return ClickButton("Continue");
        yield return Wait(.6f);
        Check(Here == place && Mathf.Abs(Player.position.x - x) < 1.5f, "the place wasn't kept");
        Check(QuestController.Instance.activeQuests.Count == quests, "quests changed over the save");
        yield return Shot("after_continue");
    }

    IEnumerator Grave()
    {
        yield return Road("Road to Market Square", "5");
        if (route != "short") yield return Travel("River, cemetery", "3");
        else
        {
            yield return Road("Market Square->L2 Waypoint", "2");
            yield return Road("L2->L3 Waypoint", "3");
        }
        yield return Talk("NPC Semen", "Her father was Natan ben Shlomo.");
        InteractiveGrave[] stones = FindObjectsByType<InteractiveGrave>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).OrderBy(g => g.transform.position.x).ToArray();
        Step("a wrong stone");
        yield return Use(stones[0], () => GraveInfoUI.Instance.IsOpen, "stone");
        yield return Shot("stone");
        yield return Press(Key.E);
        yield return Wait(.3f);
        yield return Shot("compare");
        yield return Press(Key.E);
        yield return Wait(.3f);
        Check(!Flag("grave_found") && !GraveInfoUI.Instance.IsOpen, "the wrong stone was accepted");
        yield return Shot("pebble");
        Step("Natan's stone");
        InteractiveGrave natan = stones.OrderBy(g => Mathf.Abs(g.transform.position.x - 107f)).First();
        yield return Use(natan, () => GraveInfoUI.Instance.IsOpen, "stone");
        yield return Press(Key.E);
        yield return Wait(.3f);
        yield return Press(Key.E);
        yield return Wait(.3f);
        Check(Flag("grave_found"), "Natan's stone wasn't accepted");
        yield return Shot("natan");
        yield return Press(Key.E);
        Step("the letter");
        yield return Until(() => GameFlow.Instance.Letter.IsPlaying, "letter");
        bool pictured = false;
        while (!Flag("letter_read"))
        {
            yield return Wait(.3f);
            yield return Press(Key.Space);
            if (!pictured && Time.realtimeSinceStartup - stepStarted > 6) { pictured = true; yield return Shot("letter"); }
        }
        yield return Wait(.6f);
        yield return Shot("after_letter");
    }

    IEnumerator Ending()
    {
        if (Full)
        {
            yield return Travel("Forest road", "1");
            yield return Talk("NPC Arnold", "I read a letter. It is about your family.");
            yield return Connect("saved", "letter", "petro");
            yield return Travel("River, cemetery", "3");
        }
        if (route == "short")
        {
            Step("go home from the map");
            yield return Press(Key.M);
            yield return ClickButton("Go home");
            yield return Wait(.3f);
            yield return Shot("go_home");
            yield return ClickButton("Go home");
        }
        else yield return Talk("NPC Semen", "I think I'm ready to go home.", "Yes. I'm going home.");
        Step("epilogue");
        yield return Until(() => PaperTheatre.IsOpen, "epilogue");
        int scene = 0;
        while (FindButton("Candle") == null)
        {
            yield return Until(() => PaperTheatre.Instance.WaitingForPlayer || FindButton("Candle") != null, "epilogue caption", 25);
            if (scene++ % 3 == 0) yield return Shot("epilogue");
            if (FindButton("Candle") == null) yield return Press(Key.Space);
        }
        Step("candles");
        yield return Wait(.6f);
        yield return Shot("candles");
        while (FindButton("Candle") != null) { yield return Click(FindButton("Candle")); yield return Wait(.6f); }
        yield return Shot("candles_lit");
        while (PaperTheatre.IsOpen) yield return Press(Key.Space);
        Check(Flag("epilogue_seen"), "the ending isn't remembered");
        Step("credits");
        yield return Wait(6);
        yield return Shot("credits");
        yield return ClickButton("Back to menu");
        yield return Wait(1.5f);
        yield return Until(() => MainMenu.IsOpen && FindButton("Continue") != null, "menu after the credits");
        yield return ClickButton("Continue");
        yield return Wait(.6f);
        Check(!GameFlow.Busy, "can't go on after the ending");
        yield return Shot("after_ending");
    }
}
#endif
