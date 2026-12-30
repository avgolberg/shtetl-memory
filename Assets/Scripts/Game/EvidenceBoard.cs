using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//"Family Story": choose a question, then the two finds that answer it together. Mistakes cost nothing:
//after two the notebook gives a hint, after four the right cards glow.
public class EvidenceBoard : MonoBehaviour
{
    public static EvidenceBoard Instance { get; private set; }
    Canvas canvas;
    Transform questions, cards;
    TMP_Text heading, note;
    Evidence.Question current;
    readonly List<string> picked = new();
    readonly Dictionary<string, int> misses = new();
    int openedFrame;
    public bool IsOpen => canvas != null && canvas.gameObject.activeSelf;

    void Awake()
    {
        Instance = this;
        canvas = UIKit.Canvas("Family Story", 30, transform);
        UIKit.Box(UIKit.Fill(UIKit.Rect(canvas.transform, "Dim", UIKit.Center, Vector2.zero, Vector2.zero)), new Color(.08f, .05f, .06f, .72f), null, true);
        Transform panel = UIKit.Panel(canvas.transform, "Panel", UIKit.Center, Vector2.zero, new Vector2(1760, 980)).transform;
        UIKit.Text(UIKit.Rect(panel, "Title", UIKit.Top, new Vector2(0, -34), new Vector2(900, 70)), "Family Story", 56, UIKit.Ink);
        UIKit.Close(panel, Close);
        questions = UIKit.Rect(panel, "Questions", UIKit.TopLeft, new Vector2(60, -130), new Vector2(500, 660));
        cards = UIKit.Rect(panel, "Cards", UIKit.TopLeft, new Vector2(600, -180), new Vector2(1100, 610));
        heading = UIKit.Text(UIKit.Rect(panel, "Heading", UIKit.TopLeft, new Vector2(600, -122), new Vector2(1100, 50)), "", 32, UIKit.Accent, TextAlignmentOptions.Left, 22);
        RectTransform strip = UIKit.Rect(panel, "Note", UIKit.Bottom, new Vector2(0, 46), new Vector2(1640, 120));
        UIKit.Box(strip, new Color32(255, 248, 230, 210));
        note = UIKit.Text(UIKit.Fill(UIKit.Rect(strip, "Text", UIKit.Center, Vector2.zero, Vector2.zero), 30, 8, 30, 8), "", 32, UIKit.Ink, TextAlignmentOptions.Center, 20);
        canvas.gameObject.SetActive(false);
    }

    public void Toggle()
    {
        if (IsOpen) Close();
        else if (!GameFlow.Busy) Open();
    }

    void Open()
    {
        PauseController.SetPause(true);
        canvas.gameObject.SetActive(true);
        openedFrame = Time.frameCount;
        Sfx.Play("sfx_page");
        picked.Clear();
        current = Evidence.Questions.FirstOrDefault(q => q.Ready && !q.Solved);
        Refresh();
        Say(current != null ? "Choose two finds that answer the question together."
            : "Look around the town and talk to people. New finds appear here.");
    }

    public void Close()
    {
        canvas.gameObject.SetActive(false);
        PauseController.SetPause(false);
    }

    void Update()
    {
        if (IsOpen && Time.frameCount > openedFrame && Keyboard.current?.escapeKey.wasPressedThisFrame == true) Close();
    }

    void Say(string text) => note.text = Loc.T(text);

    void Refresh()
    {
        UIKit.Empty(questions);
        UIKit.Empty(cards);
        int row = 0;
        foreach (Evidence.Question question in Evidence.Questions.Where(q => q.Visible))
        {
            Evidence.Question q = question;
            RectTransform rect = UIKit.Rect(questions, "Question " + q.id, UIKit.TopLeft, new Vector2(0, -row++ * 92), new Vector2(500, 82));
            Image box = UIKit.Box(rect, q.Solved ? new Color32(176, 193, 160, 255) : q == current ? (Color)UIKit.Glow : new Color32(226, 208, 170, 255), null, true);
            UIKit.Clickable(rect, box, () => Pick(q));
            string mark = q.Solved ? "Found out" : q.Ready ? "Ready to connect" : "Something is missing";
            UIKit.Text(UIKit.Rect(rect, "Text", UIKit.TopLeft, new Vector2(18, -8), new Vector2(464, 40)), q.text, 28, UIKit.Ink, TextAlignmentOptions.Left, 18);
            UIKit.Text(UIKit.Rect(rect, "State", UIKit.BottomLeft, new Vector2(18, 6), new Vector2(464, 28)), mark, 20, q.Ready && !q.Solved ? UIKit.Accent : UIKit.Wood, TextAlignmentOptions.Left);
        }
        heading.text = Loc.T(current == null ? "What I have found" : current.text);

        bool showAnswer = current != null && !current.Solved && Misses(current) >= 4;
        int i = 0;
        foreach (Evidence.Card card in Evidence.Cards.Where(c => c.Known))
        {
            Evidence.Card c = card;
            const float w = 210, h = 192;
            RectTransform rect = UIKit.Rect(cards, "Card " + c.id, UIKit.TopLeft, new Vector2(i % 5 * (w + 10), -(i / 5) * (h + 12)), new Vector2(w, h));
            i++;
            bool chosen = picked.Contains(c.id), glow = showAnswer && (c.id == current.a || c.id == current.b);
            Image back = UIKit.Box(rect, chosen ? UIKit.Accent : glow ? UIKit.Glow : (Color)new Color32(252, 244, 224, 255), null, true);
            UIKit.Clickable(rect, back, () => Choose(c));
            Image picture = UIKit.Box(UIKit.Rect(rect, "Picture", UIKit.Top, new Vector2(0, -8), new Vector2(w - 16, 138)), Color.white, Evidence.Picture(c.id));
            picture.type = Image.Type.Simple;
            picture.preserveAspect = true;
            UIKit.Text(UIKit.Rect(rect, "Title", UIKit.Bottom, new Vector2(0, 6), new Vector2(w - 12, 34)), c.title, 22, chosen ? UIKit.Paper : UIKit.Ink, TextAlignmentOptions.Center, 14);
        }
    }

    int Misses(Evidence.Question q) => misses.TryGetValue(q.id, out int n) ? n : 0;

    void Pick(Evidence.Question question)
    {
        current = question;
        picked.Clear();
        Refresh();
        Say(question.Solved ? question.answer : question.Ready ? "Choose two finds that answer the question together." : "I need to find something more before I can answer this.");
    }

    void Choose(Evidence.Card card)
    {
        if (!picked.Remove(card.id)) picked.Add(card.id);
        if (current == null || current.Solved || !current.Ready || picked.Count < 2)
        {
            if (picked.Count > 1) picked.RemoveAt(0);
            Refresh();
            Say(card.note);
            return;
        }
        if (picked.Contains(current.a) && picked.Contains(current.b))
        {
            Sfx.Play("sfx_understand");
            QuestController.Instance.CompleteObjective(current.Flag);
            picked.Clear();
            Refresh();
            Say(current.answer);
            return;
        }
        Sfx.Play("sfx_no");
        misses[current.id] = Misses(current) + 1;
        picked.Clear();
        Refresh();
        Say(Misses(current) >= 4 ? "Maybe the shining ones?"
            : Misses(current) >= 2 ? string.Format(Loc.T("These two don't answer it. Let me think about this one: {0}."), Loc.T(Evidence.Find(current.a).title))
            : "These two don't answer it together. Nothing is lost, I can try again.");
    }
}
