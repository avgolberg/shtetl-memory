using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

//The town map (M): where I am, where I have been, and a quick way back to any place already visited.
public class TownMap : MonoBehaviour
{
    public static TownMap Instance { get; private set; }
    Canvas canvas;
    RectTransform map;
    TMP_Text note;
    Button home;
    int openedFrame;
    public bool IsOpen => canvas != null && canvas.gameObject.activeSelf;

    void Awake()
    {
        Instance = this;
        canvas = UIKit.Canvas("Town Map", 30, transform);
        UIKit.Box(UIKit.Fill(UIKit.Rect(canvas.transform, "Dim", UIKit.Center, Vector2.zero, Vector2.zero)), new Color(.08f, .05f, .06f, .72f), null, true);
        map = UIKit.Rect(canvas.transform, "Map", UIKit.Center, new Vector2(0, 50), new Vector2(1500, 860));
        UIKit.Pic(map, "Story/UI/town_map").raycastTarget = true;
        UIKit.Text(UIKit.Rect(canvas.transform, "Title", UIKit.Top, new Vector2(0, -14), new Vector2(900, 60)), "Ladanivka", 48, UIKit.Paper);
        note = UIKit.Text(UIKit.Rect(canvas.transform, "Note", UIKit.Bottom, new Vector2(-180, 30), new Vector2(1140, 60)), "", 32, UIKit.Paper, TextAlignmentOptions.Left, 22);
        home = UIKit.Button(canvas.transform, "Go home", UIKit.Bottom, new Vector2(590, 24), new Vector2(320, 76), AskHome, 34);
        UIKit.Close(canvas.transform, Close);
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
        UIKit.Empty(map);
        SaveController save = SaveController.Instance;
        home.gameObject.SetActive(save.HasFlag("letter_read"));
        note.text = Loc.T("Choose a place you have already visited.");
        string here = save.CurrentLocation != null ? save.CurrentLocation.LocationID : "";
        foreach (MapPlace place in FindObjectsByType<MapPlace>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).OrderBy(p => p.mapPosition.x))
        {
            MapPlace target = place;
            bool visited = save.HasFlag("visited:" + place.Location.LocationID);
            bool inside = place.interiors != null && place.interiors.Contains(here);
            bool current = place.Location.LocationID == here;
            RectTransform pin = UIKit.Rect(map, "Pin " + place.title, UIKit.TopLeft, new Vector2(place.mapPosition.x - 105, -place.mapPosition.y + 95), new Vector2(210, 200));
            RawImage picture = UIKit.Pic(UIKit.Rect(pin, "Picture", UIKit.Top, Vector2.zero, new Vector2(170, 150)), "Story/UI/pin_" + place.pin);
            if (current || inside)
            {
                RectTransform mark = UIKit.Rect(pin, "Here", UIKit.Center, new Vector2(0, 20), new Vector2(330, 330));
                UIKit.Pic(mark, "Story/UI/glow").color = new Color(1f, .75f, .25f, .8f);
                mark.SetAsFirstSibling();
            }
            RectTransform plate = UIKit.Rect(pin, "Plate", UIKit.Bottom, new Vector2(0, 4), new Vector2(230, 42));
            UIKit.Box(plate, current || inside ? UIKit.Accent : visited ? UIKit.Wood : new Color(.45f, .4f, .36f, .8f));
            UIKit.Text(UIKit.Fill(UIKit.Rect(plate, "Name", UIKit.Center, Vector2.zero, Vector2.zero), 8, 2, 8, 2), visited ? place.title : "?", 26, UIKit.Paper, TextAlignmentOptions.Center, 16);
            if (!visited) { picture.color = new Color(.35f, .28f, .22f, .35f); continue; }
            if (current) continue;
            UIKit.Clickable(pin, UIKit.Box(pin, UIKit.Clear, null, true), () => Go(target));
        }
    }

    async void Go(MapPlace place)
    {
        Close();
        Sfx.Play("sfx_page");
        await place.Go();
    }

    void AskHome()
    {
        Close();
        MainMenu.Instance.Ask("Go home and light the candles? This is the end of the story. You can come back to the town later.",
            "Go home", GameFlow.Instance.PlayEpilogue, "Stay a little");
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
