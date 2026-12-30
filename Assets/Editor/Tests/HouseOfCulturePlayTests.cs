using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// M2.2 regression: the House of Culture played in the real MainScene from the dev saves (DevSaves/*.json).
// Each test enters Play Mode with a save file of its own (SaveController.TestSavePathKey; the player's save is never
// read or written), drives conversations through the dialogue UI (Advance + clicking the choice buttons), and checks
// flags, quests, journal and save/load. Any error or exception logged during a test fails it.
// Run: Window → General → Test Runner → EditMode → HouseOfCulturePlayTests, or in batch mode on a closed project:
//   Unity.exe -batchmode -projectPath <project> -runTests -testPlatform EditMode -testFilter HouseOfCulture -testResults <xml>
// Domain reloads on entering Play Mode reset the iterator's locals: everything is looked up again after each reload.
public class HouseOfCulturePlayTests
{
    const string ScenePath = "Assets/Scenes/MainScene.unity";
    const string Quests = "Assets/Scripts/Scriptable Objects/Quests/";
    const string Revealed = "hoc_synagogue_revealed";

    static string SaveFile => Path.Combine(Path.GetFullPath("Temp"), "ShtetlPlayTests", "saveData.json");
    static string DevSave(string preset) => Path.Combine(Path.GetFullPath("DevSaves"), preset + ".json");

    static string LeadSynagogueId => AssetDatabase.LoadAssetAtPath<Quest>(Quests + "LeadSynagogue.asset").questID;
    static string LeadSemenId => AssetDatabase.LoadAssetAtPath<Quest>(Quests + "LeadSemen.asset").questID;

    // ---------- Setup ----------

