using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// M2.2 B5: places the Batch C art for the Market Square façade and the House of Culture hall.
// Drop the files into Assets/Sprites/Interiors/House of Culture/Art/ with the names below, then run
// Shtetl → Apply House of Culture Art (also run by the House of Culture story setup). Every piece is optional and
// independent: a missing file keeps its placeholder. A placed piece hides only the placeholder *renderers* it replaces;
// the placeholder objects, triggers, doors and positions stay, so nothing that gameplay or saves rely on changes.
// Idempotent: an ART_ object that already exists keeps its position (the owner may move it); only its sprite and size
// are refreshed. Delete an ART_ object to have it placed again from the rules below.
// Batch: Unity.exe -batchmode -projectPath <project> -executeMethod HouseOfCultureArt.ApplyBatch -logFile <log>
public static class HouseOfCultureArt
{
    const string ScenePath = "Assets/Scenes/MainScene.unity";
    public const string Folder = "Assets/Sprites/Interiors/House of Culture/Art/";
    const string ArtGroupName = "Art (B5)";
    const string HallStoryGroup = "Story (B2-B4)", SquareStoryGroup = "House of Culture Story";

    //File names (PNG). The art request in IMPLEMENTATION_STATUS → "Art needed" uses the same names.
    public const string FacadeFile = "C1_facade.png";
    public const string HallWestFile = "C2_hall_west.png", HallEastFile = "C3_hall_east.png";
    public const string DeskFile = "C4a_oksana_desk.png", TableFile = "C4b_workshop_table.png", BookStandFile = "C4c_book_stand.png";
    public const string DoorpostCloseUpFile = "C5a_doorpost_closeup.png", ArchCloseUpFile = "C5b_arch_closeup.png", BookCloseUpFile = "C5c_book_closeup.png";
    public const string WellFile = "C7_well.png", NoticeBoardFile = "C7_notice_board.png";
    public const string PortraitFile = "C10_oksana_portrait.png";

    //The hall (HouseOfCultureBuilder): two 16:9 paintings, each exactly one camera view (35.55 × 20 units at size 10)
    static readonly Vector2 HallCenter = new Vector2(0f, -420f);
    const float HallHeight = 20f, ViewWidth = HallHeight * 16f / 9f, HallFloorY = -426f;
    const float PaintingOverscan = 1.005f; //Covers the boundary's 0.1 margin (nothing important within ~5 px of the edges)

    //Heights of the visible (opaque) part in world units; the player is about 4.5 tall
    const float DeskHeight = 2.1f, TableHeight = 2.2f, BookStandHeight = 2.7f;
    const float FacadeMaxWidth = 31.5f, FacadeMaxHeight = 24f; //The placeholder is 30 × 18 + roof; stays well inside the view
    const float WellHeight = 3.2f, NoticeBoardHeight = 4.6f;

    public static bool Has(string file) => File.Exists(Folder + file);

    [MenuItem("Shtetl/Apply House of Culture Art")]
    public static void ApplyMenu()
    {
        if (!LocationCapture.CanEditMainScene()) return;
        string report = Apply();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log(report + "\n" + LocationCapture.CaptureAll() + "\nSave the scene (Ctrl+S) to keep it.");
    }

