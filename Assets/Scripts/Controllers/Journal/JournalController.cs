using System.Collections.Generic;
using UnityEngine;

public class JournalController : MonoBehaviour
{
    public static JournalController Instance { get; private set; }
    [SerializeField] private List<JournalTopicData> allTopics;
    [SerializeField] Sprite journalIcon;
    [SerializeField] private Transform listContent;
    [SerializeField] private EntryBlockUI entryPrefab;

    private readonly Dictionary<string, JournalTopicRuntime> unlockedTopics = new();

    private readonly Dictionary<string, int> notifiedFrame = new(); //One popup per topic and frame

    public Sprite JournalIcon => journalIcon;

    private void Awake()
    {
        Instance = this;
        SaveController.FlagSet += OnFlagSet; //Also while the journal page is hidden
    }

    private void OnDestroy()
    {
        SaveController.FlagSet -= OnFlagSet;
    }

    public void UnlockOrUpdateTopic(string topicId, int stageIndex)
    {
        ApplyStage(topicId, stageIndex, true);
    }

    //Moves a topic on to a stage, filling in the stages before it (one popup, for the last one)
    public void AdvanceTopicTo(string topicId, int stageIndex)
    {
        int from = unlockedTopics.TryGetValue(topicId, out var runtime) ? runtime.currentStage + 1 : 0;
        for (int i = from; i <= stageIndex; i++)
        {
            ApplyStage(topicId, i, i == stageIndex);
        }
    }

    private void ApplyStage(string topicId, int stageIndex, bool notify)
    {
        JournalTopicData topicData = allTopics.Find(t => t.topicId == topicId);
        if (topicData == null) return;
        if (stageIndex < 0 || stageIndex >= topicData.stages.Count) return;

        if (!unlockedTopics.TryGetValue(topicId, out var runtime))
        {
            if (stageIndex != 0) return;

            JournalStageData stageData = topicData.stages[stageIndex];

            runtime = new JournalTopicRuntime
            {
                topicId = topicId,
                currentStage = stageIndex,
                currentTitle = stageData.title,
                lines = new List<string>(stageData.lines)
            };

            unlockedTopics.Add(topicId, runtime);
            if (notify) Notify(topicId, stageData.title);
            UpdateUI();
            return;
        }

        if (stageIndex <= runtime.currentStage)
            return;

        if (stageIndex != runtime.currentStage + 1)
            return;

        JournalStageData newStage = topicData.stages[stageIndex];
        runtime.currentStage = stageIndex;
        runtime.currentTitle = newStage.title;

        foreach (string line in newStage.lines)
        {
            if (!runtime.lines.Contains(line))
                runtime.lines.Add(line);
        }

        if (notify) Notify(topicId, newStage.title);
        UpdateUI();
    }

    public bool CanUnlockOrUpdateTopic(string topicId, int stageIndex)
    {
        JournalTopicData topicData = allTopics.Find(t => t.topicId == topicId);
        if (topicData == null) return false;
        if (stageIndex < 0 || stageIndex >= topicData.stages.Count) return false;

        if (!unlockedTopics.TryGetValue(topicId, out var runtime))
        {
            return stageIndex == 0;
        }

        if (stageIndex <= runtime.currentStage)
            return false;

        return stageIndex == runtime.currentStage + 1;
    }

    public void UpdateUI()
    {
        foreach (Transform child in listContent)
        {
            Destroy(child.gameObject);
        }

        foreach (var pair in unlockedTopics)
        {
            JournalTopicRuntime topic = pair.Value;
            JournalTopicData topicData = allTopics.Find(t => t.topicId == topic.topicId);
            List<string> lines = new(topic.lines);
            lines.AddRange(VisibleFlagLines(topicData));

            EntryBlockUI entry = Instantiate(entryPrefab, listContent);
            entry.Setup(topic.currentTitle, lines);
        }

        //Topics known so far only from clues (no stage unlocked yet)
        foreach (JournalTopicData topicData in allTopics)
        {
            if (topicData == null || unlockedTopics.ContainsKey(topicData.topicId) || string.IsNullOrEmpty(topicData.flagOnlyTitle))
                continue;

            List<string> lines = VisibleFlagLines(topicData);
            if (lines.Count == 0) continue;

            EntryBlockUI entry = Instantiate(entryPrefab, listContent);
            entry.Setup(topicData.flagOnlyTitle, lines);
        }
    }

