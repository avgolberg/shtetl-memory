using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Quests/Quest")]
public class Quest : ScriptableObject
{
    public string questID;
    public string giverNpcId;
    public string questName;
    public string description;
    public bool consumeRequiredItemsOnHandIn = true;
    public bool optional; //Side story: never shown as the current goal while a main quest is open
    public bool handInOnComplete; //Leads with no NPC to report to: handed in (and rewarded) as soon as every objective is done
    public List<QuestObjective> objectives;
    public List<QuestReward> questRewards;

    //Called when scriptable obj is edited
    private void OnValidate()
    {
        if (string.IsNullOrEmpty(questID))
        {
            questID = questName.Replace(' ', '_') + "_" + Guid.NewGuid().ToString();
        }
    }
}

[Serializable]
public class QuestObjective
{
    public string objectiveID; //Match with item ID that you need to collect, enemy ID that you need to kill etc
    public string description;
    public ObjectiveType type;
    public ItemType targetItemType;
    public int requiredAmount;
    public int currentAmount;

    public bool IsCompleted => currentAmount >= requiredAmount;
}

public enum ObjectiveType { CollectItem, ReachLocation, TalkNPC, Custom }

[Serializable]
public class QuestProgress
{
    public string questID; //Stable ID used by saves; quest reference is re-resolved on load
    public Quest quest;
    public List<QuestObjective> objectives;

    public QuestProgress(Quest quest)
    {
        this.quest = quest;
        questID = quest.questID;
        objectives = new List<QuestObjective>();

        //Deep copy avoid modifying original
        foreach (var obj in quest.objectives)
        {
            objectives.Add(new QuestObjective
            {
                objectiveID = obj.objectiveID,
                description = obj.description,
                type = obj.type,
                targetItemType = obj.targetItemType,
                requiredAmount = obj.requiredAmount,
                currentAmount = 0
            });
        }
    }    
    public void TryCompleteReachLocation(string locationId)
    {
        bool updated = false;

        foreach (var objective in objectives)
        {
            if (objective.IsCompleted)
                continue;

            if (objective.type != ObjectiveType.ReachLocation)
                continue;

            if (objective.objectiveID != locationId)
                continue;

            objective.currentAmount = objective.requiredAmount;
            updated = true;
        }

        if (updated) QuestController.Instance.UpdateUI();
    }

    public bool IsCompleted => objectives.TrueForAll(o => o.IsCompleted);

    public string QuestID => !string.IsNullOrEmpty(questID) ? questID : quest != null ? quest.questID : null;
}

[Serializable]
public class QuestReward
{
    public RewardType type;
    public int rewardID; //ItemID etc
    public int amount = 1;
}

public enum RewardType { Item, Portal, MiniGame, Custom }
