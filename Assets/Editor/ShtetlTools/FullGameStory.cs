using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static StoryScript;

//All story text and data added for the complete game: conversations, quests, journal. Facts: docs/STORY_SPEC.md and docs/GAME_BLUEPRINT.md.
public static class FullGameStory
{
    const string Data = "Assets/Scripts/Scriptable Objects/";
    const string Portraits = "Assets/Sprites/Story/Portraits/";
    public const string AllMemories = "memory_tailor,memory_klezmer,memory_friday,memory_peddler,memory_women";

    public static NPCDialogue Semen, Professor, Nadiia, Zina, Petro, HalynaLater;
    public static readonly List<Quest> Quests = new();
    public static readonly List<JournalTopicData> Topics = new();
    public static readonly List<StoryDirector.Rule> Rules = new();

    public static T Load<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new System.Exception("Asset not found: " + path);
        return asset;
    }

    static T Asset<T>(string path) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    public static void Write()
    {
        Quests.Clear(); Topics.Clear(); Rules.Clear();
        WriteQuests();
        WriteDialogues();
        WriteJournal();
    }

    // ---------- Quests ----------

    static Quest NewQuest(string file, string id, string title, string description, bool optional, params (string flag, string text)[] steps)
    {
        Quest q = Asset<Quest>(Data + "Quests/" + file + ".asset");
        q.questID = id; //Fixed: saves know the quest by it
        q.giverNpcId = "System";
        q.questName = title;
        q.description = description;
        q.consumeRequiredItemsOnHandIn = false;
        q.handInOnComplete = true;
        q.optional = optional;
        q.questRewards = new List<QuestReward>();
        q.objectives = steps.Select(s => new QuestObjective { objectiveID = s.flag, description = s.text, type = ObjectiveType.Custom, targetItemType = ItemType.Custom, requiredAmount = 1 }).ToList();
        EditorUtility.SetDirty(q);
        Quests.Add(q);
        return q;
    }

    static void Rule(Quest quest, string requires, string anyOf = "", string unless = "") =>
        Rules.Add(new StoryDirector.Rule { quest = quest, requires = requires, anyOf = anyOf, unless = unless });

    static Quest register;

    static void WriteQuests()
    {
        Quest school = Load<Quest>(Data + "Quests/LeadSchool.asset");
        school.handInOnComplete = true;
        school.description = "Find the school from the old class photo.";
        EditorUtility.SetDirty(school);
        foreach (string side in new[] { "FindWallet" })
        {
            Quest q = Load<Quest>(Data + "Quests/" + side + ".asset");
            q.optional = true;
            EditorUtility.SetDirty(q);
        }
        register = NewQuest("FindRegister", "Class_register_full_01", "A name in the register", "Search the old class register for my great-grandmother.", false,
            ("register_found", "Search the register in the college cupboard"));
        Rule(NewQuest("LeadLibrary", "Lead_library_full_02", "Lead: the library", "Neighbours helped with the wedding of Semen's parents. Somebody wrote it down.", false,
            ("notebook_found", "Find the wedding notebook in the library")), "semen_wedding_told");
        Rule(NewQuest("WhoWasNatan", "Who_was_Natan_full_03", "Who was Natan?", "The same name in two old papers.", false,
            ("register_found", "Find Feiga's father in the college register"),
            ("notebook_found", "Find the tailor in the library notebook"),
            ("board_natan", "Connect the two finds in Family Story (B)")), "", "register_found,notebook_found");
        Rule(NewQuest("AskSemenName", "Ask_name_full_04", "His name in Hebrew", "On the stones there are only Hebrew letters. Semen can write them.", false,
            ("semen_wrote_name", "Ask Semen to write Natan's name")), "board_natan");
        Rule(NewQuest("FindGrave", "Find_grave_full_05", "Natan's stone", "Somewhere in the old cemetery is the stone of Feiga's father.", false,
            ("grave_found", "Compare the letters on the gravestones")), "semen_wrote_name");
        Rule(NewQuest("ReadLetter", "Read_letter_full_06", "To my father", "The letter was for him.", false,
            ("letter_read", "Read the letter at Natan's grave")), "grave_found");
        Rule(NewQuest("GoHome", "Go_home_full_07", "The way home", "I know who she was. There may still be people to talk to.", false,
            ("epilogue_seen", "When ready: tell Semen, or use the map (M)")), "letter_read");
        Rule(NewQuest("MarketMemories", "Market_memories_full_08", "Old things talk", "Zina says that old things like to talk.", true,
            ("memory_tailor", "The old iron"), ("memory_klezmer", "The violin"), ("memory_friday", "The fish scales"),
            ("memory_peddler", "The peddler's case"), ("memory_women", "The bundle by the well")), "", "zina_met," + AllMemories);
    }

    // ---------- Conversations ----------

    static Sprite Portrait(string name) => Load<Sprite>(Portraits + name + ".png");

    static void WriteDialogues()
    {
        var elder = Load<NPCDialogue>(Data + "NPC Dialogues/JoshNPCDialogue.asset");
        var woman = Load<NPCDialogue>(Data + "NPC Dialogues/MariaNPCDialogue.asset");
        var man = Load<NPCDialogue>(Data + "NPC Dialogues/ArnoldNPCDialogue.asset");

        var s = new StoryScript();
        s.Say("Shh. I'm just saying good morning to them.")
         .Say("Good morning, stones. Good morning, young one.")
         .Say("I'm Semen. I come here almost every day.").Flags("met_semen");
        s.Say("What would you like to know?", "hub").Choice(
            Opt("Oksana says you know the old synagogue.", "synagogue", "hoc_synagogue_revealed", "semen_asked_synagogue"),
            Opt("I found this wedding invitation.", "wedding", "house_finds_seen", "semen_wedding_told"),
            Opt("Can you read this letter?", "envelope", "", "envelope_seen,board_natan"),
            Opt("Her father was Natan ben Shlomo.", "name", "board_natan", "semen_wrote_name"),
            Opt("I can't find the stone.", "hint", "semen_wrote_name", "grave_found"),
            Opt("I read him the letter.", "after", "letter_read", "semen_after_letter"),
            Opt("I think I'm ready to go home.", "home", "letter_read"),
            Opt("Why do you come here every day?", "life", "", "semen_life_told"),
            Opt("Why is the wall in this photo bare?", "wall", "semen_wedding_told", "wall_told"),
            Opt("Are you the S. in the visitors' book?", "book", "hoc_clue_book,semen_wedding_told", "semen_is_s"),
            Opt("The river gives life back?", "mikvah", "river_heard", "mikvah_known"),
            Opt("Why are there animals on the stones?", "symbols", "semen_life_told", "semen_symbols"),
            Opt("Goodbye.", "bye"));
        s.Say("The House of Culture. My parents prayed there.", "synagogue")
         .Say("People argued there, and sang, and made peace.")
         .Say("The building is still standing. That is a lot.").Done("semen_asked_synagogue").End();
        s.Say("Where did you find this?", "wedding")
         .Say("Rivka and David. 1937.")
         .Say("These are my parents.")
         .Say("I have never seen this. Never in my life.")
         .Say("My mother said the neighbours helped with everything.")
         .Say("The library was once a house of help for the poor.")
         .Say("There must be a notebook. Ask Nadiia, the librarian.").Flags("semen_wedding_told").End();
        s.Say("Yiddish. Old handwriting. My mother wrote like this.", "envelope")
         .Say("\"To my father.\" That is all it says outside.")
         .Say("Find out who he was. Then we can open it.").Flags("envelope_seen").End();
        s.Say("Natan ben Shlomo. So he sewed my mother's dress...", "name")
         .Say("And your great-grandmother was his daughter.")
         .Say("Give me your pencil. Hebrew goes from right to left.")
         .Say("There is no surname on our stones.")
         .Say("Only the name, and the name of the father. Like this.").Done("semen_wrote_name")
         .Say("I think I have seen him here. Take the letter with you.").End();
        s.Say("Read slowly, from the right. The first letter is a hook.", "hint")
         .Say("And he helped people. A stork means kindness.").End();
        s.Say("My parents left in time, in 1941. Their families stayed.", "life")
         .Say("I was born after the war, in 1946.")
         .Say("Now I'm seventy, and I clean the stones.")
         .Say("Somebody should.").Flags("semen_life_told").End();
        s.Say("Ah. One square without paint. You have good eyes.", "wall")
         .Say("It is for the Temple in Jerusalem. It was destroyed.")
         .Say("While there is no Temple, no home is complete.")
         .Say("So people left a small piece of wall bare.").Flags("wall_told").End();
        s.Say("You found me out. Yes, I wrote that.", "book")
         .Say("I stood in the hall where my parents were married.")
         .Say("I waited to feel something. Then the choir started.")
         .Say("My mother was silent about the war. The whole street was.").Flags("semen_is_s").End();
        s.Say("Who told you that? The fisherman? He is right.", "mikvah")
         .Say("It was the mikvah. A place to wash and begin again.")
         .Say("Usually it is built even before the synagogue.")
         .Say("Here the river was good enough.").Flags("mikvah_known").End();
        s.Say("They are names, and wishes.", "symbols")
         .Say("A lion for Leib. A deer for Hirsh. A bird for Feiga.")
         .Say("Leave a small stone when you visit. It means: I was here.").Flags("semen_symbols").End();
        s.Say("Good. He waited a long time for his mail.", "after")
         .Say("Say his name sometimes. Then he is not only a stone.")
         .Say("And if you see Petro on the forest road, tell him too.").Flags("semen_after_letter").End();
        s.Say("Then you have what you came for?", "home").Choice(
            Opt("Yes. I'm going home.", "leave"), Opt("Not yet.", "stay"));
        s.Say("Light the candles on Friday. Safe road, young one.", "leave").Flags("go_home").End();
        s.Say("Good. There is always one more thing to see.", "stay").End();
        s.Say("Go in peace. I'm not going anywhere.", "bye").End();
        Semen = Talk("Semen", s, "Semen", "semen", elder, .82f, .055f, "met_semen");

        s = new StoryScript();
        s.Say("Careful! Wet paint. No, wait. That one is dry.")
         .Say("I'm Professor Levko. I teach drawing. And paper!").Flags("prof_met");
        s.Say("Now, where are my glasses? How can I help you?", "hub").Choice(
            Opt("This class photo: was it taken here?", "photo", "house_finds_seen", "school_known"),
            Opt("What was here before the college?", "school", "", "school_known"),
            Opt("I found her! Feiga Shapiro.", "found", "register_found", "prof_told_found"),
            Opt("Look, I made a vytynanka!", "paper", "vytynanka_made", "prof_saw_vytynanka"),
            Opt("Goodbye.", "bye"));
        s.Say("Let me see... Yes! That is our big window.", "photo");
        s.Say("Before the war, this was a Jewish school.", "school")
         .Say("Boys and girls learned together, in Yiddish.")
         .Say("Almost every child could read. People were proud of it.")
         .Say("Nothing is left of the school. Only one old register.")
         .Say("It is in the cupboard. I copied the names. Go on, look.").Flags("school_known").Reaches("school").Gives(register).End();
        s.Say("Feiga! In Yiddish it means a bird.", "found")
         .Say("And a tailor's daughter. He may be in other old papers.")
         .Say("Nadiia in the library knows them all.").Flags("prof_told_found").End();
        s.Say("Oh! Give it here. Crooked. And beautiful!", "paper")
         .Say("Jews had this art too. It is called reyzele, little rose.")
         .Say("In our villages, women cut them. There, men and schoolboys.")
         .Say("They put them in the windows for a holiday, Shavuot.")
         .Say("Two peoples, and the same pair of scissors.").Flags("prof_saw_vytynanka").End();
        s.Say("If you see my glasses, tell them I'm worried.", "bye").End();
        Professor = Talk("Professor", s, "Levko", "professor", man, 1.05f, .042f, "prof_met");

        s = new StoryScript();
        s.Say("Shh! Oh, there's nobody here. Speak freely.")
         .Say("I'm Nadiia. I have read everything on these shelves.")
         .Say("Only not the top one. My knees are against it.").Flags("nadiia_met");
        s.Say("What are you looking for, dear?", "hub").Choice(
            Opt("Who helped with a wedding in 1937?", "wedding", "semen_wedding_told", "nadiia_notebook"),
            Opt("Is there anything from before the war?", "old", "", "nadiia_notebook,semen_wedding_told"),
            Opt("What was this house before?", "house", "", "nadiia_house"),
            Opt("I found Natan the tailor.", "natan", "notebook_found", "nadiia_natan"),
            Opt("Goodbye.", "bye"));
        s.Say("The heart of help. That is what people called it.", "house")
         .Say("They collected money here, for widows and poor brides.")
         .Say("Whole families lived through the winter because of it.").Flags("nadiia_house").End();
        s.Say("Then you need the little notebook.", "wedding");
        s.Say("We have one thing. It has no author and no title.", "old")
         .Say("By 1937 the charity was closed. But people still helped.")
         .Say("And somebody wrote it all down, for themselves.")
         .Say("It is on the reading table. Turn the pages gently.").Flags("nadiia_notebook").End();
        s.Say("\"He took no money.\" I like this man.", "natan")
         .Say("Ben Shlomo means the son of Shlomo.")
         .Say("Put it next to the other things you have found.").Flags("nadiia_natan").End();
        s.Say("Come back. The books get lonely.", "bye").End();
        Nadiia = Talk("Nadiia", s, "Nadiia", "nadiia", woman, 1.05f, .052f, "nadiia_met");

        s = new StoryScript();
        s.Say("Everything here is old. Me too! Ha!")
         .Say("I'm Zina. Look around. Old things like to talk.").Flags("zina_met");
        s.Say("Do you see something you like?", "hub").Choice(
            Opt("Where are these things from?", "things", "", "zina_things"),
            Opt("How much is the violin?", "violin", "", "zina_violin"),
            Opt("I looked at all of them.", "all", AllMemories, "zina_all"),
            Opt("Goodbye.", "bye"));
        s.Say("From attics. People clean a house and bring me boxes.", "things")
         .Say("An iron, a violin, a case. Nobody asks whose they were.")
         .Say("You ask. So look at them well.").Flags("zina_things").End();
        s.Say("For you? One hundred. For others, one hundred and ten.", "violin")
         .Say("It has no strings. But it remembers a few songs.").Flags("zina_violin").End();
        s.Say("And? You have a different face now.", "all")
         .Say("Fridays were the big day here. Half the town came.")
         .Say("Now I sell what is left. Somebody has to keep it.").Flags("zina_all").End();
        s.Say("Come back with money. Or without. I like company.", "bye").End();
        Zina = Talk("Zina", s, "Zina", "zina", woman, .95f, .04f, "zina_met");

        s = new StoryScript();
        s.Say("Hi there! Are you looking for something?").Choice(Opt("Excuse me... is this the way to Ladanivka?", "way"));
        s.Say("Yes, you're on the right road. Keep going right.", "way")
         .Say("I'm Petro. My family has always lived here.").Flags("petro_met").End();
        s.Say("Hello again! How is it going?", "hub").Choice(
            Opt("I read a letter. It is about your family.", "letter", "letter_read", "petro_told"),
            Opt("Did you know the Jewish families here?", "before", "", "petro_asked,letter_read"),
            Opt("Goodbye.", "bye"));
        s.Say("My grandfather did. He was a Petro too.", "before")
         .Say("He worked with a tailor before the war.")
         .Say("He never said much about it. He just looked at the road.").Flags("petro_asked").End();
        s.Say("\"Petro's family hid me.\" Let me read that again...", "letter")
         .Say("That was my grandfather. He told us only once.")
         .Say("There was a girl in our house. For three years.")
         .Say("If anyone found her, they would all die. They knew that.")
         .Say("He called her Little Bird. I thought it was a story.")
         .Say("So she lived. She really lived!")
         .Say("Thank you. My father should have heard this.").Flags("petro_told").End();
        s.Say("Good luck! The road is easy from here.", "bye").End();
        Petro = Load<NPCDialogue>(Data + "NPC Dialogues/ArnoldNPCDialogue.asset");
        AudioClip[] voices = Petro.voiceSounds;
        s.Write(Petro, "Petro", null, Petro, Petro.voicePitch, .045f, "petro_met", "hub");
        Petro.voiceSounds = voices;

        s = new StoryScript();
        s.Say("My friend loved the flowers, by the way!").Flags("halyna_done");
        s.Say("Is there any news, dear?", "hub").Choice(
            Opt("Her name was Feiga Shapiro.", "name", "register_found", "halyna_told"),
            Opt("She lived. A family hid her.", "lived", "letter_read,halyna_told", "halyna_lived"),
            Opt("Not yet.", "bye", "", "register_found"),
            Opt("Goodbye.", "bye", "register_found"));
        s.Say("Feiga. Shapiro. So they had a name.", "name")
         .Say("All my life I said \"the people before us\".")
         .Say("I will write it down and hang it by the door.").Flags("halyna_told").End();
        s.Say("Oh, my dear. Come here.", "lived")
         .Say("Then this is your house too. Come any time.").Flags("halyna_lived").End();
        s.Say("Good luck with your search, dear.", "bye").End();
        HalynaLater = Load<NPCDialogue>(Data + "NPC Dialogues/Halyna NPCDialogue  Part4.asset");
        s.Write(HalynaLater, HalynaLater.npcName, null, HalynaLater, HalynaLater.voicePitch, HalynaLater.typingSpeed, "halyna_done", "hub");

        LineFlag("Halyna NPCDialogue  Part2", 0, "halyna_story");
        LineFlag("MariaNPCDialogue", 5, "kashrut_known");
        LineFlag("NollanNPCDialogue", 5, "river_heard");
        Answer("MariaNPCDialogue", "My great-grandmother made it without meat.", "My great-grandma made it without meat.");
        Answer("Halyna NPCDialogue  Part0", "Sorry. I'm looking for the house in this photo.", "Sorry. I'm looking for this house.");
        var pavlo = Load<NPCDialogue>(Data + "NPC Dialogues/JoshNPCDialogue.asset");
        pavlo.npcName = "Pavlo";
        pavlo.npcPortrait = Portrait("pavlo");
        pavlo.voicePitch = 1f;
        EditorUtility.SetDirty(pavlo);
        var oksana = Load<NPCDialogue>(Data + "NPC Dialogues/Oksana NPCDialogue.asset");
        oksana.npcPortrait = Portrait("oksana");
        EditorUtility.SetDirty(oksana);
    }

    static NPCDialogue Talk(string file, StoryScript script, string name, string portrait, NPCDialogue voice, float pitch, float typing, string met)
    {
        var d = Asset<NPCDialogue>(Data + "NPC Dialogues/" + file + " NPCDialogue.asset");
        script.Write(d, name, Portrait(portrait), voice, pitch, typing, met, "hub");
        return d;
    }

    static void Answer(string file, string old, string shorter)
    {
        var d = Load<NPCDialogue>(Data + "NPC Dialogues/" + file + ".asset");
        foreach (DialogueChoice c in d.choices)
            for (int i = 0; i < c.choices.Length; i++) if (c.choices[i] == old) c.choices[i] = shorter;
        EditorUtility.SetDirty(d);
    }

    static void LineFlag(string file, int line, string flag)
    {
        var d = Load<NPCDialogue>(Data + "NPC Dialogues/" + file + ".asset");
        var events = (d.lineEvents ?? new DialogueLineEvent[0]).ToList();
        DialogueLineEvent e = events.Find(x => x.lineIndex == line);
        if (e == null) events.Add(e = new DialogueLineEvent { lineIndex = line });
        if (string.IsNullOrEmpty(e.setFlags)) e.setFlags = flag;
        else if (!e.setFlags.Split(',').Contains(flag)) e.setFlags += "," + flag;
        d.lineEvents = events.ToArray();
        EditorUtility.SetDirty(d);
    }

    // ---------- Journal ----------

    static void Topic(string file, string id, string title, params (string flag, string line)[] lines)
    {
        var t = Asset<JournalTopicData>(Data + "Journal/" + file + ".asset");
        t.topicId = id;
        t.flagOnlyTitle = title;
        t.stages = new List<JournalStageData>();
        t.flagLines = lines.Select(l => new JournalFlagLine { flag = l.flag, line = "● " + l.line, requiresFlags = "", hiddenByFlags = "" }).ToList();
        EditorUtility.SetDirty(t);
        Topics.Add(t);
    }

    static void WriteJournal()
    {
        Topic("Feiga", "feiga", "My great-grandmother",
            ("board_home", "The house in her photo was really her home."),
            ("board_habits", "Her habits were Jewish traditions. She kept them in secret."),
            ("register_found", "In the class register of 1932: Feiga Shapiro, born in 1922."),
            ("board_name", "Faina was Feiga. In Yiddish, Feiga means a bird."),
            ("board_natan", "Her father was Natan ben Shlomo Shapiro, a tailor."),
            ("letter_read", "Petro's family hid her for three years. She never came back."),
            ("board_saved", "Petro on the forest road is the grandson of that Petro."));
        Topic("Natan", "natan", "Natan the tailor",
            ("notebook_found", "In 1937 he sewed a wedding dress and took no money."),
            ("board_wedding", "Neighbours paid for the wedding of Rivka and David together."),
            ("semen_wrote_name", "On a gravestone there is only his name and his father's name."),
            ("grave_found", "His stone has two storks. A stork means kindness."));
        Topic("Semen", "semen", "Semen",
            ("met_semen", "He takes care of the old Jewish cemetery."),
            ("semen_wedding_told", "Rivka and David from the invitation were his parents."),
            ("semen_life_told", "He was born in 1946. His parents left in time, in 1941."),
            ("semen_is_s", "He is the S. from the visitors' book."));
        Topic("SchoolLife", "school_life", "The Jewish school",
            ("school_known", "Today's art college was a Jewish school before the war."),
            ("school_known", "Boys and girls learned together, in Yiddish."),
            ("prof_saw_vytynanka", "Jews cut paper too: reyzele, for the holiday of Shavuot."));
        Topic("HouseOfHelp", "house_of_help", "The house of help",
            ("nadiia_house", "Today's library was a house of help for the poor."),
            ("nadiia_notebook", "Later people still helped each other, and wrote it down."));
        Topic("Traditions", "traditions", "Old traditions",
            ("wall_told", "One bare square on the wall is for the Temple in Jerusalem."),
            ("mikvah_known", "The river was the mikvah: a place to wash and begin again."),
            ("semen_symbols", "Animals on gravestones are often names: lion, deer, bird."),
            ("semen_symbols", "A small stone on a grave means: I was here."));
        Topic("MarketDay", "market_day", "The Friday market",
            ("memory_tailor", "The tailor knew everybody who walked past his window."),
            ("memory_klezmer", "Klezmer musicians played, and the children danced."),
            ("memory_friday", "Before Shabbat, people bought fish and baked challah."),
            ("memory_peddler", "The peddler carried buttons, ribbons and news."),
            ("memory_women", "Two women whispered about the mikvah."));
    }
}