    private static List<string> VisibleFlagLines(JournalTopicData topicData)
    {
        List<string> lines = new();
        if (topicData == null || topicData.flagLines == null || SaveController.Instance == null) return lines;

        foreach (JournalFlagLine flagLine in topicData.flagLines)
        {
            if (IsVisible(flagLine) && !lines.Contains(flagLine.line))
                lines.Add(flagLine.line);
        }
        return lines;
    }

    private static bool IsVisible(JournalFlagLine flagLine)
    {
        SaveController save = SaveController.Instance;
        return flagLine != null && !string.IsNullOrEmpty(flagLine.line) &&
               save.HasFlag(flagLine.flag) && save.HasAllFlags(flagLine.requiresFlags) && !save.HasAnyFlag(flagLine.hiddenByFlags);
    }

    //A new story flag may show clue lines: a popup names each topic that gained one
    private void OnFlagSet(string flag)
    {
        bool changed = false;
        foreach (JournalTopicData topicData in allTopics)
        {
            if (topicData == null || topicData.flagLines == null) continue;

            bool gained = topicData.flagLines.Exists(l => IsVisible(l) &&
                (l.flag == flag || ListsFlag(l.requiresFlags, flag)));
            if (!gained) continue;

            changed = true;
            string title = unlockedTopics.TryGetValue(topicData.topicId, out var runtime) ? runtime.currentTitle : topicData.flagOnlyTitle;
            if (!string.IsNullOrEmpty(title)) Notify(topicData.topicId, title);
        }

        if (changed) UpdateUI();
    }

    private static bool ListsFlag(string flags, string flag)
    {
        return !string.IsNullOrEmpty(flags) && System.Array.Exists(flags.Split(','), f => f.Trim() == flag);
    }

    private void Notify(string topicId, string title)
    {
        if (notifiedFrame.TryGetValue(topicId, out int frame) && frame == Time.frameCount) return;

        notifiedFrame[topicId] = Time.frameCount;
        ItemPickupUIController.Instance?.ShowItemPickup(title, journalIcon);
    }

    public List<JournalTopicSaveData> GetSaveData()
    {
        List<JournalTopicSaveData> result = new();

        foreach (var pair in unlockedTopics)
        {
            JournalTopicRuntime topic = pair.Value;

            result.Add(new JournalTopicSaveData
            {
                topicId = topic.topicId,
                unlockedStageIndex = topic.currentStage
            });
        }
        return result;
    }
    
    public void LoadFromSave(List<JournalTopicSaveData> saveData)
    {
        unlockedTopics.Clear();

        if (saveData == null)
        {
            UpdateUI();
            return;
        }

        foreach (var entry in saveData)
        {
            JournalTopicData topicData = allTopics.Find(t => t.topicId == entry.topicId);
            if (topicData == null) continue;

            int stageIndex = Mathf.Clamp(entry.unlockedStageIndex, 0, topicData.stages.Count - 1);

            List<string> combinedLines = new();
            for (int i = 0; i <= stageIndex; i++)
            {
                combinedLines.AddRange(topicData.stages[i].lines);
            }

            JournalTopicRuntime runtime = new JournalTopicRuntime
            {
                topicId = entry.topicId,
                currentStage = stageIndex,
                currentTitle = topicData.stages[stageIndex].title,
                lines = combinedLines
            };

            unlockedTopics[entry.topicId] = runtime;
        }

        UpdateUI();
    }
}