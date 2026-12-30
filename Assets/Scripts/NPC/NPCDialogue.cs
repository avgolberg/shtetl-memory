using UnityEngine;

[CreateAssetMenu(fileName = "NewNPCDialogue", menuName = "NPC Dialogue")]
public class NPCDialogue : ScriptableObject
{
    public string npcName;
    public Sprite npcPortrait;

    public string[] dialogueLines;

    public bool[] autoProgressLines;
    public bool[] endDialogueLines; //Mark where dialogue ends
    public bool[] questHandInIndex;
    public DialogueJournal[] journalUpdates;
    public float autoProgressDelay = 1.5f;

    public float typingSpeed = 0.05f;

    public AudioClip[] voiceSounds;
    public float voiceVolume = 1f;
    public float voicePitch = 1f;
    public DialogueChoice[] choices;
    public Quest quest; //Quest NPC gives
    public int questInProgressIndex; //What does he say while quest in progress
    public int questCompletedIndex; //What does he say when quest completed
    public int repeatDialogueIndex = -1;
    public string repeatAfterFlag; //Optional: with this story flag the talk starts at repeatDialogueIndex (also after a reload)
    public DialogueLineEvent[] lineEvents; //Optional story events, run when their line has been shown
}

[System.Serializable]
public class DialogueChoice
{
    public int dialogueIndex; //Dialogue line where choices appear
    public string[] choices; //Player response options
    public int[] nextDialogueIndexes; //Where choice leads
    public bool[] givesQuest; //If choise gives quest
    //Optional, one entry per option, each a list of story flags such as "a,b" (missing or empty: always shown)
    public string[] requiresFlags; //Shown only when all these flags are set
    public string[] hiddenByFlags; //Hidden when any of these flags is set
}

//Story effects of one dialogue line. Each one is safe to repeat when the line is shown again.
[System.Serializable]
public class DialogueLineEvent
{
    public int lineIndex;
    public string setFlags; //"a,b"
    public string completeObjective; //Custom quest objective (remembered for quests accepted later)
    public string reachLocation; //ReachLocation objective id (remembered for quests accepted later)
    public Quest startQuest; //Accepted unless it is already active or done
    public string journalTopicId; //Optional: the topic is moved on to this stage (earlier stages are filled in)
    public int journalStage;
}

[System.Serializable]
public class DialogueJournal
{
    public bool trigger;
    public string topicId;
    public int stageIndex;
}