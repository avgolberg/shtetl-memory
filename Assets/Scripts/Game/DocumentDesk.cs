using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//An old book to search: compare what you already know with its lines and point at the right one.
//A wrong line says which fact doesn't fit, so the search is reasoning, not guessing.
public class DocumentDesk : MonoBehaviour, IInteractable
{
    public enum Book { ClassRegister, WeddingNotebook }
    [SerializeField] Book book;
    [SerializeField] string needsFlag; //Until then only the note below is shown
    [SerializeField] string closedNote;

    public void Set(Book newBook, string flag, string note) { book = newBook; needsFlag = flag; closedNote = note; }

    public bool CanInteract() => !GameFlow.Busy;

    public void Interact()
    {
        if (!SaveController.Instance.HasAllFlags(needsFlag))
        {
            ItemPickupUIController.Instance.ShowItemPickup(closedNote, JournalController.Instance.JournalIcon);
            return;
        }
        DocumentSearch.Instance.Open(book);
    }
}

public class DocumentSearch : MonoBehaviour
{
    class Row { public string text, right, wrong; } //wrong == null: the line we look for
    class Document
    {
        public string picture, title, flag, found, columns;
        public string[] known;
        public Row[][] pages;
        public Color ink;
        public float firstRow, rowStep;
    }

    static readonly Dictionary<DocumentDesk.Book, Document> Documents = new()
    {
        [DocumentDesk.Book.ClassRegister] = new Document
        {
            picture = "Story/Docs/register", title = "Jewish school, class of 1932", flag = "register_found",
            ink = new Color32(61, 74, 110, 255), firstRow = 152, rowStep = 82,
            known = new[] { "Her passport says Faina. Her first name may sound like it.", "She was born in 1922.", "She sewed beautifully. \"My father taught me,\" she said once." },
            found = "Feiga Shapiro. Born in 1922. Father: Natan, tailor. So this was her name. Feiga.",
            pages = new[]
            {
                new[]
                {
                    new Row { text = "Boris Averbukh, 1922", right = "father Lev, glazier", wrong = "That is a boy's name." },
                    new Row { text = "Feiga Brodska, 1919", right = "father Osher, tailor", wrong = "The name fits, but she was born in 1919. Too early." },
                    new Row { text = "Hana Vainer, 1922", right = "father Isak, baker", wrong = "The year fits. But Hana doesn't sound like Faina." },
                    new Row { text = "Fania Hurvits, 1922", right = "father Zelig, carter", wrong = "Close! But her father drove a cart. He was not a tailor." },
                    new Row { text = "Moisei Derman, 1921", right = "father Haim, tailor", wrong = "That is a boy's name." },
                    new Row { text = "Riva Zilber, 1922", right = "father Yosyp, tailor", wrong = "The year and the trade fit. But Riva doesn't sound like Faina." },
                },
                new[]
                {
                    new Row { text = "Sofiia Kats, 1923", right = "father Meir, teacher", wrong = "Neither the name nor the year fits." },
                    new Row { text = "Feiga Lerner, 1923", right = "father Pinhas, tailor", wrong = "The name fits, but she was born in 1923." },
                    new Row { text = "Itsyk Reznyk, 1922", right = "father Nohum, butcher", wrong = "That is a boy's name." },
                    new Row { text = "Feiga Shapiro, 1922", right = "father Natan, tailor" },
                    new Row { text = "Shlomo Shapiro, 1920", right = "father Natan, tailor", wrong = "A boy. But look: the same father. Did she have a brother?" },
                    new Row { text = "Basia Shvarts, 1922", right = "father Aron, cobbler", wrong = "The year fits. But neither the name nor the trade does." },
                },
            },
        },
        [DocumentDesk.Book.WeddingNotebook] = new Document
        {
            picture = "Story/Docs/notebook", title = "\"Who helped\", a private notebook", flag = "notebook_found",
            ink = new Color32(74, 58, 46, 255), firstRow = 146, rowStep = 82,
            known = new[] { "The wedding of Rivka and David was in 1937.", "Feiga's father could sew. Was he there?", "I look for help given to this wedding by a tailor." },
            found = "For Rivka and David: Natan ben Shlomo Shapiro sewed the bride's dress. He took no money.",
            pages = new[]
            {
                new[]
                {
                    new Row { text = "1935, firewood for a widow", right = "Zelig the carter", wrong = "Kind. But this is 1935, and not a wedding." },
                    new Row { text = "1936, wedding of Rohl and Meir", right = "Osher the tailor, a suit", wrong = "A wedding and a tailor, but other names and another year." },
                    new Row { text = "1936, a new roof for the bathhouse", right = "eleven families", wrong = "They helped each other a lot. But this is not a wedding." },
                    new Row { text = "1936, shoes for two orphans", right = "Aron the cobbler", wrong = "Kind. But this is not the wedding." },
                    new Row { text = "1937, school books", right = "Meir the teacher", wrong = "The year fits. But this is not the wedding." },
                    new Row { text = "1937, medicine for old Pinhas", right = "Isak the baker", wrong = "The year fits. But this is not the wedding." },
                },
                new[]
                {
                    new Row { text = "1937, wedding of Rivka and David", right = "Isak the baker, six loaves", wrong = "The right wedding! But Isak was a baker. Who sewed?" },
                    new Row { text = "1937, wedding of Rivka and David", right = "Lev the glazier, fiddle music", wrong = "The right wedding! But Lev brought music. Who sewed?" },
                    new Row { text = "1937, wedding of Rivka and David", right = "Natan ben Shlomo Shapiro, a dress" },
                    new Row { text = "1937, wedding of Rivka and David", right = "Nohum the butcher, two geese", wrong = "The right wedding! But Nohum brought geese. Who sewed?" },
                    new Row { text = "1938, wedding of Hana and Borukh", right = "Osher the tailor, a dress", wrong = "A tailor and a dress, but another couple." },
                    new Row { text = "1938, coal for the winter", right = "nine families", wrong = "This is not a wedding." },
                },
            },
        },
    };