    static void PrepareSave(string preset)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SaveFile));
        File.Copy(DevSave(preset), SaveFile, true);
        SessionState.SetString(SaveController.TestSavePathKey, SaveFile);
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
        SessionState.EraseString(SaveController.TestSavePathKey);
    }

    //Lets every Start run and the player settle on the ground
    static IEnumerator Settle(float seconds = 1.5f)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until) yield return null;
    }

    // ---------- Driving the game ----------

    static NPC Oksana() => Object.FindObjectsByType<NPC>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(n => n.npcId == "NPC Oksana");

    static Transform Find(string name) =>
        Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(t => t.name == name);

    static List<Button> ChoiceButtons() =>
        DialogueController.Instance.choiceContainer.GetComponentsInChildren<Button>(false).ToList();

    static string Label(Button b) => b.GetComponentInChildren<TMP_Text>(true).text;

    //The options on screen at the last choice reached by Talk
    static List<string> lastOffered = new();
    static List<string> spoken = new();

    //Starts (or continues) a conversation and plays it: Space through the lines, clicking the given options in order.
    //Stops when the talk ends, or at a choice once every pick is used (the options are kept in lastOffered).
    static IEnumerator Talk(NPC npc, params string[] picks)
    {
        spoken.Clear();
        lastOffered.Clear();
        if (npc.CanInteract()) npc.Interact();
        yield return null;
        int next = 0;
        for (int guard = 0; guard < 3000 && !npc.CanInteract(); guard++)
        {
            string text = DialogueController.Instance.dialogueText.text;
            if (spoken.Count == 0 || spoken[^1] != text) spoken.Add(text);
            List<Button> buttons = ChoiceButtons();
            if (buttons.Count > 0)
            {
                lastOffered = buttons.Select(Label).ToList();
                if (next >= picks.Length) yield break;
                Button pick = buttons.FirstOrDefault(b => Label(b) == picks[next]);
                Assert.IsNotNull(pick, $"'{picks[next]}' isn't offered. Offered: {string.Join(" | ", lastOffered)}");
                next++;
                pick.onClick.Invoke();
            }
            else npc.Advance();
            yield return null;
        }
        Assert.IsTrue(npc.CanInteract(), "The conversation never ended");
        Assert.AreEqual(picks.Length, next, "Not every pick was used: " + string.Join(" | ", picks.Skip(next)));
    }

    static void Inspect(string name)
    {
        var point = Find(name).GetComponent<InspectPoint>();
        Assert.IsTrue(point.CanInteract(), name + " can't be inspected");
        point.Interact();
        Assert.IsTrue(GraveInfoUI.Instance.IsOpen, name + " opened no popup");
        GraveInfoUI.Instance.Hide();
    }

    static void Teleport(Vector3 position)
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        var body = player.GetComponent<Rigidbody2D>();
        player.transform.position = position;
        if (body != null) { body.position = position; body.linearVelocity = Vector2.zero; }
        Physics2D.SyncTransforms();
    }

    //Steps into a door's trigger and presses E there (doors are interactions, not walk-through triggers)
    static IEnumerator UseDoor(string name)
    {
        var door = Find(name).GetComponent<MapTransition>();
        Bounds trigger = door.GetComponent<Collider2D>().bounds;
        Teleport(new Vector3(trigger.center.x, trigger.min.y + 2.3f, 0f));
        yield return Settle(0.3f);
        Assert.IsTrue(door.CanInteract(), name + " can't be used");
        string from = SaveController.Instance.CurrentLocation.LocationID;
        float started = Time.realtimeSinceStartup, gameTime = Time.time;
        int frames = Time.frameCount;
        door.Interact();
        //The fade ends with the new location (out, move, in); wait for it rather than for a fixed time
        while (SaveController.Instance.CurrentLocation.LocationID == from && Time.realtimeSinceStartup - started < 10f) yield return null;
        Debug.Log($"[test] {name}: {from} → {SaveController.Instance.CurrentLocation.LocationID} after {Time.realtimeSinceStartup - started:0.00} s " +
                  $"(game time {Time.time - gameTime:0.00} s, {Time.frameCount - frames} frames, paused {PauseController.IsGamePaused})");
        yield return Settle(0.5f);
    }

    static bool Flag(string flag) => SaveController.Instance.HasFlag(flag);
    static bool Active(string questId) => QuestController.Instance.IsQuestActive(questId);
    static bool HandedIn(string questId) => QuestController.Instance.IsQuestHandedIn(questId);
    static int JournalStage(string topicId) =>
        JournalController.Instance.GetSaveData().FirstOrDefault(t => t.topicId == topicId)?.unlockedStageIndex ?? -1;

    //The clue lines the journal shows for a topic right now
    static List<string> ClueLines(string topicId)
    {
        var journal = JournalController.Instance;
        var allTopics = (List<JournalTopicData>)typeof(JournalController)
            .GetField("allTopics", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .GetValue(journal);
        var method = typeof(JournalController).GetMethod("VisibleFlagLines", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        return (List<string>)method.Invoke(null, new object[] { allTopics.Single(t => t.topicId == topicId) });
    }

    static IEnumerator SaveAndReload()
    {
        SaveController.Instance.SaveGame();
        yield return new ExitPlayMode();
        yield return new EnterPlayMode();
        yield return Settle();
    }

    // ---------- Tests ----------

    [UnityTest]
    public IEnumerator InvitationPath_Reveal_SemenLead_SurvivesReload()
    {
        PrepareSave("hoc_entry_with_invitation");
        yield return new EnterPlayMode();
        yield return Settle();
        Assert.IsTrue(Active(LeadSynagogueId), "LeadSynagogue should be active with the invitation");
        Assert.AreEqual("6", SaveController.Instance.CurrentLocation.LocationID);

        //First talk: the welcome and the workshop invitation, then her questions
        yield return Talk(Oksana());
        StringAssert.Contains("Welcome to the House of Culture", string.Join(" ", spoken));
        StringAssert.Contains("paper cutting workshop", string.Join(" ", spoken));
        CollectionAssert.Contains(lastOffered, "I found an old wedding invitation.");
        CollectionAssert.Contains(lastOffered, "How does the workshop work?");
        CollectionAssert.DoesNotContain(lastOffered, "What is this place?");
        CollectionAssert.Contains(lastOffered, "Goodbye.");
        Assert.LessOrEqual(lastOffered.Count, 5, "too many options: " + string.Join(" | ", lastOffered));

        yield return Talk(Oksana(), "I found an old wedding invitation.");
        Assert.IsTrue(Flag(Revealed), "no reveal");
        Assert.IsTrue(Flag("reached:synagogue"));
        Assert.IsTrue(HandedIn(LeadSynagogueId), "LeadSynagogue wasn't completed at the reveal");
        Assert.AreEqual(0, JournalStage("house_of_culture"));
        CollectionAssert.Contains(lastOffered, "Who could tell me more about it?");

        yield return Talk(Oksana(), "Who could tell me more about it?");
        Assert.IsTrue(Active(LeadSemenId), "no Semen lead");
        Assert.IsTrue(Flag("oksana_gave_semen_number"));
        StringAssert.Contains("phone number", string.Join(" ", spoken));
        StringAssert.DoesNotContain("evacuat", string.Join(" ", spoken).ToLower());

        //Everything survives a save and a fresh start
        yield return SaveAndReload();
        Assert.IsTrue(Flag(Revealed));
        Assert.IsTrue(HandedIn(LeadSynagogueId));
        Assert.IsTrue(Active(LeadSemenId), "LeadSemen lost on reload");
        Assert.AreEqual(0, JournalStage("house_of_culture"), "journal topic lost on reload");
        CollectionAssert.Contains(ClueLines("wedding_invitation"), "● The wedding was in today's House of Culture.");

        //The next talk starts at her questions (no second welcome), with the after-reveal options
        yield return Talk(Oksana());
        StringAssert.DoesNotContain("Welcome", string.Join(" ", spoken));
        CollectionAssert.Contains(lastOffered, "What was the balcony for back then?");
        CollectionAssert.DoesNotContain(lastOffered, "I found an old wedding invitation.");
        CollectionAssert.DoesNotContain(lastOffered, "Who could tell me more about it?");
        yield return Talk(Oksana(), "What was the balcony for back then?");
        Assert.IsTrue(Flag("hoc_gallery_answered"));
        CollectionAssert.Contains(ClueLines("house_of_culture"), "● Old people say women sat there: the women's gallery.");

        //M3.4 hook: Semen answers the question
        QuestController.Instance.CompleteObjective("semen_asked_synagogue");
        Assert.IsTrue(HandedIn(LeadSemenId), "LeadSemen isn't completed by its objective");
    }

    [UnityTest]
    public IEnumerator ArchPath_BeforeInvitation_LeadCompletesWhenInvitationFoundLater()
    {
        PrepareSave("hoc_entry_no_invitation");
        yield return new EnterPlayMode();
        yield return Settle();
        Assert.IsFalse(Active(LeadSynagogueId));
        Assert.IsFalse(HandedIn(LeadSynagogueId));

        //Without any clue: small talk only, no reveal option
        yield return Talk(Oksana());
        CollectionAssert.Contains(lastOffered, "What is this place?");
        CollectionAssert.DoesNotContain(lastOffered, "What was behind the plastered arch?");
        yield return Talk(Oksana(), "What is this place?");
        Assert.IsFalse(Flag(Revealed), "small talk must not reveal the synagogue");
        StringAssert.DoesNotContain("synagogue", string.Join(" ", spoken).ToLower());

        //The plastered arch only raises the question
        Inspect("Plastered Arch Spot");
        Assert.IsTrue(Flag("hoc_clue_arch"));
        Assert.IsFalse(Flag(Revealed));
        CollectionAssert.Contains(ClueLines("house_of_culture"), "● What was there before?");

        yield return Talk(Oksana(), "What was behind the plastered arch?");
        Assert.IsTrue(Flag(Revealed));
        Assert.IsTrue(Flag("hoc_arch_answered"));
        Assert.IsTrue(Flag("reached:synagogue"));
        Assert.IsFalse(Active(LeadSynagogueId), "the lead isn't given without the invitation");
        CollectionAssert.Contains(ClueLines("house_of_culture"), "● Old people say the Torah ark stood there.");
        CollectionAssert.DoesNotContain(ClueLines("house_of_culture"), "● What was there before?");
        yield return Talk(Oksana(), "Who could tell me more about it?");
        Assert.IsTrue(Active(LeadSemenId));

        //Later the invitation starts the lead: already solved, so it is completed at once (X1)
        QuestController.Instance.StartQuest(AssetDatabase.LoadAssetAtPath<Quest>(Quests + "LeadSynagogue.asset"));
        Assert.IsTrue(HandedIn(LeadSynagogueId), "a lead solved before it was given should complete at once");

        yield return SaveAndReload();
        Assert.IsTrue(HandedIn(LeadSynagogueId));
        Assert.IsFalse(Active(LeadSynagogueId));
        Assert.IsTrue(Active(LeadSemenId));
    }

    [UnityTest]
    public IEnumerator Clues_AnyOrder_JournalLines_BeforeAndAfterReveal()
    {
        PrepareSave("hoc_entry_with_invitation");
        yield return new EnterPlayMode();
        yield return Settle();

        //Walking under the tall windows notices them once
        Transform windows = Find("Tall Windows Light");
        Teleport(windows.position + Vector3.up * 2.5f);
        yield return Settle(0.5f);
        Assert.IsTrue(Flag("hoc_clue_windows"), "the window light zone wasn't noticed");

        Inspect("Visitors' Book");
        Assert.IsTrue(Flag("hoc_clue_book"));
        Assert.IsTrue(ClueLines("house_of_culture").Any(l => l.Contains("— S.")));

        Inspect("Facade Doorpost Groove");
        Assert.IsTrue(Flag("hoc_clue_doorpost"));
        CollectionAssert.Contains(ClueLines("mezuzah"), "● What was fixed there once?");
        CollectionAssert.DoesNotContain(ClueLines("mezuzah"), "● It was probably for a mezuzah.");

        yield return Talk(Oksana(), "What is up on the balcony?");
        Assert.IsTrue(Flag("hoc_clue_balcony"));
        Assert.IsFalse(Flag(Revealed));

        yield return Talk(Oksana(), "I found an old wedding invitation.", "Who could tell me more about it?");
        Assert.IsTrue(Flag(Revealed));
        CollectionAssert.Contains(ClueLines("mezuzah"), "● It was probably for a mezuzah.");
        CollectionAssert.DoesNotContain(ClueLines("mezuzah"), "● What was fixed there once?");
        CollectionAssert.Contains(ClueLines("house_of_culture"), "● Such tall windows are typical of old synagogues.");
        Assert.IsFalse(Flag("hoc_clue_inner_groove"), "the retired inner groove clue came back");
    }

    [UnityTest]
    public IEnumerator Workshop_OpensRepeatably_AndIsNeverAGate()
    {
        PrepareSave("hoc_with_invitation_vytynanka_made");
        yield return new EnterPlayMode();
        yield return Settle();

        var table = Find("Vytynanka Workshop Table").GetComponent<MiniGameItem>();
        Assert.IsTrue(table.CanInteract(), "the workshop table can't be used");
        table.Interact();
        yield return null;
        Assert.IsTrue(VytynankaMiniGame.Instance.IsOpen, "the papercut workshop didn't open");
        VytynankaMiniGame.Instance.Close();
        yield return null;
        Assert.IsFalse(VytynankaMiniGame.Instance.IsOpen);
        Assert.IsTrue(table.CanInteract(), "the table should stay usable (repeatable)");

        //With a papercut, Oksana admires it; the workshop question is gone
        yield return Talk(Oksana());
        CollectionAssert.Contains(lastOffered, "Look, I made a vytynanka!");
        CollectionAssert.DoesNotContain(lastOffered, "How does the workshop work?");
        yield return Talk(Oksana(), "Look, I made a vytynanka!");
        Assert.IsTrue(Flag("oksana_saw_vytynanka"));
        CollectionAssert.Contains(ClueLines("vytynanka"), "● Oksana says: show it to the professor at the art college.");
        Assert.IsFalse(Flag(Revealed), "the workshop or papercut must not reveal anything");
    }

    [UnityTest]
    public IEnumerator Transitions_SquareToHallAndBack_PlayerLandsOnTheFloor()
    {
        PrepareSave("market_square_with_invitation");
        yield return new EnterPlayMode();
        yield return Settle();
        Assert.AreEqual("5", SaveController.Instance.CurrentLocation.LocationID);

        yield return UseDoor("House of Culture Door");
        Assert.AreEqual("6", SaveController.Instance.CurrentLocation.LocationID, "the façade door didn't lead into the hall");
        float y = GameObject.FindGameObjectWithTag("Player").transform.position.y;
        Assert.That(y, Is.InRange(-427f, -421f), "the player isn't standing on the hall floor");
        yield return Settle(1f);
        Assert.AreEqual(y, GameObject.FindGameObjectWithTag("Player").transform.position.y, 0.05f, "the player is still falling");

        yield return UseDoor("House of Culture Exit");
        Assert.AreEqual("5", SaveController.Instance.CurrentLocation.LocationID, "the hall exit didn't lead back to the square");
    }

    //Every open door and waypoint in the game: short fade, right destination, the camera already inside the new
    //bounds when the screen clears and not settling visibly afterwards (the shared ScreenFader, owner 2026-11-10)
    [UnityTest]
    public IEnumerator AllTransitions_ShortFade_CameraSettledWhenScreenClears()
    {
        PrepareSave("house_chest_ready_synagogue_known"); //After the house: Halyna's door is open too
        yield return new EnterPlayMode();
        yield return Settle();

        var field = typeof(MapTransition).GetField("targetLocation", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var doors = Object.FindObjectsByType<MapTransition>(FindObjectsSortMode.None).OrderBy(d => d.name).Select(d => d.name).ToList();
        var report = new List<string>();
        int used = 0;
        foreach (string doorName in doors)
        {
            var door = Find(doorName).GetComponent<MapTransition>();
            var target = (Location)field.GetValue(door);
            Bounds trigger = door.GetComponent<Collider2D>().bounds;
            Teleport(new Vector3(trigger.center.x, trigger.min.y + 2.3f, 0f));
            yield return Settle(0.3f);
            if (!door.CanInteract()) { report.Add(doorName + ": locked, skipped"); continue; }

            float started = Time.realtimeSinceStartup;
            door.Interact();
            //The game is paused from the start of the fade until the screen has cleared at the destination
            Assert.IsTrue(PauseController.IsGamePaused, doorName + " didn't start a transition");
            while (PauseController.IsGamePaused && Time.realtimeSinceStartup - started < 6f) yield return null;
            float took = Time.realtimeSinceStartup - started;
            Assert.AreEqual(target, SaveController.Instance.CurrentLocation, doorName + " didn't arrive");
            Vector3 camAtClear = Camera.main.transform.position;
            yield return Settle(0.4f);
            float settle = Vector2.Distance(camAtClear, Camera.main.transform.position);
            Vector3 player = GameObject.FindGameObjectWithTag("Player").transform.position;
            Bounds area = target.MapBoundary.bounds;
            report.Add($"{doorName} → {target.name}: {took:0.00} s, camera moved {settle:0.00} after the screen cleared");

            Assert.Less(took, 2f, doorName + " fade too long");
            Assert.IsTrue(target.MapBoundary.OverlapPoint(player),
                $"{doorName}: the player ({player.x:0.##}, {player.y:0.##}) isn't inside {target.name} (bounds {area.min.x:0.##}..{area.max.x:0.##}, {area.min.y:0.##}..{area.max.y:0.##}); " +
                $"arrival {((Transform)typeof(MapTransition).GetField("teleportTargetPosition", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(door)).position}");
            Assert.IsTrue(area.Contains(new Vector3(camAtClear.x, camAtClear.y, area.center.z)), $"{doorName}: the camera was outside {target.name} when the screen cleared");
            Assert.Less(settle, 1f, $"{doorName}: the camera visibly settled after the fade");
            used++;
        }
        Debug.Log("[test] transitions:\n  " + string.Join("\n  ", report));
        Assert.GreaterOrEqual(used, 8, "too few transitions could be used: " + string.Join(" | ", report));
    }

    //Every dev save loads into its location without errors (a broad regression check of earlier milestones too)
    static readonly string[] Presets =
    {
        "l2_street_end_post_intro", "l2_halyna_house_post_intro", "l2_left_end_post_intro", "market_square_post_intro",
        "market_square_with_invitation", "hoc_entry_no_invitation", "hoc_entry_with_invitation", "hoc_with_invitation_mezuzah_known",
        "hoc_with_invitation_vytynanka_made", "hoc_with_invitation_met_semen", "hoc_revealed_semen_lead", "house_chest_ready_synagogue_known",
    };

    [UnityTest]
    public IEnumerator DevSave_LoadsCleanly([ValueSource(nameof(Presets))] string preset)
    {
        PrepareSave(preset);
        yield return new EnterPlayMode();
        yield return Settle(2f);
        Location location = SaveController.Instance.CurrentLocation;
        Assert.IsNotNull(location, "no current location");
        Vector3 player = GameObject.FindGameObjectWithTag("Player").transform.position;
        Assert.IsTrue(location.MapBoundary.OverlapPoint(player), $"the player ({player}) is outside {location.name}");
    }
}