    public static void ApplyBatch()
    {
        int exitCode = 0;
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log(Apply());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            string summary = LocationCapture.CaptureAll();
            if (summary.Contains("FAILED") || summary.Contains("TRANSITION PROBLEM")) exitCode = 2;
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            exitCode = 1;
        }
        EditorApplication.Exit(exitCode);
    }

    public static string Apply()
    {
        var log = new System.Text.StringBuilder("House of Culture art (B5, folder " + Folder + "):\n");
        Directory.CreateDirectory(Folder);
        Location square = FindLocation("5"), hall = FindLocation("6");
        var missing = new List<string>();

        //Hall paintings: each hides the builder's placeholders in its half (walls, balcony, windows, stage, zones, labels)
        Transform hallBuilt = FindDeep(hall.transform, "PH_Painting 1 (west)")?.parent;
        Transform hallArt = Group(hall.transform, ArtGroupName);
        Painting(hallArt, hallBuilt, HallWestFile, "ART_Hall West", HallCenter.x - ViewWidth / 2f, 0, missing, log);
        Painting(hallArt, hallBuilt, HallEastFile, "ART_Hall East", HallCenter.x + ViewWidth / 2f, 1, missing, log);

        //Props standing on the hall floor, each with the story object it belongs to
        Transform story = hall.transform.Find(HallStoryGroup);
        Transform table = story?.Find("Vytynanka Workshop Table"), book = story?.Find("Visitors' Book"), desk = story?.Find("PH_Oksana Desk");
        if (table != null) Prop(table, TableFile, "ART_Workshop Table", TableHeight, table.position.x, HallFloorY, "Background", 6, table.Find("PH_Workshop Table"), missing, log);
        if (book != null) Prop(book, BookStandFile, "ART_Book Stand", BookStandHeight, book.position.x, HallFloorY, "Background", 6, book.Find("PH_Visitors' Book"), missing, log);
        if (desk != null) Prop(story, DeskFile, "ART_Oksana Desk", DeskHeight, desk.position.x, HallFloorY, "Background", 6, desk, missing, log);

        //The façade: centred on the door (the art has its door in the middle), standing on the ground under the door
        Transform culture = FindDeep(square.transform, "PH_House of Culture");
        Transform door = culture != null ? culture.Find("PH_Door") : null;
        if (culture != null && door != null)
        {
            float doorBottom = door.GetComponent<SpriteRenderer>().bounds.min.y;
            Transform squareArt = Group(square.transform, ArtGroupName);
            Prop(squareArt, FacadeFile, "ART_House of Culture", 0f, door.position.x, doorBottom, "Ground1", 1, culture, missing, log,
                 new Vector2(FacadeMaxWidth, FacadeMaxHeight));
            //The builder's labels over the façade ("House of Culture", "sign: …")
            if (Has(FacadeFile))
                foreach (TMP_Text label in square.transform.GetComponentsInChildren<TMP_Text>(true)
                             .Where(l => l.name == "PH_Label" && Mathf.Abs(l.transform.position.x - door.position.x) < FacadeMaxWidth / 2f))
                    HideRenderers(label.transform);
        }
        Transform well = FindDeep(square.transform, "PH_Well"), board = FindDeep(square.transform, "PH_Notice Board");
        if (well != null) Prop(Group(square.transform, ArtGroupName), WellFile, "ART_Well", WellHeight, well.position.x, Bottom(well), "Ground1", 2, well, missing, log);
        if (board != null) Prop(Group(square.transform, ArtGroupName), NoticeBoardFile, "ART_Notice Board", NoticeBoardHeight, board.position.x, Bottom(board), "Ground1", 2, board, missing, log);

        //Close-ups in the inspect popups (4:3, no text: the book entry is laid over in Unity)
        CloseUp(square.transform.Find(SquareStoryGroup + "/Facade Doorpost Groove"), DoorpostCloseUpFile, missing, log);
        CloseUp(story?.Find("Plastered Arch Spot"), ArchCloseUpFile, missing, log);
        CloseUp(book, BookCloseUpFile, missing, log);

        //Oksana's dialogue portrait (otherwise the placeholder rendered from her kit body)
        if (Has(PortraitFile))
        {
            var dialogue = AssetDatabase.LoadAssetAtPath<NPCDialogue>("Assets/Scripts/Scriptable Objects/NPC Dialogues/Oksana NPCDialogue.asset");
            Sprite portrait = ImportSprite(Folder + PortraitFile, false);
            if (dialogue != null && dialogue.npcPortrait != portrait)
            {
                dialogue.npcPortrait = portrait;
                EditorUtility.SetDirty(dialogue);
                AssetDatabase.SaveAssets();
            }
            log.AppendLine("  Oksana's portrait: " + PortraitFile);
        }
        else missing.Add(PortraitFile);

        //Empty art groups are removed again (no art yet)
        foreach (Transform group in new[] { hall.transform.Find(ArtGroupName), square.transform.Find(ArtGroupName) })
            if (group != null && group.childCount == 0) Object.DestroyImmediate(group.gameObject);

        log.AppendLine(missing.Count == 0 ? "  all Batch C pieces are placed" : "  still placeholders (no file yet): " + string.Join(", ", missing));
        return log.ToString();
    }

    // ---------- Pieces ----------

    static void Painting(Transform group, Transform builtPlaceholders, string file, string name, float centerX, int order,
                         List<string> missing, System.Text.StringBuilder log)
    {
        if (!Has(file)) { missing.Add(file); return; }
        Sprite sprite = ImportSprite(Folder + file, true);
        SpriteRenderer sr = ArtRenderer(group, name, sprite, "Background", order, out bool created);
        Vector2 size = sprite.bounds.size;
        sr.transform.localScale = new Vector3(ViewWidth * PaintingOverscan / size.x, HallHeight * PaintingOverscan / size.y, 1f);
        if (created) sr.transform.position = new Vector3(centerX, HallCenter.y, 0f);
        float aspect = size.x / size.y;
        if (Mathf.Abs(aspect - 16f / 9f) > 0.02f) log.AppendLine($"  note: {file} is {aspect:0.###}:1, not 16:9; it is stretched to the hall");

        //Hide the builder's placeholder renderers in this half (objects and colliders stay)
        int hidden = 0;
        if (builtPlaceholders != null)
            foreach (Renderer r in builtPlaceholders.GetComponentsInChildren<Renderer>(true))
            {
                float x = r.bounds.size.x > 0f ? r.bounds.center.x : r.transform.position.x;
                if (r.enabled && Mathf.Abs(x - centerX) <= ViewWidth / 2f + 0.01f) { r.enabled = false; hidden++; }
            }
        log.AppendLine($"  {name}: {file} {(created ? "placed" : "refreshed")}; {hidden} placeholder renderers hidden");
    }

    //A transparent sprite standing on its opaque bottom edge at (x, floorY), `height` tall where it is opaque
    //(or fitted into maxSize). `replaces` (and `alsoHide`) lose their renderers.
    static void Prop(Transform parent, string file, string name, float height, float x, float floorY, string layer, int order,
                     Transform replaces, List<string> missing, System.Text.StringBuilder log, Vector2 maxSize = default, Transform alsoHide = null)
    {
        if (!Has(file)) { missing.Add(file); return; }
        Sprite sprite = ImportSprite(Folder + file, true);
        RectInt opaque = OpaqueRect(Folder + file, out int texW, out int texH);
        float ppu = sprite.pixelsPerUnit;
        float opaqueW = opaque.width / ppu, opaqueH = opaque.height / ppu;
        float scale = maxSize != default ? Mathf.Min(maxSize.x / opaqueW, maxSize.y / opaqueH) : height / opaqueH;

        SpriteRenderer sr = ArtRenderer(parent, name, sprite, layer, order, out bool created);
        sr.transform.localScale = Vector3.one; //Uniform scale, set in world units below
        Vector3 lossy = sr.transform.parent != null ? sr.transform.parent.lossyScale : Vector3.one;
        sr.transform.localScale = new Vector3(scale / lossy.x, scale / lossy.y, 1f);
        if (created)
        {
            //Sprite pivot is its centre: shift so the opaque part's bottom centre sits at (x, floorY)
            float dx = (opaque.center.x - texW / 2f) / ppu * scale, dy = (opaque.yMin - texH / 2f) / ppu * scale;
            sr.transform.position = new Vector3(x - dx, floorY - dy, 0f);
        }
        int hidden = HideRenderers(replaces) + HideRenderers(alsoHide);
        log.AppendLine($"  {name}: {file} {(created ? "placed" : "refreshed (position kept)")}, {opaqueW * scale:0.##} × {opaqueH * scale:0.##} units; {hidden} placeholder renderers hidden");
    }

    static void CloseUp(Transform point, string file, List<string> missing, System.Text.StringBuilder log)
    {
        if (!Has(file)) { missing.Add(file); return; }
        if (point == null || !point.TryGetComponent(out InspectPoint inspect)) { log.AppendLine($"  PROBLEM: no inspect point for {file}"); return; }
        Sprite sprite = ImportSprite(Folder + file, false);
        var so = new SerializedObject(inspect);
        var pages = so.FindProperty("pages");
        if (pages.arraySize == 0) return;
        var image = pages.GetArrayElementAtIndex(0).FindPropertyRelative("image");
        string current = image.objectReferenceValue != null ? AssetDatabase.GetAssetPath(image.objectReferenceValue) : "";
        //Only a placeholder (or nothing) is replaced; an image chosen by hand stays
        if (current == "" || current.Contains("/Placeholders/PH_") || current == Folder + file)
        {
            image.objectReferenceValue = sprite;
            so.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine($"  {point.name}: close-up {file}");
        }
        else log.AppendLine($"  {point.name}: kept the hand-chosen close-up {current}");
    }

    // ---------- Helpers ----------

    static SpriteRenderer ArtRenderer(Transform parent, string name, Sprite sprite, string layer, int order, out bool created)
    {
        Transform t = parent.Find(name);
        created = t == null;
        if (created)
        {
            t = new GameObject(name).transform;
            t.SetParent(parent, false);
        }
        if (!t.TryGetComponent(out SpriteRenderer sr)) sr = t.gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = Color.white;
        sr.sortingLayerName = layer;
        sr.sortingOrder = order;
        return sr;
    }

    static int HideRenderers(Transform t)
    {
        if (t == null) return 0;
        int n = 0;
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
            if (r.enabled && !r.name.StartsWith("ART_")) { r.enabled = false; n++; }
        return n;
    }

    static float Bottom(Transform t) => t.TryGetComponent(out SpriteRenderer sr) ? sr.bounds.min.y : t.position.y;

    //The opaque part of a PNG (alpha > 50%), in texture pixels from the bottom left
    static RectInt OpaqueRect(string path, out int width, out int height)
    {
        var tex = new Texture2D(2, 2);
        try
        {
            tex.LoadImage(File.ReadAllBytes(path));
            width = tex.width;
            height = tex.height;
            Color32[] px = tex.GetPixels32();
            int minX = width, minY = height, maxX = -1, maxY = -1;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (px[y * width + x].a > 127)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
            return maxX < 0 ? new RectInt(0, 0, width, height) : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
        finally
        {
            Object.DestroyImmediate(tex);
        }
    }

    static Sprite ImportSprite(string path, bool world)
    {
        AssetDatabase.ImportAsset(path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        bool changed = importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single ||
                       importer.mipmapEnabled || importer.maxTextureSize < 4096 || importer.textureCompression != TextureImporterCompression.Uncompressed;
        if (changed)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Transform Group(Transform parent, string name)
    {
        Transform group = parent.Find(name);
        if (group != null) return group;
        group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.localPosition = Vector3.zero;
        return group;
    }

    static Location FindLocation(string id)
    {
        Location location = Object.FindObjectsByType<Location>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(l => l.LocationID == id);
        if (location == null) throw new System.Exception($"Location {id} not found.");
        return location;
    }

    static Transform FindDeep(Transform root, string name) =>
        root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
}
