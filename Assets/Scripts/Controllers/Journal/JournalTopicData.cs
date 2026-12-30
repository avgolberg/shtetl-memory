using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "JournalTopic", menuName = "Journal/Topic")]
public class JournalTopicData : ScriptableObject
{
    public string topicId;
    public List<JournalStageData> stages;

    //Clues found in any order: each line shows while its story flags allow it, after the stage lines.
    //Nothing extra is saved; the lines are rebuilt from the saved flags.
    public List<JournalFlagLine> flagLines = new();
    public string flagOnlyTitle; //Optional: the topic shows with this title when only its flag lines are known (no stage yet)
}

[System.Serializable]
public class JournalFlagLine
{
    public string flag; //Shown once this story flag is set
    public string requiresFlags; //Optional "a,b": also needs all of these (e.g. the answer after a reveal)
    public string hiddenByFlags; //Optional "a,b": hidden once any of these is set (e.g. an open question once answered)
    public string line;
}
