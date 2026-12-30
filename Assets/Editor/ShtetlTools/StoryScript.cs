using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

//Conversations written as text in code (see FullGameStory): lines, labels, choices and story events → an NPCDialogue asset.
public class StoryScript
{
    readonly List<string> lines = new();
    readonly List<bool> ends = new();
    readonly Dictionary<string, int> labels = new();
    readonly List<DialogueLineEvent> events = new();
    readonly List<(int line, (string text, string target, string requires, string hiddenBy)[] options)> choices = new();
    int Last => lines.Count - 1;

    public StoryScript Say(string text, string label = null)
    {
        if (label != null) labels[label] = lines.Count;
        lines.Add(text);
        ends.Add(false);
        return this;
    }
    public StoryScript End() { ends[Last] = true; return this; }
    public StoryScript Flags(string flags) { Event().setFlags = flags; return this; }
    public StoryScript Done(string objective) { Event().completeObjective = objective; return this; }
    public StoryScript Reaches(string location) { Event().reachLocation = location; return this; }
    public StoryScript Gives(Quest quest) { Event().startQuest = quest; return this; }
    public StoryScript Choice(params (string text, string target, string requires, string hiddenBy)[] options)
    {
        choices.Add((Last, options));
        return this;
    }
    public static (string, string, string, string) Opt(string text, string target, string requires = "", string hiddenBy = "") => (text, target, requires, hiddenBy);

    DialogueLineEvent Event()
    {
        DialogueLineEvent e = events.Find(x => x.lineIndex == Last);
        if (e == null) events.Add(e = new DialogueLineEvent { lineIndex = Last });
        return e;
    }

    public void Write(NPCDialogue d, string npcName, Sprite portrait, NPCDialogue voice, float pitch, float typing, string metFlag, string hub)
    {
        int n = lines.Count;
        d.npcName = npcName;
        if (portrait != null) d.npcPortrait = portrait;
        d.dialogueLines = lines.ToArray();
        d.autoProgressLines = Enumerable.Repeat(true, n).ToArray();
        d.endDialogueLines = ends.ToArray();
        d.questHandInIndex = new bool[n];
        d.journalUpdates = Enumerable.Range(0, n).Select(_ => new DialogueJournal()).ToArray();
        d.autoProgressDelay = 2.5f;
        d.typingSpeed = typing;
        d.voiceSounds = voice.voiceSounds;
        d.voiceVolume = voice.voiceVolume;
        d.voicePitch = pitch;
        d.quest = null;
        d.repeatDialogueIndex = labels[hub];
        d.repeatAfterFlag = metFlag;
        d.lineEvents = events.ToArray();
        d.choices = choices.Select(c => new DialogueChoice
        {
            dialogueIndex = c.line,
            choices = c.options.Select(o => o.text).ToArray(),
            nextDialogueIndexes = c.options.Select(o => labels[o.target]).ToArray(),
            givesQuest = new bool[c.options.Length],
            requiresFlags = c.options.Select(o => o.requires).ToArray(),
            hiddenByFlags = c.options.Select(o => o.hiddenBy).ToArray(),
        }).ToArray();
        EditorUtility.SetDirty(d);
    }
}
