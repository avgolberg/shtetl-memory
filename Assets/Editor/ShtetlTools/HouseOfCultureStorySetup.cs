using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// M2.2 B2–B4: the House of Culture as a story location: the Vytynanka workshop table, the architectural clues,
// Oksana and the synagogue reveal, the Semen lead, and their journal and quest data.
// Targeted and idempotent. It never runs or changes MarketSquareBuilder / HouseOfCultureBuilder content:
// it only owns the "Story (B2-B4)" group under the House of Culture root and the "House of Culture Story" group
// under the Market Square root. An object that already exists keeps its position (the owner places them by hand);
// only its components are set again. A builder re-run removes these groups: run this setup again afterwards.
// Data assets (Oksana's dialogue, the Semen lead, the House of Culture journal topic, placeholder close-ups) are
// created when missing and kept otherwise, so Inspector edits survive; "Rewrite … Story Text" writes them again.
// Batch: Unity.exe -batchmode -projectPath <project> -executeMethod HouseOfCultureStorySetup.SetUpBatch -logFile <log>
public static class HouseOfCultureStorySetup
{
    const string ScenePath = "Assets/Scenes/MainScene.unity";
    const string HallGroupName = "Story (B2-B4)";
    const string SquareGroupName = "House of Culture Story";
    const string DataFolder = "Assets/Scripts/Scriptable Objects/";
    const string ArtFolder = "Assets/Sprites/Interiors/House of Culture/Placeholders/";
    const string OksanaDialoguePath = DataFolder + "NPC Dialogues/Oksana NPCDialogue.asset";
    const string LeadSemenPath = DataFolder + "Quests/LeadSemen.asset";
    const string HouseOfCultureTopicPath = DataFolder + "Journal/HouseOfCulture.asset";
    const string NpcPrefabPath = "Assets/Prefabs/Characters/NPC Hisa Teacher.prefab";
    //An unused grown-up from the character kit (placeholder look until Oksana's own art is decided)
    const string OksanaBodyPrefabPath = "Assets/Sprites/Characters Assets/EasyChara Paid/Casual Collection/GrownUp/Vera/GrownUp Vera Character.prefab";

    //Story flags (also used by the dev saves and by later milestones)
    public const string Revealed = "hoc_synagogue_revealed";
    public const string Invitation = "house_finds_seen"; //Set by the invitation page in Halyna's house
    //(hoc_clue_inner_groove is retired: older saves may still hold it, nothing reads it)
    public const string ClueDoorpost = "hoc_clue_doorpost", ClueWindows = "hoc_clue_windows";
    public const string ClueBalcony = "hoc_clue_balcony", ClueArch = "hoc_clue_arch", ClueBook = "hoc_clue_book";
    public const string ArchAnswered = "hoc_arch_answered", GalleryAnswered = "hoc_gallery_answered";
    public const string OksanaMet = "oksana_met", SemenNumber = "oksana_gave_semen_number", VytynankaShown = "oksana_saw_vytynanka";
    public const string PlaceAsked = "oksana_place_asked", WorkshopAsked = "oksana_workshop_asked";
    public const string MetSemen = "met_semen"; //For M3.4: Semen's first conversation sets it
    public const string AskedSemen = "semen_asked_synagogue"; //For M3.4: the LeadSemen objective, completed by Semen
    public const string LeadSemenId = "Lead_semen_2b7d4e91-6c3a-4f58-a0d2-9e1f7c5b8a36";

    //Functional placement only, measured from the hall's west wall like HouseOfCultureBuilder (the owner moves them)
    static readonly Vector2 Origin = new Vector2(0f, -420f);
    const float HallWidth = 71.1f, FloorY = -426f;
    static float X(float fromWest) => Origin.x - HallWidth / 2f + fromWest;

    [MenuItem("Shtetl/Set Up House of Culture Story (B2-B4)")]
    public static void SetUpMenu() => RunMenu(false);

    [MenuItem("Shtetl/Rewrite House of Culture Story Text")]
    public static void RewriteMenu()
    {
        if (!EditorUtility.DisplayDialog("Shtetl tools",
                "Rewrite Oksana's dialogue, the Semen lead, the House of Culture journal topic and the clue texts from the setup script? " +
                "Inspector edits to those assets are replaced.", "Rewrite", "Cancel")) return;
        RunMenu(true);
    }

    [MenuItem("Shtetl/Validate House of Culture Story")]
    public static void ValidateMenu() => Debug.Log(Validate());

    static void RunMenu(bool rewrite)
    {
        if (!LocationCapture.CanEditMainScene()) return;
        string report = SetUp(rewrite);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log(report + "\n" + Validate() + "\nSave the scene (Ctrl+S) to keep it.");
    }

    public static void SetUpBatch() => RunBatch(false);

    //Like the "Rewrite … Story Text" menu item (no confirmation): data, scene steps, art, validation, save
    public static void RewriteBatch() => RunBatch(true);

