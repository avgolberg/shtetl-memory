using System.Collections.Generic;
using System.Linq;
using UnityEngine;

//Everything the player can find out, and the questions that two finds answer together. State lives in story flags.
public static class Evidence
{
    public class Card
    {
        public string id, title, note, flag; //flag "" = from the memory box, always known
        public bool Known => string.IsNullOrEmpty(flag) || SaveController.Instance.HasAnyFlag(flag);
    }

    public class Question
    {
        public string id, text, a, b, answer, requires;
        public string Flag => "board_" + id;
        public bool Solved => SaveController.Instance.HasFlag(Flag);
        public bool Ready => Find(a).Known && Find(b).Known && SaveController.Instance.HasAllFlags(requires);
        public bool Visible => Solved || SaveController.Instance.HasAllFlags(requires) && (Find(a).Known || Find(b).Known);
    }

    public static readonly Card[] Cards =
    {
        new() { id = "photo", title = "House photo", note = "\"My home. Ladanivka.\" Written by my great-grandmother." },
        new() { id = "habits", title = "Her habits", note = "She fasted. She baked flat bread in spring. She never mixed milk and meat." },
        new() { id = "prayerbook", title = "Prayer book", note = "An old book in letters I can't read. It was used very often." },
        new() { id = "passport", title = "Her passport", note = "Faina Anatoliivna. Born in Ladanivka in 1922." },
        new() { id = "envelope", title = "Sealed letter", note = "Never sent. The name on it is in the same strange letters." },
        new() { id = "halyna", title = "Halyna's story", note = "A Jewish family lived in this house. They were killed during the war.", flag = "halyna_story" },
        new() { id = "familyphoto", title = "Family photo", note = "A big family at the table. One square of the wall is not finished.", flag = "house_finds_seen" },
        new() { id = "invitation", title = "Invitation", note = "The wedding of Rivka and David. Ladanivka Synagogue, 1937.", flag = "house_finds_seen" },
        new() { id = "register", title = "Class register", note = "1932. Feiga Shapiro, born in 1922. Father: Natan, tailor.", flag = "register_found" },
        new() { id = "semen_words", title = "Semen's words", note = "Some families left a piece of wall bare, to remember the Temple in Jerusalem.", flag = "wall_told" },
        new() { id = "notebook", title = "Wedding notebook", note = "1937. Natan ben Shlomo Shapiro, tailor, sewed the wedding dress. He took no money.", flag = "notebook_found" },
        new() { id = "name_note", title = "Semen's note", note = "Natan ben Shlomo, in Hebrew letters. This is how a name is cut in stone.", flag = "semen_wrote_name" },
        new() { id = "petro", title = "Petro's story", note = "His grandfather hid a girl in the cellar for three years.", flag = "petro_told" },
        new() { id = "letter", title = "Feiga's letter", note = "\"Petro's family hid me in their house.\" She wrote it to her father.", flag = "letter_read" },
    };

    public static readonly Question[] Questions =
    {
        new() { id = "home", text = "Was this really her home?", a = "photo", b = "halyna",
            answer = "Yes. The house in her photo is Halyna's house. My great-grandmother grew up here, in a Jewish family." },
        new() { id = "habits", text = "What did her habits mean?", a = "habits", b = "prayerbook", requires = "halyna_story",
            answer = "They were not strange habits. They were Jewish traditions, and a Hebrew prayer book. She kept them in secret." },
        new() { id = "name", text = "What was her real name?", a = "passport", b = "register",
            answer = "Same town, same year. Faina was Feiga Shapiro. In Yiddish, Feiga means a bird." },
        new() { id = "wedding", text = "Who helped with the wedding?", a = "invitation", b = "notebook",
            answer = "The neighbours did. One brought bread, one brought music. Natan the tailor sewed the dress." },
        new() { id = "natan", text = "Who was Natan ben Shlomo?", a = "register", b = "notebook",
            answer = "Natan Shapiro, a tailor. He was Feiga's father! \"Ben Shlomo\" means \"son of Shlomo\". Semen may know how to write it." },
        new() { id = "wall", text = "Why was the wall not finished?", a = "familyphoto", b = "semen_words",
            answer = "It was left bare on purpose. Even in a happy home, they remembered what was lost." },
        new() { id = "saved", text = "Who saved Feiga?", a = "letter", b = "petro",
            answer = "Petro's family. The man on the forest road is the grandson of the man who hid her." },
    };

    public static Card Find(string id) => Cards.First(c => c.id == id);

    static readonly Dictionary<string, Sprite> pictures = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay() => pictures.Clear();

    public static Sprite Picture(string id)
    {
        GameTheme theme = GameTheme.Get;
        switch (id)
        {
            case "photo": return theme.housePhoto;
            case "familyphoto": return theme.familyPhoto;
            case "schoolphoto": return theme.schoolPhoto;
            case "invitation": return theme.invitation;
        }
        if (pictures.TryGetValue(id, out Sprite sprite) && sprite != null) return sprite;
        var texture = Resources.Load<Texture2D>("Story/Evidence/" + id);
        if (texture == null) { Debug.LogError("Evidence picture not found: " + id); return null; }
        return pictures[id] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), UIKit.Center, 100);
    }
}
