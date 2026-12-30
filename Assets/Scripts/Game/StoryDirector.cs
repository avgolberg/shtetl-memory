using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//Starts quests from what the player already knows, in whatever order it was learnt, and saves the game at quiet moments.
public class StoryDirector : MonoBehaviour
{
    [System.Serializable]
    public class Rule
    {
        public string requires; //"a,b": all of these flags
        public string anyOf; //"a,b": and at least one of these (empty: no condition)
        public string unless; //"a,b": and none of these
        public Quest quest;
    }

    [SerializeField] List<Rule> rules = new();
    public static StoryDirector Instance { get; private set; }
    float saveAt = -1;

    void Awake() => Instance = this;
    void OnEnable() => SaveController.FlagSet += OnFlag;
    void OnDisable() => SaveController.FlagSet -= OnFlag;

    void Start()
    {
        MarkVisited();
        StartCoroutine(Apply());
    }

    void OnFlag(string flag)
    {
        saveAt = Time.unscaledTime + .6f;
        StartCoroutine(Apply());
    }

    //A frame later: the flag's own quest is finished first
    IEnumerator Apply()
    {
        yield return null;
        SaveController save = SaveController.Instance;
        foreach (Rule rule in rules)
            if (rule.quest != null && save.HasAllFlags(rule.requires) && !save.HasAnyFlag(rule.unless) &&
                (string.IsNullOrEmpty(rule.anyOf) || save.HasAnyFlag(rule.anyOf)))
                QuestController.Instance.StartQuest(rule.quest);
    }

    public static void MarkVisited()
    {
        SaveController save = SaveController.Instance;
        if (save != null && save.CurrentLocation != null) save.SetFlag("visited:" + save.CurrentLocation.LocationID);
    }

    public void SaveSoon() => saveAt = Time.unscaledTime + .3f;

    void Update()
    {
        if (saveAt < 0 || Time.unscaledTime < saveAt || GameFlow.Busy || !SaveController.Instance.HasSeenIntro) return;
        saveAt = -1;
        SaveController.Instance.SaveGame();
        Hud.ShowSaved();
    }
}