    static void RunBatch(bool rewrite)
    {
        int exitCode = 0;
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log(SetUp(rewrite));
            string validation = Validate();
            Debug.Log(validation);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            if (validation.Contains("PROBLEM")) exitCode = 2;
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            exitCode = 1;
        }
        EditorApplication.Exit(exitCode);
    }

    static string SetUp(bool rewrite)
    {
        var log = new System.Text.StringBuilder("House of Culture story (B2-B4):\n");
        Location hall = FindLocation("6"), marketSquare = FindLocation("5");

        //Data
        Directory.CreateDirectory(ArtFolder);
        Sprite doorpostPage = PlaceholderImage("PH_C5a_doorpost_groove.png", DrawDoorpost, rewrite, log);
        Sprite archPage = PlaceholderImage("PH_C5b_plastered_arch.png", DrawArch, rewrite, log);
        Sprite bookPage = PlaceholderImage("PH_C5c_visitors_book.png", DrawBook, rewrite, log);

        Quest leadSynagogue = LoadAsset<Quest>(DataFolder + "Quests/LeadSynagogue.asset");
        leadSynagogue.handInOnComplete = true; //Completed at the reveal; nobody to report to
        EditorUtility.SetDirty(leadSynagogue);
        Quest leadSemen = LeadSemen(rewrite, log);
        RegisterQuests(leadSynagogue, leadSemen);

        JournalTopicData hocTopic = HouseOfCultureTopic(rewrite, log);
        ExtendTopic("Mezuzah", "A slanted groove", MezuzahLines(), rewrite, log);
        ExtendTopic("WeddingInvitation", null, new[] { L(Revealed, "● The wedding was in today's House of Culture.") }, rewrite, log);
        ExtendTopic("Vytynanka", null, new[] { L(VytynankaShown, "● Oksana says: show it to the professor at the art college.") }, rewrite, log);
        RegisterTopic(hocTopic);

        //Scene: the hall
        Transform hallGroup = Group(hall.transform, HallGroupName);
        Sprite square = FindPath("L3/Background/Fog/Square (2)").GetComponent<SpriteRenderer>().sprite;
        int triggerLayer = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/MiniGame Items/Box 1.prefab").layer;

        WorkshopTable(hallGroup, square, triggerLayer, log);
        Inspect(hallGroup, "Visitors' Book", triggerLayer, BookX, 2.4f, square, new Vector2(1.1f, 2.3f), new Color(0.48f, 0.34f, 0.22f),
            bookPage, "Visitors' book", "Names and thank-you notes from many visitors. One short entry has no date.",
            "I thought I would remember more. Strange how a place can change so much and still feel familiar.\n\n— S.",
            ClueBook, rewrite, log, FloorY, BookEntryArea);
        RetireInnerGroove(hallGroup, log);
        SpreadOut(hall.transform, hallGroup, log);
        WindowLight(hallGroup, triggerLayer, rewrite, log);
        Inspect(hallGroup, "Plastered Arch Spot", triggerLayer, X(64f), 4f, null, Vector2.zero, Color.clear,
            archPage, "Plastered arch", "High above the stage, an arch is filled in with plaster. Its outline still shows. What was here before?",
            null, ClueArch, rewrite, log);
        NPCDialogue oksanaDialogue = OksanaDialogue(rewrite, log);
        NPC oksana = Oksana(hallGroup, square, oksanaDialogue, log);

        //Scene: the façade (the doorpost groove is a close-up, not a door)
        Transform squareGroup = Group(marketSquare.transform, SquareGroupName);
        //On the right doorpost (the placeholder recess); the ground is 1 below the door's arrival point (HouseOfCultureBuilder)
        Transform recess = FindDeep(marketSquare.transform, "PH_Mezuzah Recess");
        Transform doorArrival = FindDeep(marketSquare.transform, "House of Culture Door Arrival");
        float recessX = recess != null ? recess.position.x : 34f;
        float recessFloor = doorArrival != null ? doorArrival.position.y - 1f : -352.5f;
        Inspect(squareGroup, "Facade Doorpost Groove", triggerLayer, recessX, 1.4f, null, Vector2.zero, Color.clear,
            doorpostPage, "A small groove", "A small slanted groove is cut into the right doorpost. Something small was fixed here once.",
            null, ClueDoorpost, rewrite, log, recessFloor);

        //B5: the Batch C art that has arrived replaces its placeholders (nothing changes for pieces without a file)
        log.Append(HouseOfCultureArt.Apply());

        //The character-kit body is skinned (SpriteSkin): it draws nothing until the editor has run a frame, so the
        //portrait is rendered a moment later (not in batch mode). A delivered portrait (C10) is never replaced.
        if (!HouseOfCultureArt.Has(HouseOfCultureArt.PortraitFile) &&
            (rewrite || oksanaDialogue.npcPortrait == null || PortraitLooksEmpty()))
        {
            log.AppendLine("  Oksana's portrait: rendered in a moment (see the next Console message)");
            if (!Application.isBatchMode) { portraitPending = true; RenderPortraitLater(); }
        }
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    // ---------- B2: the workshop table ----------

    static void WorkshopTable(Transform group, Sprite square, int layer, System.Text.StringBuilder log)
    {
        GameObject table = Child(group, "Vytynanka Workshop Table", WorkshopX, FloorY, layer, out bool created);
        Visual(table.transform, "PH_Workshop Table", square, new Vector2(4.2f, 1.7f), new Color(0.62f, 0.46f, 0.32f), created);
        Trigger(table, new Vector2(5f, 4.5f), new Vector2(0f, 2.25f));

        if (!table.TryGetComponent(out MiniGameItem item)) item = table.AddComponent<MiniGameItem>();
        var so = new SerializedObject(item);
        so.FindProperty("miniGameItemID").intValue = 5; //Vytynanka in the MiniGameRegistry
        so.FindProperty("Name").stringValue = "Workshop table";
        so.FindProperty("repeatable").boolValue = true;
        so.FindProperty("fixedSaveId").stringValue = "hoc_workshop_table"; //Stays the same when the owner moves it
        so.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine($"  workshop table {(created ? "created" : "updated")} at x {table.transform.position.x:0.#}");
    }

    // ---------- B3: clues ----------

    //The visitors' book entry sits on the right page, clear of the binding (image fractions from the bottom left).
    //The right page is 51–93% of the width; its middle band (20–80% of the height) has no other writing.
    //The Batch C close-up (C5c) should keep that area free. Measured: the entry wraps to 8 lines at about size 28.
    static readonly Rect BookEntryArea = new Rect(0.525f, 0.2f, 0.39f, 0.6f);
    static readonly Rect OldBookEntryArea = new Rect(0.525f, 0.25f, 0.39f, 0.5f);

    static void Inspect(Transform group, string name, int layer, float x, float width, Sprite square, Vector2 propSize, Color propColor,
                        Sprite image, string title, string text, string imageText, string flag, bool rewrite,
                        System.Text.StringBuilder log, float floorY = FloorY, Rect imageTextArea = default)
    {
        GameObject go = Child(group, name, x, floorY, layer, out bool created);
        if (square != null) Visual(go.transform, "PH_" + name, square, propSize, propColor, created);
        Trigger(go, new Vector2(width, 5f), new Vector2(0f, 2.5f));

        bool fresh = !go.TryGetComponent(out InspectPoint inspect);
        if (fresh) inspect = go.AddComponent<InspectPoint>();
        if (fresh || rewrite)
        {
            var so = new SerializedObject(inspect);
            var pages = so.FindProperty("pages");
            pages.arraySize = 1;
            var page = pages.GetArrayElementAtIndex(0);
            page.FindPropertyRelative("image").objectReferenceValue = image;
            page.FindPropertyRelative("title").stringValue = title;
            page.FindPropertyRelative("text").stringValue = text;
            page.FindPropertyRelative("imageText").stringValue = imageText ?? "";
            page.FindPropertyRelative("journalTopicId").stringValue = "";
            page.FindPropertyRelative("questObjectiveId").stringValue = flag; //Sets the clue flag (CompleteObjective remembers it)
            page.FindPropertyRelative("startsQuest").objectReferenceValue = null;
            page.FindPropertyRelative("imageTextArea").rectValue = imageTextArea;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else if (imageTextArea.width > 0f)
        {
            //Layout only, also on a kept page: its texts stay as they are
            var so = new SerializedObject(inspect);
            var pages = so.FindProperty("pages");
            if (pages.arraySize > 0)
            {
                var area = pages.GetArrayElementAtIndex(0).FindPropertyRelative("imageTextArea");
                if (area.rectValue.width <= 0f || area.rectValue == OldBookEntryArea)
                {
                    area.rectValue = imageTextArea;
                    log.AppendLine($"  {name}: entry text placed on the right page");
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        log.AppendLine($"  {name} {(created ? "created" : "kept in place")} at x {go.transform.position.x:0.#}");
    }

    //Refinement (2026-11-04): one possible mezuzah groove (the façade) is enough; the inner arch groove is removed.
    //Its flag may stay in older saves: no journal line reads it any more.
    static void RetireInnerGroove(Transform group, System.Text.StringBuilder log)
    {
        Transform groove = group.Find("Inner Arch Groove");
        if (groove == null) return;
        Object.DestroyImmediate(groove.gameObject);
        log.AppendLine("  Inner Arch Groove removed (the façade groove is the only one now)");
    }

    //Refinement (2026-11-04): the interactions are spread through the hall: Oksana by the west entrance, the workshop
    //in the middle, the visitors' book near the stage. Only objects still at the first setup's default x move (with
    //the builder's workshop nook behind the table); anything placed by hand stays where it is.
    const float OldWorkshopX = -9.15f, OldBookX = -21.15f, OldNookX = -9.205557f;
    static float WorkshopX => X(31.5f);
    static float BookX => X(55.5f);

    static void SpreadOut(Transform hall, Transform group, System.Text.StringBuilder log)
    {
        Transform table = group.Find("Vytynanka Workshop Table");
        MoveIfDefault(table, OldWorkshopX, WorkshopX, log);
        MoveIfDefault(group.Find("Visitors' Book"), OldBookX, BookX, log);
        if (table != null && Mathf.Abs(table.position.x - WorkshopX) < 0.05f)
            MoveIfDefault(FindDeep(hall, "PH_Workshop Nook"), OldNookX, OldNookX + WorkshopX - OldWorkshopX, log);
        TidyZoneLabels(hall, group, log);
    }

    //The builder's zone markers from before the refinement: the empty book zone by Oksana is hidden, the workshop
    //label follows its nook, the inner arch no longer promises a groove. Renderers and texts only.
    static void TidyZoneLabels(Transform hall, Transform group, System.Text.StringBuilder log)
    {
        var labels = hall.GetComponentsInChildren<TextMeshPro>(true).Where(l => l.name == "PH_Label").ToList();
        Transform bookZone = FindDeep(hall, "PH_Visitors' Book Zone");
        Transform book = group.Find("Visitors' Book");
        if (bookZone != null && book != null && Mathf.Abs(bookZone.position.x - book.position.x) > 3f)
        {
            var zone = bookZone.GetComponent<Renderer>();
            if (zone != null && zone.enabled) { zone.enabled = false; log.AppendLine("  old visitors' book zone marker hidden"); }
            foreach (var l in labels.Where(l => l.text == "visitors'\nbook" && l.GetComponent<Renderer>().enabled))
                l.GetComponent<Renderer>().enabled = false;
        }
        Transform nook = FindDeep(hall, "PH_Workshop Nook");
        var workshopLabel = labels.FirstOrDefault(l => l.text == "workshop\ntable");
        if (nook != null && workshopLabel != null && Mathf.Abs(workshopLabel.transform.position.x - nook.position.x) > 0.05f)
        {
            workshopLabel.transform.position = new Vector3(nook.position.x, workshopLabel.transform.position.y, workshopLabel.transform.position.z);
            log.AppendLine("  workshop label moved with its nook");
        }
        foreach (var l in labels.Where(l => l.text == "inner arch\n(groove)"))
        {
            l.text = "inner arch";
            log.AppendLine("  inner arch label: no groove");
        }
    }

    static void MoveIfDefault(Transform t, float oldX, float newX, System.Text.StringBuilder log)
    {
        if (t == null || Mathf.Abs(t.position.x - newX) < 0.05f) return;
        if (Mathf.Abs(t.position.x - oldX) > 0.05f)
        {
            log.AppendLine($"  {t.name}: placed by hand at x {t.position.x:0.##}, kept");
            return;
        }
        t.position = new Vector3(newX, t.position.y, t.position.z);
        log.AppendLine($"  {t.name}: moved from x {oldX:0.##} to {newX:0.##}");
    }

    //Passive: walking under the hall's tall windows (between the 2nd and 3rd) notices them once
    static void WindowLight(Transform group, int layer, bool rewrite, System.Text.StringBuilder log)
    {
        //The layer of a trigger already known to notice the player (Halyna's QuestLocationTrigger)
        var known = Object.FindFirstObjectByType<QuestLocationTrigger>(FindObjectsInactive.Include);
        if (known != null) layer = known.gameObject.layer;
        GameObject go = Child(group, "Tall Windows Light", X(46f), FloorY, layer, out bool created);
        Trigger(go, new Vector2(9f, 6f), new Vector2(0f, 3f));
        bool fresh = !go.TryGetComponent(out ClueZone zone);
        if (fresh) zone = go.AddComponent<ClueZone>();
        if (fresh || rewrite) SetClue(zone, ClueWindows, "Light falls through very tall arched windows.", "", "");
        log.AppendLine($"  tall windows light zone {(created ? "created" : "kept in place")}");
    }

    static void SetClue(Object component, string flag, string notice, string altFlags, string altNotice)
    {
        var so = new SerializedObject(component);
        so.FindProperty("flag").stringValue = flag;
        so.FindProperty("notice").stringValue = notice;
        so.FindProperty("altNoticeFlags").stringValue = altFlags;
        so.FindProperty("altNotice").stringValue = altNotice;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- B3: journal ----------

    static JournalFlagLine L(string flag, string line, string requires = "", string hiddenBy = "") =>
        new JournalFlagLine { flag = flag, line = line, requiresFlags = requires, hiddenByFlags = hiddenBy };

    static JournalFlagLine[] MezuzahLines() => new[]
    {
        //One groove proves nothing: only the reveal (Oksana) makes a mezuzah likely
        L(ClueDoorpost, "● The House of Culture has a slanted groove on its doorpost."),
        L(ClueDoorpost, "● What was fixed there once?", "", Revealed),
        L(ClueDoorpost, "● It was probably for a mezuzah.", Revealed),
    };

    static JournalTopicData HouseOfCultureTopic(bool rewrite, System.Text.StringBuilder log)
    {
        var topic = AssetDatabase.LoadAssetAtPath<JournalTopicData>(HouseOfCultureTopicPath);
        bool fresh = topic == null;
        if (!fresh && !rewrite) return topic;
        if (fresh) topic = ScriptableObject.CreateInstance<JournalTopicData>();

        topic.topicId = "house_of_culture";
        topic.flagOnlyTitle = "The House of Culture";
        topic.stages = new List<JournalStageData>
        {
            new JournalStageData
            {
                title = "A former synagogue",
                lines = new List<string>
                {
                    "● Long ago, the House of Culture was a synagogue.",
                    "● People say it was the biggest one in town.",
                }
            }
        };
        topic.flagLines = new List<JournalFlagLine>
        {
            L(ClueWindows, "● The hall has very tall arched windows."),
            L(ClueWindows, "● Such tall windows are typical of old synagogues.", Revealed),
            L(ClueBalcony, "● A deep balcony runs above the entrance."),
            L(ClueBalcony, "● Now it is a store room. Why is it so big?", "", GalleryAnswered),
            L(GalleryAnswered, "● Old people say women sat there: the women's gallery."),
            L(ClueArch, "● Above the stage, an arch is filled in with plaster."),
            L(ClueArch, "● What was there before?", "", Revealed),
            L(ClueArch, "● Old people say the Torah ark stood there.", Revealed),
            L(ClueBook, "● In the visitors' book: \"I thought I would remember more. Strange how a place can change so much and still feel familiar. — S.\""),
            L(ClueBook, "● Who is S.? The entry has no date."),
        };
        Save(topic, HouseOfCultureTopicPath, fresh);
        log.AppendLine($"  journal topic house_of_culture {(fresh ? "created" : "rewritten")}");
        return topic;
    }

    //Adds clue lines to an existing topic; its stages (and so its saves) stay as they are
    static void ExtendTopic(string assetName, string flagOnlyTitle, JournalFlagLine[] lines, bool rewrite, System.Text.StringBuilder log)
    {
        var topic = LoadAsset<JournalTopicData>(DataFolder + $"Journal/{assetName}.asset");
        if (topic.flagLines != null && topic.flagLines.Count > 0 && !rewrite) return;

        topic.flagLines = lines.ToList();
        topic.flagOnlyTitle = flagOnlyTitle ?? "";
        EditorUtility.SetDirty(topic);
        log.AppendLine($"  journal topic {topic.topicId}: {lines.Length} clue lines");
    }

    static void RegisterTopic(JournalTopicData topic)
    {
        var journal = Object.FindFirstObjectByType<JournalController>(FindObjectsInactive.Include);
        var so = new SerializedObject(journal);
        var topics = so.FindProperty("allTopics");
        if (Enumerable.Range(0, topics.arraySize).Any(i => topics.GetArrayElementAtIndex(i).objectReferenceValue == topic)) return;
        topics.arraySize++;
        topics.GetArrayElementAtIndex(topics.arraySize - 1).objectReferenceValue = topic;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- B4: quests ----------

    static Quest LeadSemen(bool rewrite, System.Text.StringBuilder log)
    {
        var quest = AssetDatabase.LoadAssetAtPath<Quest>(LeadSemenPath);
        bool fresh = quest == null;
        if (!fresh && !rewrite) return quest;
        if (fresh) quest = ScriptableObject.CreateInstance<Quest>();

        quest.questID = LeadSemenId; //Fixed: saves know the quest by this ID
        quest.giverNpcId = "System";
        quest.questName = "Lead: Semen";
        quest.description = "Oksana gave me Semen's phone number. He knows more about the old synagogue.";
        quest.consumeRequiredItemsOnHandIn = false;
        quest.handInOnComplete = true;
        quest.objectives = new List<QuestObjective>
        {
            new QuestObjective { objectiveID = AskedSemen, description = "Ask Semen about the old synagogue",
                                 type = ObjectiveType.Custom, targetItemType = ItemType.Custom, requiredAmount = 1 }
        };
        quest.questRewards = new List<QuestReward>();
        Save(quest, LeadSemenPath, fresh);
        log.AppendLine($"  quest LeadSemen {(fresh ? "created" : "rewritten")}");
        return quest;
    }

    static void RegisterQuests(params Quest[] quests)
    {
        var controller = Object.FindFirstObjectByType<QuestController>(FindObjectsInactive.Include);
        var so = new SerializedObject(controller);
        var list = so.FindProperty("questDatabase");
        foreach (Quest quest in quests)
        {
            if (Enumerable.Range(0, list.arraySize).Any(i => list.GetArrayElementAtIndex(i).objectReferenceValue == quest)) continue;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = quest;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------- B4: Oksana ----------

    //A small script for one NPCDialogue: lines in order, labels for the choice targets, events and choices per line
    class Script
    {
        public readonly List<string> lines = new();
        public readonly List<bool> ends = new();
        public readonly Dictionary<string, int> labels = new();
        public readonly List<DialogueLineEvent> events = new();
        public readonly List<(int line, (string text, string target, string requires, string hiddenBy)[] options)> choices = new();
        int Last => lines.Count - 1;

        public Script Say(string text, string label = null)
        {
            if (label != null) labels[label] = lines.Count;
            lines.Add(text);
            ends.Add(false);
            return this;
        }
        public Script End() { ends[Last] = true; return this; }
        public Script Flags(string flags) { Event().setFlags = flags; return this; }
        public Script Reveal()
        {
            DialogueLineEvent e = Event();
            e.setFlags = Revealed;
            e.reachLocation = "synagogue"; //Completes LeadSynagogue, now or when the invitation is found later
            e.journalTopicId = "house_of_culture";
            e.journalStage = 0;
            return this;
        }
        public Script Gives(Quest quest) { Event().startQuest = quest; return this; }
        public Script Choice(params (string text, string target, string requires, string hiddenBy)[] options)
        {
            choices.Add((Last, options));
            return this;
        }
        DialogueLineEvent Event()
        {
            DialogueLineEvent e = events.Find(x => x.lineIndex == Last);
            if (e == null) events.Add(e = new DialogueLineEvent { lineIndex = Last });
            return e;
        }
    }

    static (string, string, string, string) Opt(string text, string target, string requires = "", string hiddenBy = "") =>
        (text, target, requires, hiddenBy);

    //Oksana runs an active House of Culture: practical, a little dry, proud of it. She answers what she is asked.
    //Reveal paths: the 1937 invitation, or the plastered arch (the arch only raises the question; she names the ark,
    //cautiously). She names Semen and gives his number, but nothing of his family. "S." stays unexplained.
    static Script OksanaScript(Quest leadSemen)
    {
        var s = new Script();
        //Today's main activity is the papercut workshop: a clear, friendly invitation, never a requirement
        s.Say("Hello! Sorry, one moment... The phone never stops.")
         .Say("There. Welcome to the House of Culture. I'm Oksana.").Flags(OksanaMet)
         .Say("Today we have a paper cutting workshop.")
         .Say("Vytynanka. It's an old Ukrainian folk art.")
         .Say("The table is in the middle of the hall.")
         .Say("Paper and scissors are ready. Would you like to try?")
         .Say("It's easier than it looks. And you keep what you make.");

        var hub = new[]
        {
            Opt("I found an old wedding invitation.", "invitation", Invitation, Revealed),
            Opt("What was behind the plastered arch?", "arch", ClueArch, Revealed),
            Opt("What is up on the balcony?", "balcony", "", Revealed + "," + ClueBalcony),
            //For a visitor with no lead yet: small talk that only invites a look around (never the reveal)
            Opt("What is this place?", "place", "", Revealed + "," + Invitation + "," + PlaceAsked),
            Opt("How does the workshop work?", "workshop", "", VytynankaMade + "," + WorkshopAsked),
            Opt("What was the balcony for back then?", "gallery", Revealed, GalleryAnswered),
            Opt("What was behind the plastered arch?", "archAfter", Revealed + "," + ClueArch, ArchAnswered),
            Opt("Who could tell me more about it?", "semen", Revealed, SemenNumber + "," + MetSemen),
            Opt("I met Semen. Would he know more?", "semenMet", Revealed + "," + MetSemen, SemenNumber),
            Opt("Look, I made a vytynanka!", "vytynanka", VytynankaMade, VytynankaShown),
            Opt("Goodbye.", "bye"),
        };
        s.Say("How can I help you?", "hub").Choice(hub);

        //After the reveal: ask who knows more (one of the two is always shown)
        var whoKnows = new[]
        {
            Opt("Who could tell me more about it?", "semen", "", MetSemen),
            Opt("I met Semen. Would he know more?", "semenMet", MetSemen),
        };

        s.Say("A wedding invitation? Let me see.", "invitation")
         .Say("\"Ladanivka Synagogue, 1937.\" Well, well.")
         .Say("Yes. Long ago, this building was the synagogue.").Reveal()
         .Say("So that wedding was right here, in this hall.")
         .Say("People say it was the biggest synagogue in town.").Choice(whoKnows);

        s.Say("The arch? You have sharp eyes.", "arch")
         .Say("Most people only look at the stage.")
         .Say("Long ago, this building was a synagogue.").Reveal()
         .Say("Old people say the holy cabinet stood up there.").Flags(ArchAnswered)
         .Say("The Torah ark. The holy scrolls were kept in it.")
         .Say("People say it was the biggest synagogue in town.").Choice(whoKnows);

        s.Say("Old people say the holy cabinet stood up there.", "archAfter").Flags(ArchAnswered)
         .Say("The Torah ark. The holy scrolls were kept in it.").End();

        s.Say("The balcony? We keep old chairs up there.", "balcony")
         .Say("And boxes of old posters.")
         .Say("Why is it so big? Nobody remembers.").Flags(ClueBalcony).End();

        s.Say("The House of Culture. Concerts, the choir, a dance club.", "place")
         .Say("The building is very old. Much older than me.")
         .Say("Look around if you like. It's an unusual hall.").Flags(PlaceAsked).End();

        s.Say("Fold the paper, cut along the lines, then unfold it.", "workshop")
         .Say("The table is in the middle of the hall.").Flags(WorkshopAsked).End();

        s.Say("In a synagogue, men and women sat apart.", "gallery")
         .Say("Old people say the women sat up there.").Flags(ClueBalcony + "," + GalleryAnswered).End();

        s.Say("Ask Semen. He came to town not long ago.", "semen")
         .Say("He spends a lot of time at the Jewish cemetery.")
         .Say("He knows much more about it than I do.")
         .Say("Here is his phone number. Tell him I sent you.").Flags(SemenNumber).Gives(leadSemen).End();

        s.Say("You know Semen? Good. Ask him about this place.", "semenMet")
         .Say("He knows much more about it than I do.")
         .Say("Here is his number, just in case.").Flags(SemenNumber).Gives(leadSemen).End();

        s.Say("Let me see... Oh, that is lovely work!", "vytynanka")
         .Say("Show it to the professor at the art college.")
         .Say("He loves old folk art. He will like it.").Flags(VytynankaShown).End();

        s.Say("Come back any time. The choir sings on Tuesdays.", "bye").End();
        return s;
    }

    const string VytynankaMade = PapercutPalette.MadeFlag;

    static NPCDialogue OksanaDialogue(bool rewrite, System.Text.StringBuilder log)
    {
        var dialogue = AssetDatabase.LoadAssetAtPath<NPCDialogue>(OksanaDialoguePath);
        bool fresh = dialogue == null;
        if (!fresh && !rewrite) return dialogue;
        if (fresh) dialogue = ScriptableObject.CreateInstance<NPCDialogue>();

        Script s = OksanaScript(LoadAsset<Quest>(LeadSemenPath));
        var maria = LoadAsset<NPCDialogue>(DataFolder + "NPC Dialogues/MariaNPCDialogue.asset");
        int n = s.lines.Count;

        dialogue.npcName = "Oksana";
        if (fresh) dialogue.npcPortrait = null; //Portrait() renders a placeholder
        dialogue.dialogueLines = s.lines.ToArray();
        dialogue.autoProgressLines = Enumerable.Repeat(true, n).ToArray();
        dialogue.endDialogueLines = s.ends.ToArray();
        dialogue.questHandInIndex = new bool[n];
        dialogue.journalUpdates = Enumerable.Range(0, n).Select(_ => new DialogueJournal()).ToArray();
        dialogue.autoProgressDelay = 2.5f; //Like Halyna: time to read for non-native speakers
        dialogue.typingSpeed = 0.045f; //Brisk: a busy administrator
        dialogue.voiceSounds = maria.voiceSounds;
        dialogue.voiceVolume = maria.voiceVolume;
        dialogue.voicePitch = 1.1f;
        dialogue.quest = null;
        dialogue.repeatDialogueIndex = s.labels["hub"];
        dialogue.repeatAfterFlag = OksanaMet;
        dialogue.lineEvents = s.events.ToArray();
        dialogue.choices = s.choices.Select(c => new DialogueChoice
        {
            dialogueIndex = c.line,
            choices = c.options.Select(o => o.text).ToArray(),
            nextDialogueIndexes = c.options.Select(o => s.labels[o.target]).ToArray(),
            givesQuest = new bool[c.options.Length],
            requiresFlags = c.options.Select(o => o.requires).ToArray(),
            hiddenByFlags = c.options.Select(o => o.hiddenBy).ToArray(),
        }).ToArray();

        Save(dialogue, OksanaDialoguePath, fresh);
        log.AppendLine($"  Oksana's dialogue {(fresh ? "created" : "rewritten")}: {n} lines, {dialogue.choices.Length} choice points");
        return dialogue;
    }

    //An instance of the NPC prefab (like Maria and Halyna) with an unused character-kit body; she stays at her desk
    static NPC Oksana(Transform group, Sprite square, NPCDialogue dialogue, System.Text.StringBuilder log)
    {
        Transform existing = group.Find("NPC Oksana");
        GameObject root;
        bool created = existing == null;
        if (created)
        {
            root = (GameObject)PrefabUtility.InstantiatePrefab(LoadAsset<GameObject>(NpcPrefabPath), group);
            root.name = "NPC Oksana";
            SwapBody(root);
        }
        else root = existing.gameObject;

        NPC npc = root.GetComponentInChildren<NPC>(true);
        EnsureBodyPhysics(npc, log);
        if (!created) KeepFeetOnFloor(root, npc, log);
        npc.npcId = "NPC Oksana";
        npc.dialogueStages = new[] { dialogue };
        EditorUtility.SetDirty(npc);
        if (npc.TryGetComponent(out NPCAnimationController animation))
        {
            var so = new SerializedObject(animation);
            so.FindProperty("defaultIdleState").intValue = (int)NPCAnimationController.AnimState.Idle;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        if (created)
        {
            PlaceOnFloor(root, npc, X(10.3f));
            //A desk beside her (placeholder; the Batch C desk sprite goes in front of her later)
            if (group.Find("PH_Oksana Desk") == null)
                Visual(group, "PH_Oksana Desk", square, new Vector2(2.6f, 1.5f), new Color(0.5f, 0.36f, 0.25f), true)
                    .transform.position = new Vector3(X(12.2f), FloorY + 0.75f, 0f);
        }

        //Stationary: every waypoint where she stands (her prefab paces between waypoints)
        if (npc.TryGetComponent(out WaypointMover mover))
        {
            var so = new SerializedObject(mover);
            so.FindProperty("loopWaypoints").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            var parent = (Transform)so.FindProperty("waypointParent").objectReferenceValue;
            if (parent != null)
                foreach (Transform point in parent)
                    point.position = new Vector3(npc.transform.position.x, point.position.y, point.position.z);
        }
        log.AppendLine($"  Oksana {(created ? "created" : "updated (kept in place)")} at x {npc.transform.position.x:0.#}");
        return npc;
    }

    //The prefab's own body is the Halyna/Hisa look: hide it and add the character-kit body where Maria has hers
    static void SwapBody(GameObject root)
    {
        Animator original = root.GetComponentsInChildren<Animator>(true)
            .FirstOrDefault(a => a.gameObject != root && a.GetComponent<NPC>() == null);
        if (original == null) throw new System.Exception("NPC prefab has no body Animator.");
        Transform bodyParent = original.transform.parent;
        original.gameObject.SetActive(false); //NPCAnimationController finds the first active Animator

        var bodyPrefab = LoadAsset<GameObject>(OksanaBodyPrefabPath);
        var body = (GameObject)PrefabUtility.InstantiatePrefab(bodyPrefab, bodyParent);
        body.name = "NPC Body";

        //Same local placement and scale as Maria's character-kit body
        Transform maria = FindSceneObject("NPC Maria");
        Animator mariaBody = maria != null ? maria.GetComponentsInChildren<Animator>(false).FirstOrDefault() : null;
        if (mariaBody != null)
        {
            body.transform.localPosition = mariaBody.transform.localPosition;
            body.transform.localRotation = mariaBody.transform.localRotation;
            body.transform.localScale = mariaBody.transform.localScale;
        }
        else
        {
            body.transform.localPosition = original.transform.localPosition;
            body.transform.localScale = original.transform.localScale;
        }
    }

    //The NPC prefab's only solid collider (a capsule on layer 7) is on its own body, which SwapBody hides; without one
    //the dynamic Rigidbody2D falls through the floor. Like Maria's kit body: layer 7 and the same capsule.
    static void EnsureBodyPhysics(NPC npc, System.Text.StringBuilder log)
    {
        Animator body = ActiveBody(npc);
        if (body == null) { log.AppendLine("  PROBLEM: Oksana has no active body."); return; }

        Animator mariaBody = ActiveBody(FindSceneObject("NPC Maria")?.GetComponentInChildren<NPC>(true));
        CapsuleCollider2D template = mariaBody != null ? mariaBody.GetComponent<CapsuleCollider2D>() : null;
        GameObject instanceRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(npc.gameObject) ?? npc.gameObject;
        Animator original = instanceRoot.GetComponentsInChildren<Animator>(true).FirstOrDefault(a => !a.gameObject.activeSelf);
        int layer = mariaBody != null ? mariaBody.gameObject.layer : original != null ? original.gameObject.layer : 7;

        bool changed = false;
        foreach (Transform t in body.GetComponentsInChildren<Transform>(true))
        {
            if (t.gameObject.layer == layer) continue;
            t.gameObject.layer = layer;
            changed = true;
        }

        if (!body.TryGetComponent(out CapsuleCollider2D capsule))
        {
            capsule = body.gameObject.AddComponent<CapsuleCollider2D>();
            if (template != null)
            {
                capsule.size = template.size; //Both kit bodies are scaled alike (Maria's local scale), so her values fit
                capsule.offset = template.offset;
                capsule.direction = template.direction;
            }
            else
            {
                Bounds b = SpriteBounds(body);
                Vector3 scale = body.transform.lossyScale;
                capsule.size = new Vector2(b.size.x * 0.6f / scale.x, b.size.y / scale.y);
                capsule.offset = body.transform.InverseTransformPoint(b.center);
            }
            changed = true;
        }
        capsule.isTrigger = false;
        capsule.enabled = true;
        if (changed) log.AppendLine($"  Oksana's body: solid capsule and physics layer {LayerMask.LayerToName(layer)} ({layer}), like Maria's");
    }

    //An existing Oksana keeps her place; only feet that are clearly not on the floor are put on it (logged)
    static void KeepFeetOnFloor(GameObject root, NPC npc, System.Text.StringBuilder log)
    {
        Collider2D solid = SolidCollider(npc);
        if (solid == null) return;
        Physics2D.SyncTransforms();
        float gap = solid.bounds.min.y - FloorY;
        if (gap > -0.05f && gap < 0.3f) return;
        root.transform.position += new Vector3(0f, -gap + 0.02f, 0f);
        log.AppendLine($"  Oksana's feet were {gap:0.##} from the floor: put on it (x unchanged)");
    }

    static Animator ActiveBody(NPC npc)
    {
        return npc == null ? null : npc.GetComponentsInChildren<Animator>(false).FirstOrDefault(a => a.gameObject != npc.gameObject);
    }

    static Collider2D SolidCollider(NPC npc)
    {
        return npc.GetComponentsInChildren<Collider2D>(false).FirstOrDefault(c => !c.isTrigger && c.enabled);
    }

    static Bounds SpriteBounds(Component root)
    {
        var renderers = root.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.sprite != null).ToList();
        Bounds b = renderers.Count > 0 ? renderers[0].bounds : new Bounds(root.transform.position, Vector3.one);
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    static void PlaceOnFloor(GameObject root, NPC npc, float x)
    {
        root.transform.position += new Vector3(x - npc.transform.position.x, 0f, 0f);
        Physics2D.SyncTransforms();
        Collider2D body = SolidCollider(npc);
        float bottom = body != null ? body.bounds.min.y
            : npc.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).Select(r => r.bounds.min.y).DefaultIfEmpty(npc.transform.position.y).Min();
        root.transform.position += new Vector3(0f, FloorY - bottom + 0.02f, 0f);
    }

    const string PortraitPath = ArtFolder + "PH_Oksana_portrait.png";
    static bool portraitPending; //A render is scheduled: validation leaves the portrait to that render's own report

    [MenuItem("Shtetl/Render Oksana Portrait")]
    public static void RenderPortraitMenu()
    {
        if (!LocationCapture.CanEditMainScene()) return;
        RenderPortraitLater();
    }

    //Waits a few editor frames (the skinned body deforms in the player loop), then renders and checks the portrait
    static void RenderPortraitLater()
    {
        int frames = 0;
        EditorApplication.CallbackFunction step = null;
        step = () =>
        {
            if (++frames < 10)
            {
                EditorApplication.QueuePlayerLoopUpdate();
                SceneView.RepaintAll();
                return;
            }
            EditorApplication.update -= step;
            portraitPending = false;

            var log = new System.Text.StringBuilder("Oksana's portrait:\n");
            Location hall = FindLocation("6");
            Transform oksana = hall.transform.Find(HallGroupName + "/NPC Oksana");
            var dialogue = AssetDatabase.LoadAssetAtPath<NPCDialogue>(OksanaDialoguePath);
            if (oksana == null || dialogue == null) { Debug.LogWarning("Oksana or her dialogue is missing: run the story setup first."); return; }

            Portrait(oksana.GetComponentInChildren<NPC>(true), dialogue, true, log);
            AssetDatabase.SaveAssets();
            log.AppendLine(PortraitLooksEmpty()
                ? "  PROBLEM: the portrait shows no character. Click into the Scene view once, then run Shtetl → Render Oksana Portrait."
                : "  ok (the dialogue asset uses it; nothing to save in the scene)");
            Debug.Log(log.ToString());
        };
        EditorApplication.update += step;
    }

    //Only the hall placeholders behind her (a few flat colours): the character wasn't drawn
    static bool PortraitLooksEmpty()
    {
        if (!File.Exists(PortraitPath)) return true;
        var tex = new Texture2D(2, 2);
        try
        {
            if (!tex.LoadImage(File.ReadAllBytes(PortraitPath))) return true;
            var colours = new HashSet<int>();
            foreach (Color32 c in tex.GetPixels32()) colours.Add((c.r >> 4) << 8 | (c.g >> 4) << 4 | c.b >> 4);
            return colours.Count < 12;
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }
    }

    //A placeholder dialogue portrait rendered from her body (replaced by Batch C art if the owner wants one)
    static void Portrait(NPC npc, NPCDialogue dialogue, bool rewrite, System.Text.StringBuilder log)
    {
        if (dialogue.npcPortrait != null && !rewrite) return;

        string path = PortraitPath;
        if (!File.Exists(path) || rewrite)
        {
            //Only the body's sprites (not an icon or marker above her)
            Animator body = npc.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.gameObject.activeInHierarchy && a.gameObject != npc.gameObject);
            var renderers = (body != null ? body.GetComponentsInChildren<SpriteRenderer>() : npc.GetComponentsInChildren<SpriteRenderer>())
                .Where(r => r.enabled && r.gameObject.activeInHierarchy && r.sprite != null).ToList();
            if (renderers.Count == 0) { log.AppendLine("  PROBLEM: Oksana has no visible sprite for a portrait."); return; }
            //Neither the skinned sprites' bounds nor her collider match what is drawn (both gave close-ups of her hair),
            //so she is measured in the render itself: a wide view with and without her body, the changed pixels are her
            Physics2D.SyncTransforms();
            Collider2D collider = SolidCollider(npc);
            Bounds b = renderers[0].bounds;
            if (collider != null) b = collider.bounds;
            else foreach (var r in renderers) b.Encapsulate(r.bounds);
            if (!MeasureDrawn(renderers, b.center, Mathf.Max(b.size.x, b.size.y) * 1.5f, out Rect drawn, log)) return;

            //Head and shoulders of the big-headed kit body: the top 62% of her (head ~45%, then the shoulders), a little
            //air above the hair, centred on the head; the shape of the dialogue portrait slot (330 × 345)
            float height = drawn.height * 0.62f;
            float headCenterX = drawn.center.x;
            if (HeadCenter(drawn, out float measured)) headCenterX = measured;
            Vector2 center = new Vector2(headCenterX, drawn.yMax + drawn.height * 0.04f - height / 2f);
            if (!Render(center, height / 2f, PortraitW, PortraitH, path, log)) return;
            log.AppendLine($"  framed from the drawn body: {drawn.height:0.##} units tall, top at y {drawn.yMax:0.##}");
        }
        dialogue.npcPortrait = ImportSprite(path);
        EditorUtility.SetDirty(dialogue);
        log.AppendLine("  Oksana's placeholder portrait: " + path);
    }

    const int PortraitW = 512, PortraitH = 535; //The dialogue portrait slot is 330 × 345 (not aspect-preserving)
    const int MeasurePixels = 400;
    static Color32[] measureWith, measureWithout; //The last MeasureDrawn renders (HeadCenter reads them)
    static Vector2 measureCenter;
    static float measureHalf;

    //The world rectangle her body covers in a square render of half-size `half` around `center`
    static bool MeasureDrawn(List<SpriteRenderer> body, Vector2 center, float half, out Rect drawn, System.Text.StringBuilder log)
    {
        drawn = default;
        measureCenter = center;
        measureHalf = half;
        measureWith = RenderPixels(center, half, MeasurePixels, MeasurePixels, log);
        foreach (var r in body) r.enabled = false;
        try { measureWithout = RenderPixels(center, half, MeasurePixels, MeasurePixels, log); }
        finally { foreach (var r in body) r.enabled = true; }
        if (measureWith == null || measureWithout == null) return false;

        int minX = MeasurePixels, minY = MeasurePixels, maxX = -1, maxY = -1;
        for (int y = 0; y < MeasurePixels; y++)
            for (int x = 0; x < MeasurePixels; x++)
                if (IsBody(x, y))
                {
                    minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                }
        if (maxX < 0)
        {
            log.AppendLine("  PROBLEM: Oksana's body draws nothing yet. Click into the Scene view once, then run Shtetl → Render Oksana Portrait.");
            return false;
        }
        if (minX == 0 || minY == 0 || maxX == MeasurePixels - 1 || maxY == MeasurePixels - 1)
            log.AppendLine("  note: her body reaches the edge of the measuring view; the portrait may be framed a little off");
        float unit = 2f * half / MeasurePixels;
        Vector2 origin = center - Vector2.one * half;
        drawn = Rect.MinMaxRect(origin.x + minX * unit, origin.y + minY * unit, origin.x + (maxX + 1) * unit, origin.y + (maxY + 1) * unit);
        return true;
    }

    static bool IsBody(int x, int y)
    {
        Color32 a = measureWith[y * MeasurePixels + x], b = measureWithout[y * MeasurePixels + x];
        return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) > 24;
    }

    //The horizontal middle of her head (the top 40% of her), so a hairstyle or a raised arm doesn't pull the frame aside
    static bool HeadCenter(Rect drawn, out float centerX)
    {
        centerX = 0f;
        float unit = 2f * measureHalf / MeasurePixels;
        Vector2 origin = measureCenter - Vector2.one * measureHalf;
        int fromY = Mathf.FloorToInt((drawn.yMax - drawn.height * 0.4f - origin.y) / unit), toY = Mathf.FloorToInt((drawn.yMax - origin.y) / unit);
        int minX = MeasurePixels, maxX = -1;
        for (int y = Mathf.Max(0, fromY); y < Mathf.Min(MeasurePixels, toY); y++)
            for (int x = 0; x < MeasurePixels; x++)
                if (IsBody(x, y)) { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); }
        if (maxX < 0) return false;
        centerX = origin.x + (minX + maxX + 1) / 2f * unit;
        return true;
    }

    static bool Render(Vector2 center, float orthoSize, int width, int height, string path, System.Text.StringBuilder log)
    {
        Color32[] pixels = RenderPixels(center, orthoSize, width, height, log);
        if (pixels == null) return false;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            return true;
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }
    }

    //What the game camera would show (same pipeline settings) in a width × height view, orthoSize = half its height
    static Color32[] RenderPixels(Vector2 center, float orthoSize, int width, int height, System.Text.StringBuilder log)
    {
        Camera main = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        GameObject go = EditorUtility.CreateGameObjectWithHideFlags("PortraitCamera", HideFlags.HideAndDontSave, typeof(Camera));
        Camera cam = go.GetComponent<Camera>();
        if (main != null) cam.CopyFrom(main);
        cam.enabled = false;
        cam.orthographic = true;
        cam.orthographicSize = orthoSize;
        cam.aspect = width / (float)height;
        cam.transform.position = new Vector3(center.x, center.y, main != null ? main.transform.position.z : -10f);

        var rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(width, height, RenderTextureFormat.ARGB32, 24)
        { sRGB = QualitySettings.activeColorSpace == ColorSpace.Linear });
        Texture2D tex = null;
        try
        {
            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            return tex.GetPixels32();
        }
        catch (System.Exception e)
        {
            log.AppendLine("  PROBLEM: portrait render failed: " + e.Message);
            return null;
        }
        finally
        {
            RenderTexture.ReleaseTemporary(rt);
            if (tex != null) Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }

    // ---------- Placeholder close-ups (C5a–c; no text in the art, Unity lays the "— S." line over the book) ----------

    const int PageW = 800, PageH = 600;

    static Sprite PlaceholderImage(string file, System.Action<Texture2D> draw, bool rewrite, System.Text.StringBuilder log)
    {
        string path = ArtFolder + file;
        if (!File.Exists(path) || rewrite)
        {
            var tex = new Texture2D(PageW, PageH, TextureFormat.RGB24, false);
            draw(tex);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            log.AppendLine("  placeholder close-up " + file);
        }
        return ImportSprite(path);
    }

    static void DrawDoorpost(Texture2D t)
    {
        Fill(t, 0, 0, PageW, PageH, new Color(0.72f, 0.66f, 0.58f)); //wall
        Fill(t, 330, 0, 140, PageH, new Color(0.80f, 0.75f, 0.66f)); //doorpost
        Fill(t, 470, 0, 330, PageH, new Color(0.36f, 0.27f, 0.20f)); //door
        Line(t, new Vector2(385, 250), new Vector2(415, 360), 14, new Color(0.38f, 0.32f, 0.27f)); //slanted groove
        Line(t, new Vector2(389, 252), new Vector2(419, 362), 4, new Color(0.88f, 0.84f, 0.76f)); //its lit edge
    }

    static void DrawArch(Texture2D t)
    {
        Color wall = new Color(0.83f, 0.79f, 0.71f), plaster = new Color(0.88f, 0.85f, 0.78f), edge = new Color(0.74f, 0.70f, 0.62f);
        Fill(t, 0, 0, PageW, PageH, wall);
        Arch(t, 400, 300, 170, 230, 12, edge, plaster);
        Fill(t, 0, 0, PageW, 70, new Color(0.45f, 0.22f, 0.22f)); //curtain top
    }

    static void DrawBook(Texture2D t)
    {
        Fill(t, 0, 0, PageW, PageH, new Color(0.40f, 0.29f, 0.20f)); //stand
        Fill(t, 60, 40, 330, 520, new Color(0.93f, 0.90f, 0.82f));
        Fill(t, 410, 40, 330, 520, new Color(0.93f, 0.90f, 0.82f));
        var rule = new Color(0.78f, 0.74f, 0.66f);
        var ink = new Color(0.25f, 0.25f, 0.40f);
        var random = new System.Random(7);
        for (int y = 80; y < 540; y += 36)
        {
            Fill(t, 80, y, 290, 2, rule);
            Fill(t, 430, y, 290, 2, rule);
            //Illegible handwriting: short strokes; the right page's middle band stays empty for the "— S." entry laid over it
            for (int page = 0; page < 2; page++)
            {
                if (page == 0 ? y > 200 && y < 400 : y > 110 && y < 490) continue;
                int x = (page == 0 ? 85 : 435) + random.Next(0, 20), end = x + 120 + random.Next(0, 150);
                while (x < end) { int w = 8 + random.Next(0, 22); Fill(t, x, y + 6, w, 3, ink); x += w + 5 + random.Next(0, 8); }
            }
        }
    }

    static void Fill(Texture2D t, int x, int y, int w, int h, Color c)
    {
        for (int i = Mathf.Max(0, x); i < Mathf.Min(t.width, x + w); i++)
            for (int j = Mathf.Max(0, y); j < Mathf.Min(t.height, y + h); j++)
                t.SetPixel(i, j, c);
    }

    static void Line(Texture2D t, Vector2 a, Vector2 b, float width, Color c)
    {
        int steps = Mathf.CeilToInt(Vector2.Distance(a, b));
        for (int s = 0; s <= steps; s++)
        {
            Vector2 p = Vector2.Lerp(a, b, s / (float)steps);
            Fill(t, (int)(p.x - width / 2f), (int)(p.y - width / 2f), (int)width, (int)width, c);
        }
    }

    //A round-topped niche: outline in edge colour, filled with plaster
    static void Arch(Texture2D t, int cx, int bottom, int halfWidth, int height, int border, Color edge, Color fill)
    {
        int springY = bottom + height - halfWidth;
        for (int x = cx - halfWidth - border; x <= cx + halfWidth + border; x++)
            for (int y = bottom - border; y <= bottom + height + border; y++)
            {
                float dx = x - cx, dy = Mathf.Max(0, y - springY);
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                bool inside = r <= halfWidth && y >= bottom;
                bool rim = !inside && r <= halfWidth + border && y >= bottom - border;
                if (inside) t.SetPixel(x, y, fill);
                else if (rim) t.SetPixel(x, y, edge);
            }
    }

    static Sprite ImportSprite(string path)
    {
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ---------- Validation ----------

    //Checks the data and the scene objects; text sizes are measured with the dialogue font (DEVELOPMENT_PLAN → "Dialogue UI fit")
    static string Validate()
    {
        var log = new System.Text.StringBuilder("House of Culture story validation:\n");
        int problems = 0;
        void Problem(string text) { problems++; log.AppendLine("  PROBLEM: " + text); }

        var dialogue = AssetDatabase.LoadAssetAtPath<NPCDialogue>(OksanaDialoguePath);
        //Measured on a copy of the real dialogue text (same font, canvas units); it is never saved
        var controller = Object.FindFirstObjectByType<DialogueController>(FindObjectsInactive.Include);
        if (controller == null || controller.dialogueText == null) return "House of Culture story validation: PROBLEM: no DialogueController text.";
        var probeObject = Object.Instantiate(controller.dialogueText.gameObject);
        probeObject.hideFlags = HideFlags.HideAndDontSave;
        probeObject.SetActive(true);
        var probe = probeObject.GetComponent<TMP_Text>();
        probe.enableAutoSizing = false;
        probe.textWrappingMode = TextWrappingModes.Normal;
        int Lines(string text, float size, float width)
        {
            probe.fontSize = size;
            probe.rectTransform.sizeDelta = new Vector2(width, 1000f);
            probe.text = text;
            probe.ForceMeshUpdate(true, true);
            return probe.textInfo.lineCount;
        }
        float Width(string text, float size) { probe.fontSize = size; return probe.GetPreferredValues(text, Mathf.Infinity, Mathf.Infinity).x; }

        try
        {
            if (dialogue == null) Problem("Oksana's dialogue is missing.");
            else
            {
                int n = dialogue.dialogueLines.Length;
                for (int i = 0; i < n; i++)
                    if (Lines(dialogue.dialogueLines[i], 36f, 679f) > 2) Problem($"Oksana line {i} needs more than 2 lines: {dialogue.dialogueLines[i]}");
                foreach (var choice in dialogue.choices)
                {
                    if (choice.dialogueIndex < 0 || choice.dialogueIndex >= n) Problem($"choice at line {choice.dialogueIndex} is outside the dialogue");
                    for (int i = 0; i < choice.choices.Length; i++)
                    {
                        if (choice.nextDialogueIndexes[i] < 0 || choice.nextDialogueIndexes[i] >= n) Problem($"choice '{choice.choices[i]}' leads outside the dialogue");
                        if (Width(choice.choices[i], 26f) + 40f > 650f) Problem($"choice too wide: {choice.choices[i]}");
                    }
                    if (dialogue.endDialogueLines[choice.dialogueIndex]) Problem($"line {choice.dialogueIndex} has choices but ends the dialogue");
                }
                //Every branch must end: walk each line forward until an end or a choice
                for (int i = 0; i < n; i++)
                {
                    int j = i;
                    while (j < n && !dialogue.endDialogueLines[j] && !dialogue.choices.Any(c => c.dialogueIndex == j)) j++;
                    if (j >= n) { Problem($"line {i} runs off the end of the dialogue"); break; }
                }
                if (dialogue.npcPortrait == null) Problem("Oksana has no portrait.");
                else if (!portraitPending && PortraitLooksEmpty()) Problem("Oksana's portrait shows no character: run Shtetl → Render Oksana Portrait.");
                log.AppendLine($"  Oksana: {n} lines, {dialogue.choices.Length} choice points, {dialogue.lineEvents.Length} line events");
            }

            foreach (var inspect in Object.FindObjectsByType<InspectPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                         .Where(p => p.transform.parent != null && (p.transform.parent.name == HallGroupName || p.transform.parent.name == SquareGroupName)))
            {
                var pages = new SerializedObject(inspect).FindProperty("pages");
                for (int i = 0; i < pages.arraySize; i++)
                {
                    string title = pages.GetArrayElementAtIndex(i).FindPropertyRelative("title").stringValue;
                    if (Width(title, 70f) > 600f) Problem($"popup title too wide: {title}");
                    if (pages.GetArrayElementAtIndex(i).FindPropertyRelative("image").objectReferenceValue == null) Problem($"{inspect.name} has no close-up image");
                }
            }
            foreach (var spot in Object.FindObjectsByType<ClueSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (string field in new[] { "notice", "altNotice" })
                {
                    string text = new SerializedObject(spot).FindProperty(field).stringValue;
                    if (!string.IsNullOrEmpty(text) && Lines(text, 24f, 330f) > 3) Problem($"notice too long: {text}");
                }

            Location hall = FindLocation("6");
            Transform group = hall.transform.Find(HallGroupName);
            string[] expected = { "Vytynanka Workshop Table", "Visitors' Book", "Tall Windows Light", "Plastered Arch Spot", "NPC Oksana" };
            foreach (string name in expected)
                if (group == null || group.Find(name) == null) Problem($"missing in the hall: {name}");
            if (group != null && group.Find("Inner Arch Groove") != null) Problem("the retired Inner Arch Groove is still in the hall");
            //The only mezuzah clues: the L2 case and the façade groove; nothing else may set a groove flag
            foreach (var spot in Object.FindObjectsByType<ClueSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (new SerializedObject(spot).FindProperty("flag").stringValue.Contains("groove")) Problem($"{spot.name} is an extra groove clue");
            //Interactions spread west to east: Oksana, workshop, book, arch
            float Xof(string name) => group != null && group.Find(name) != null ? group.Find(name).position.x : float.NaN;
            NPC oksanaNpc = group != null ? group.Find("NPC Oksana")?.GetComponentInChildren<NPC>(true) : null;
            float oksanaX = oksanaNpc != null ? oksanaNpc.transform.position.x : float.NaN, tableX = Xof("Vytynanka Workshop Table"), bookX = Xof("Visitors' Book"), archX = Xof("Plastered Arch Spot");
            if (!(oksanaX < tableX && tableX < bookX && bookX < archX))
                log.AppendLine($"  note: hall order west→east is not Oksana, workshop, book, arch (x {oksanaX:0.#}, {tableX:0.#}, {bookX:0.#}, {archX:0.#})");
            else log.AppendLine($"  hall layout x: Oksana {oksanaX:0.#}, workshop {tableX:0.#}, book {bookX:0.#}, arch {archX:0.#}");
            if (FindLocation("5").transform.Find(SquareGroupName + "/Facade Doorpost Groove") == null) Problem("missing on the square: Facade Doorpost Groove");

            //Oksana must stand: a solid collider that collides with the hall floor, feet on it
            NPC oksana = group != null ? group.Find("NPC Oksana")?.GetComponentInChildren<NPC>(true) : null;
            Transform floor = hall.transform.Find("Floor Collider");
            if (oksana != null)
            {
                Physics2D.SyncTransforms();
                Collider2D solid = SolidCollider(oksana);
                if (solid == null) Problem("Oksana has no solid collider: she would fall through the floor.");
                else if (floor == null) Problem("the hall's Floor Collider wasn't found");
                else
                {
                    if (Physics2D.GetIgnoreLayerCollision(solid.gameObject.layer, floor.gameObject.layer))
                        Problem($"Oksana's collider layer {solid.gameObject.layer} doesn't collide with the floor layer {floor.gameObject.layer}");
                    float gap = solid.bounds.min.y - floor.GetComponent<Collider2D>().bounds.max.y;
                    if (gap < -0.05f || gap > 0.3f) Problem($"Oksana's feet are {gap:0.##} from the floor");
                    else log.AppendLine($"  Oksana stands on the floor (gap {gap:0.##}, layer {solid.gameObject.layer})");
                }
            }

            var journal = Object.FindFirstObjectByType<JournalController>(FindObjectsInactive.Include);
            var topics = new SerializedObject(journal).FindProperty("allTopics");
            if (!Enumerable.Range(0, topics.arraySize).Any(i => (topics.GetArrayElementAtIndex(i).objectReferenceValue as JournalTopicData)?.topicId == "house_of_culture"))
                Problem("journal topic house_of_culture isn't registered");
            Quest synagogueLead = LoadAsset<Quest>(DataFolder + "Quests/LeadSynagogue.asset");
            if (!synagogueLead.handInOnComplete) Problem("LeadSynagogue isn't handed in on completion");
            //Both reveal paths (invitation, arch) must reach LeadSynagogue's own objective
            string target = synagogueLead.objectives.FirstOrDefault(o => o.type == ObjectiveType.ReachLocation)?.objectiveID;
            int reveals = dialogue != null ? dialogue.lineEvents.Count(e => e.reachLocation == target && !string.IsNullOrEmpty(target)) : 0;
            if (reveals != 2) Problem($"expected 2 reveal lines reaching '{target}', found {reveals}");
            Quest semen = AssetDatabase.LoadAssetAtPath<Quest>(LeadSemenPath);
            if (semen == null || semen.questID != LeadSemenId) Problem("LeadSemen is missing or has the wrong ID");
        }
        finally
        {
            Object.DestroyImmediate(probeObject);
        }

        log.AppendLine(problems == 0 ? "  all checks passed" : $"  {problems} PROBLEM(S)");
        return log.ToString();
    }

    // ---------- Helpers ----------

    static Transform Group(Transform parent, string name)
    {
        Transform group = parent.Find(name);
        if (group != null) return group;
        group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    //An existing child keeps its position; a new one is placed at (x, floorY)
    static GameObject Child(Transform group, string name, float x, float floorY, int layer, out bool created)
    {
        Transform t = group.Find(name);
        created = t == null;
        if (created)
        {
            t = new GameObject(name).transform;
            t.SetParent(group, false);
            t.position = new Vector3(x, floorY, 0f);
        }
        t.gameObject.layer = layer;
        return t.gameObject;
    }

    //Only a new trigger gets its size: a resized one (owner) is kept
    static void Trigger(GameObject go, Vector2 size, Vector2 offset)
    {
        if (go.TryGetComponent(out BoxCollider2D existing))
        {
            existing.isTrigger = true;
            return;
        }
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = size;
        box.offset = offset;
    }

    //A tinted placeholder block standing on its parent's floor point (made only once; the owner may replace it)
    static GameObject Visual(Transform parent, string name, Sprite square, Vector2 size, Color color, bool create)
    {
        Transform existing = parent.Find(name);
        if (existing != null || !create) return existing != null ? existing.gameObject : null;

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = square;
        sr.color = color;
        sr.sortingLayerName = "Background";
        sr.sortingOrder = 6; //In front of the hall placeholders (zones are 5)
        go.transform.localScale = new Vector3(size.x / square.bounds.size.x, size.y / square.bounds.size.y, 1f);
        go.transform.localPosition = new Vector3(0f, size.y / 2f, 0f);
        return go;
    }

    static void Save(Object asset, string path, bool fresh)
    {
        if (fresh) AssetDatabase.CreateAsset(asset, path);
        else EditorUtility.SetDirty(asset);
    }

    static T LoadAsset<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new System.Exception($"Asset not found: {path}");
        return asset;
    }

    static Location FindLocation(string id)
    {
        Location location = Object.FindObjectsByType<Location>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(l => l.LocationID == id);
        if (location == null) throw new System.Exception($"Location {id} not found.");
        return location;
    }

    static Transform FindDeep(Transform root, string name)
    {
        return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
    }

    static Transform FindSceneObject(string name)
    {
        return EditorSceneManager.GetActiveScene().GetRootGameObjects()
            .Select(g => FindDeep(g.transform, name)).FirstOrDefault(t => t != null);
    }

    static Transform FindPath(string path)
    {
        string[] parts = path.Split('/');
        GameObject root = EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == parts[0]);
        Transform t = root != null ? root.transform : null;
        for (int i = 1; t != null && i < parts.Length; i++) t = t.Find(parts[i]);
        if (t == null) throw new System.Exception($"Scene object not found: {path}");
        return t;
    }
}