    public static DocumentSearch Instance { get; private set; }
    public bool IsOpen => canvas != null && canvas.gameObject.activeSelf;
    Canvas canvas;
    RectTransform book;
    RawImage picture;
    TMP_Text title, clues, note;
    Document document;
    int openedFrame;

    void Awake()
    {
        Instance = this;
        canvas = UIKit.Canvas("Document Search", 30, transform);
        UIKit.Box(UIKit.Fill(UIKit.Rect(canvas.transform, "Dim", UIKit.Center, Vector2.zero, Vector2.zero)), new Color(.08f, .05f, .06f, .8f), null, true);
        title = UIKit.Text(UIKit.Rect(canvas.transform, "Title", UIKit.Top, new Vector2(0, -22), new Vector2(1300, 60)), "", 42, UIKit.Paper, TextAlignmentOptions.Center, 28);
        book = UIKit.Rect(canvas.transform, "Book", UIKit.TopLeft, new Vector2(40, -96), new Vector2(1290, 826));
        picture = UIKit.Pic(book, "Story/Docs/register");
        Transform side = UIKit.Panel(canvas.transform, "Clues", UIKit.TopRight, new Vector2(-40, -96), new Vector2(520, 700)).transform;
        UIKit.Text(UIKit.Rect(side, "Heading", UIKit.Top, new Vector2(0, -36), new Vector2(440, 50)), "What I know", 38, UIKit.Accent);
        clues = UIKit.Text(UIKit.Rect(side, "Text", UIKit.Top, new Vector2(0, -100), new Vector2(430, 540)), "", 32, UIKit.Ink, TextAlignmentOptions.TopLeft, 22);
        UIKit.Button(canvas.transform, "Close the book", UIKit.TopRight, new Vector2(-40, -826), new Vector2(520, 84), Close, 34);
        RectTransform strip = UIKit.Rect(canvas.transform, "Note", UIKit.Bottom, new Vector2(0, 30), new Vector2(1840, 104));
        UIKit.Box(strip, UIKit.Paper);
        note = UIKit.Text(UIKit.Fill(UIKit.Rect(strip, "Text", UIKit.Center, Vector2.zero, Vector2.zero), 30, 6, 30, 6), "", 34, UIKit.Ink, TextAlignmentOptions.Center, 22);
        canvas.gameObject.SetActive(false);
    }

    public void Open(DocumentDesk.Book which)
    {
        document = Documents[which];
        PauseController.SetPause(true);
        canvas.gameObject.SetActive(true);
        openedFrame = Time.frameCount;
        Sfx.Play("sfx_page");
        picture.texture = Resources.Load<Texture2D>(document.picture);
        title.text = Loc.T(document.title);
        clues.text = "• " + string.Join("\n\n• ", System.Array.ConvertAll(document.known, Loc.T));
        bool done = SaveController.Instance.HasFlag(document.flag);
        note.text = Loc.T(done ? document.found : "Read the lines and click the one that fits everything I know.");
        Fill(done);
    }

    void Fill(bool done)
    {
        UIKit.Empty(book);
        for (int page = 0; page < 2; page++)
            for (int i = 0; i < document.pages[page].Length; i++)
            {
                Row row = document.pages[page][i];
                float k = 1290f / 1500f, x = (page == 0 ? 60 : 800) * k, y = (document.firstRow + i * document.rowStep * 1.32f) * k;
                RectTransform rect = UIKit.Rect(book, "Row " + row.text, UIKit.TopLeft, new Vector2(x, -y), new Vector2(620 * k, 98 * k));
                bool target = row.wrong == null;
                Image box = UIKit.Box(rect, done && target ? new Color(1f, .83f, .35f, .6f) : new Color(1, 1, 1, .06f), null, true);
                if (!done) UIKit.Clickable(rect, box, () => Pick(row));
                UIKit.Text(UIKit.Rect(rect, "Left", UIKit.TopLeft, new Vector2(12, -4), new Vector2(620 * k - 20, 42)), row.text, 27, document.ink, TextAlignmentOptions.Left, 18);
                UIKit.Text(UIKit.Rect(rect, "Right", UIKit.BottomLeft, new Vector2(40, 4), new Vector2(620 * k - 48, 36)), row.right, 23, document.ink, TextAlignmentOptions.Left, 16);
            }
    }

    void Pick(Row row)
    {
        if (row.wrong != null)
        {
            note.text = Loc.T(row.wrong);
            Sfx.Play("sfx_page", .6f);
            return;
        }
        Sfx.Play("sfx_understand");
        note.text = Loc.T(document.found);
        Fill(true);
        QuestController.Instance.CompleteObjective(document.flag);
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
}
