using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

//Current goal (top left), the notebook buttons with their keys (top right), a "saved" mark and the first controls hint.
public class Hud : MonoBehaviour
{
    public static Hud Instance { get; private set; }
    CanvasGroup group, saved, controls;
    TMP_Text goalTitle, goalText;
    GameObject goalPanel, boardDot;
    float savedUntil, controlsUntil, nextGoal;

    void Awake()
    {
        Instance = this;
        Canvas canvas = UIKit.Canvas("HUD", 5, transform);
        group = canvas.GetComponent<CanvasGroup>();
        RectTransform goal = UIKit.Rect(canvas.transform, "Goal", UIKit.TopLeft, new Vector2(26, -24), new Vector2(560, 104));
        UIKit.Box(goal, new Color32(38, 27, 30, 190));
        UIKit.Box(UIKit.Rect(goal, "Mark", new Vector2(0, .5f), Vector2.zero, new Vector2(8, 104)), UIKit.Glow);
        goalPanel = goal.gameObject;
        goalTitle = UIKit.Text(UIKit.Rect(goal, "Title", UIKit.TopLeft, new Vector2(28, -10), new Vector2(516, 36)), "", 28, UIKit.Glow, TextAlignmentOptions.Left, 18);
        goalText = UIKit.Text(UIKit.Rect(goal, "Text", UIKit.TopLeft, new Vector2(28, -46), new Vector2(516, 50)), "", 24, UIKit.Paper, TextAlignmentOptions.TopLeft, 16);

        HudButton(canvas, "Map  (M)", 0, () => TownMap.Instance.Toggle());
        boardDot = HudButton(canvas, "Family Story  (B)", 1, () => EvidenceBoard.Instance.Toggle());
        HudButton(canvas, "Journal  (Tab)", 2, () => { if (!GameFlow.Busy || MenuController.Instance.IsOpen) MenuController.Instance.Toggle(); });

        saved = UIKit.Rect(canvas.transform, "Saved", UIKit.BottomRight, new Vector2(-30, 24), new Vector2(240, 40)).gameObject.AddComponent<CanvasGroup>();
        UIKit.Text(UIKit.Fill(UIKit.Rect(saved.transform, "Text", UIKit.Center, Vector2.zero, Vector2.zero)), "Game saved", 24, UIKit.Paper, TextAlignmentOptions.Right);
        controls = UIKit.Rect(canvas.transform, "Controls", UIKit.Bottom, new Vector2(0, 40), new Vector2(1240, 70)).gameObject.AddComponent<CanvasGroup>();
        UIKit.Box((RectTransform)controls.transform, new Color32(38, 27, 30, 200));
        UIKit.Text(UIKit.Fill(UIKit.Rect(controls.transform, "Text", UIKit.Center, Vector2.zero, Vector2.zero), 20, 6, 20, 6),
            "Walk: A, D or arrows     Run: Shift     Look, talk, enter: E", 32, UIKit.Paper, TextAlignmentOptions.Center, 20);
        saved.alpha = controls.alpha = 0;
        saved.blocksRaycasts = controls.blocksRaycasts = false;
    }

    static GameObject HudButton(Canvas canvas, string label, int index, UnityEngine.Events.UnityAction action)
    {
        var button = UIKit.Button(canvas.transform, label, UIKit.TopRight, new Vector2(-26 - index * 268, -24), new Vector2(256, 58), action, 26);
        button.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None }; //Space and Enter belong to the game
        RectTransform dot = UIKit.Rect(button.transform, "New", UIKit.TopRight, new Vector2(8, 8), new Vector2(26, 26));
        UIKit.Pic(dot, "Story/UI/glow").color = UIKit.Glow;
        dot.gameObject.SetActive(false);
        return dot.gameObject;
    }

    public static void ShowSaved() { if (Instance != null) Instance.savedUntil = Time.unscaledTime + 1.6f; }
    public void ShowControls() => controlsUntil = Time.unscaledTime + 12f;

    void Update()
    {
        bool hidden = GameFlow.Busy;
        group.alpha = Mathf.MoveTowards(group.alpha, hidden ? 0 : 1, Time.unscaledDeltaTime * 6f);
        group.blocksRaycasts = !hidden;
        saved.alpha = Mathf.MoveTowards(saved.alpha, Time.unscaledTime < savedUntil ? .8f : 0, Time.unscaledDeltaTime * 2f);
        controls.alpha = Mathf.MoveTowards(controls.alpha, Time.unscaledTime < controlsUntil ? 1 : 0, Time.unscaledDeltaTime * 2f);
        if (Time.unscaledTime > nextGoal)
        {
            nextGoal = Time.unscaledTime + .4f;
            RefreshGoal();
            boardDot.SetActive(Evidence.Questions.Any(q => q.Ready && !q.Solved));
        }

        Keyboard keys = Keyboard.current;
        if (keys == null) return;
        if (keys.mKey.wasPressedThisFrame) TownMap.Instance.Toggle();
        if (keys.bKey.wasPressedThisFrame) EvidenceBoard.Instance.Toggle();
        if (keys.escapeKey.wasPressedThisFrame)
        {
            if (MenuController.Instance.IsOpen) MenuController.Instance.Toggle();
            else if (!GameFlow.Busy) MainMenu.Instance.ShowPause();
        }
    }

    void RefreshGoal()
    {
        QuestProgress goal = null;
        foreach (QuestProgress quest in QuestController.Instance.activeQuests)
            if (quest?.quest != null && (goal == null || goal.quest.optional || !quest.quest.optional)) goal = quest; //The newest main quest
        QuestObjective next = goal?.objectives.FirstOrDefault(o => !o.IsCompleted);
        goalPanel.SetActive(goal != null);
        if (goal == null) return;
        goalTitle.text = Loc.T(goal.quest.questName);
        goalText.text = next == null ? Loc.T("Done! Go back and tell them.")
            : Loc.T(next.description) + (next.requiredAmount > 1 ? $" ({next.currentAmount}/{next.requiredAmount})" : "");
    }
}
