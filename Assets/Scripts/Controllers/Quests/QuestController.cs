using System.Collections.Generic;
using UnityEngine;

public class QuestController : MonoBehaviour
{
    public static QuestController Instance { get; private set; }
    public List<QuestProgress> activeQuests = new();
    public List<string> handinQuestIDs = new();
    [SerializeField] Sprite questIcon;

    [SerializeField] private Transform listContent;
    [SerializeField] private EntryBlockUI entryPrefab;

    //Optional: quests are also found automatically if anything in the scene references them
    [SerializeField] private List<Quest> questDatabase = new();

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        InventoryController.Instance.OnInventoryChanged += CheckInventoryForQuests;
    }

    public void AcceptQuest(Quest quest)
    {
        if (IsQuestActive(quest.questID)) return;

        QuestProgress progress = new QuestProgress(quest);
        activeQuests.Add(progress);

        ApplyStoryFlags();
        CheckInventoryForQuests();

        //A lead that was already solved before it was given (e.g. the synagogue found before the invitation)
        //shows only its result, not "New quest"
        bool alreadySolved = quest.handInOnComplete && progress.IsCompleted;
        if (!alreadySolved && ItemPickupUIController.Instance != null)
        {
            ItemPickupUIController.Instance.ShowItemPickup(Loc.T("New quest:") + "\n" + Loc.T(quest.questName), questIcon);
        }

        HandInFinishedLeads(true);
        UpdateUI();
    }

    //Accepts a quest unless it is already active or done (story events, inspected finds, dialogue line events)
    public void StartQuest(Quest quest)
    {
        if (quest == null || IsQuestActive(quest.questID) || IsQuestHandedIn(quest.questID)) return;

        AcceptQuest(quest);
    }

    //Custom objectives are completed by story events (a solved mini-game, an inspected find).
    //The event is remembered, so a quest that is accepted later counts it too.
    public void CompleteObjective(string objectiveId)
    {
        if (string.IsNullOrEmpty(objectiveId)) return;

        SaveController.Instance.SetFlag(objectiveId);
        ApplyStoryFlags();
        HandInFinishedLeads(true);
        UpdateUI();
    }

    //Reached locations are remembered as flags too ("reached:<id>"), for quests accepted later
    public const string ReachedFlagPrefix = "reached:";

    private void ApplyStoryFlags()
    {
        foreach (QuestProgress quest in activeQuests)
        {
            foreach (QuestObjective objective in quest.objectives)
            {
                bool done = objective.type switch
                {
                    ObjectiveType.Custom => SaveController.Instance.HasFlag(objective.objectiveID),
                    ObjectiveType.ReachLocation => SaveController.Instance.HasFlag(ReachedFlagPrefix + objective.objectiveID),
                    _ => false
                };
                if (done)
                {
                    objective.currentAmount = objective.requiredAmount;
                }
            }
        }
    }

    //Quests marked handInOnComplete (leads with no NPC to report to) are handed in as soon as they are done
    private void HandInFinishedLeads(bool notify)
    {
        foreach (QuestProgress progress in activeQuests.ToArray())
        {
            Quest quest = progress.quest;
            if (quest == null || !quest.handInOnComplete || !progress.IsCompleted || IsQuestHandedIn(quest.questID)) continue;

            RewardsController.Instance?.GiveQuestReward(quest, null);
            HandInQuest(quest.questID);
            if (notify && ItemPickupUIController.Instance != null)
            {
                ItemPickupUIController.Instance.ShowItemPickup(Loc.T("Quest completed:") + "\n" + Loc.T(quest.questName), questIcon);
            }
        }
    }

    public bool CanCollectObjectiveItem(ItemType itemType)
    {
        foreach (var questProgress in activeQuests)
        {
            foreach (var objective in questProgress.objectives)
            {
                if (objective.IsCompleted)
                    continue;

                if (objective.type != ObjectiveType.CollectItem)
                    continue;

                if (objective.targetItemType == itemType)
                    return true;
            }
        }
        return false;
    }

    public bool IsQuestActive(string questID)
    {
        if (string.IsNullOrEmpty(questID))
            return false;

        activeQuests.RemoveAll(q => q == null);

        return activeQuests.Exists(q => q.QuestID == questID);
    }
    public void CheckInventoryForQuests()
    {
        Dictionary<int, int> itemCounts = InventoryController.Instance.GetItemCounts();

        foreach (QuestProgress quest in activeQuests)
        {
            foreach (QuestObjective questObjective in quest.objectives)
            {
                if (questObjective.type != ObjectiveType.CollectItem) continue;
                if (!int.TryParse(questObjective.objectiveID, out int itemID)) continue;

                int newAmount = itemCounts.TryGetValue(itemID, out int count) ? Mathf.Min(count, questObjective.requiredAmount) : 0;

                if (questObjective.currentAmount != newAmount)
                {
                    questObjective.currentAmount = newAmount;
                }
            }
        }
        UpdateUI();
    }

    public bool IsQuestCompleted(string questID)
    {
        QuestProgress quest = activeQuests.Find(q => q.QuestID == questID);
        return quest != null && quest.objectives.TrueForAll(o => o.IsCompleted);
    }

    public void HandInQuest(string questID)
    {
        QuestProgress questProgress = activeQuests.Find(q => q.QuestID == questID);
        if (questProgress == null) return;

        Quest quest = questProgress.quest;
        if (quest.consumeRequiredItemsOnHandIn)
        {
            if (!RemoveRequiredItemsFromInventory(questID))
            {
                return;
            }
        }
        else
        {
            if (!HasRequiredItemsForQuest(questID))
            {
                return;
            }
        }
        
        handinQuestIDs.Add(questID);
        activeQuests.Remove(questProgress);
        UpdateUI();
    }

    public bool IsQuestHandedIn(string questID)
    {
        return handinQuestIDs.Contains(questID);
    }

    public bool HasRequiredItemsForQuest(string questID)
    {
        QuestProgress quest = activeQuests.Find(q => q.QuestID == questID);
        if (quest == null) return false;

        Dictionary<int, int> requiredItems = new();

        foreach (QuestObjective objective in quest.objectives)
        {
            if (objective.type == ObjectiveType.CollectItem &&
                int.TryParse(objective.objectiveID, out int itemID))
            {
                requiredItems[itemID] = objective.requiredAmount;
            }
        }

        Dictionary<int, int> itemCounts = InventoryController.Instance.GetItemCounts();

        foreach (var item in requiredItems)
        {
            if (itemCounts.GetValueOrDefault(item.Key) < item.Value)
            {
                return false;
            }
        }

        return true;
    }

    public void NotifyLocationReached(string locationId)
    {
        if (string.IsNullOrEmpty(locationId)) return;

        SaveController.Instance.SetFlag(ReachedFlagPrefix + locationId);

        for (int i = activeQuests.Count - 1; i >= 0; i--)
        {
            var quest = activeQuests[i];
            if (quest.IsCompleted)
                continue;

            quest.TryCompleteReachLocation(locationId);
        }

        HandInFinishedLeads(true);
    }

    public bool RemoveRequiredItemsFromInventory(string questID)
    {
        QuestProgress quest = activeQuests.Find(q => q.QuestID == questID);
        if (quest == null) return false;

        if (!HasRequiredItemsForQuest(questID)) return false;

        Dictionary<int, int> requiredItems = new();

        foreach (QuestObjective objective in quest.objectives)
        {
            if (objective.type == ObjectiveType.CollectItem && int.TryParse(objective.objectiveID, out int itemID))
            {
                requiredItems[itemID] = objective.requiredAmount;
            }
        }

        foreach (var itemRequirement in requiredItems)
        {
            InventoryController.Instance.RemoveItemsFromInventory(itemRequirement.Key, itemRequirement.Value);
        }

        return true;
    }
    
    public void LoadQuestProgress(List<QuestProgress> savedQuests)
    {
        activeQuests = new();

        foreach (var saved in savedQuests ?? new())
        {
            if (saved == null) continue;

            //Saved object references are not stable between sessions, so resolve by ID
            Quest quest = GetQuestByID(saved.QuestID);
            if (quest == null)
            {
                Debug.LogWarning($"Saved quest '{saved.QuestID}' could not be resolved and was skipped.");
                continue;
            }

            saved.quest = quest;
            saved.questID = quest.questID;
            saved.objectives ??= new();
            activeQuests.Add(saved);
        }

        ApplyStoryFlags();
        CheckInventoryForQuests();
        HandInFinishedLeads(false);
        UpdateUI();
    }

    public Quest GetQuestByID(string questID)
    {
        if (string.IsNullOrEmpty(questID)) return null;

        Quest quest = questDatabase.Find(q => q != null && q.questID == questID);
        if (quest != null) return quest;

        //Every quest referenced by the scene (NPC dialogues, triggers, etc.) is loaded with it
        foreach (Quest loaded in Resources.FindObjectsOfTypeAll<Quest>())
        {
            if (loaded.questID == questID) return loaded;
        }
        return null;
    }

    public void UpdateUI()
    {
        foreach(Transform child in listContent)
        {
            Destroy(child.gameObject);
        }

        foreach(var quest in activeQuests)
        {
            if (quest.quest == null) continue;
            
            List<string> lines = new();

            foreach (var objective in quest.objectives)
            {
                lines.Add($"{Loc.T(objective.description)} ({objective.currentAmount}/{objective.requiredAmount})"); //Collect 5 Potions (0/5)
            }

            EntryBlockUI entry = Instantiate(entryPrefab, listContent);
            entry.Setup(quest.quest.questName, lines);
        }
    }

}
