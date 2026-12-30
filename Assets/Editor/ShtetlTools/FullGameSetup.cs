using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// The complete game on top of the existing scene: story data, School Street, the college, the library, new characters,
// graves, market, signposts, map places and the systems object. Safe to run again: it owns only the objects listed in
// OwnRoots and the groups named GroupName; everything placed by hand elsewhere keeps its position.
// Menu: Shtetl → Set Up Full Game. Batch: -executeMethod FullGameSetup.SetUpBatch
public static class FullGameSetup
{
    const string ScenePath = "Assets/Scenes/MainScene.unity";
    const string GroupName = "Full Game";
    const string World = "Assets/Sprites/Story/World/";
    const string Kit = "Assets/Sprites/Characters Assets/EasyChara Paid/Casual Collection/";
    const string NpcPrefab = "Assets/Prefabs/Characters/NPC Hisa Teacher.prefab";
    static readonly string[] OwnRoots = { "Game Systems", "School Street", "Art College", "Library" };
    const float StreetY = -520f, CollegeY = -600f, LibraryY = -640f, RoomH = 20f, RoomW = RoomH * 16f / 9f;
    static StringBuilder log;

    [MenuItem("Shtetl/Set Up Full Game")]
    public static void SetUpMenu()
    {
        if (!LocationCapture.CanEditMainScene()) return;
        string report = SetUp();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log(report + "\nSave the scene (Ctrl+S) to keep it.");
    }

    public static void SetUpBatch()
    {
        int code = 0;
        try
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            string report = SetUp();
            Debug.Log(report);
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log(LocationCapture.CaptureAll());
            if (report.Contains("PROBLEM")) code = 2;
        }
        catch (System.Exception e) { Debug.LogException(e); code = 1; }
        EditorApplication.Exit(code);
    }

    public static string SetUp()
    {
        log = new StringBuilder("Full game setup:\n");
        ImportPictures();
        FullGameStory.Write();
        Theme();
        foreach (GameObject old in Roots().Where(g => OwnRoots.Contains(g.name)).ToArray()) Object.DestroyImmediate(old);
        foreach (string id in new[] { "1", "2", "3", "5" })
        {
            Transform group = Place(id).transform.Find(GroupName);
            if (group != null) Object.DestroyImmediate(group.gameObject);
        }
        Physics2D.SyncTransforms();
        log.Append(HouseOfCultureArt.Apply());
        Forest();
        Location street = SchoolStreet();
        Market(street);
        Cemetery();
        Signs();
        MapPlaces();
        Systems();
        Register();
        Motion();
        log.Append(PaintedWorld.Apply(GroundY));
        Canvases();
        AssetDatabase.SaveAssets();
        log.Append(Validate());
        return log.ToString();
    }

    // ---------- Assets ----------

    static void ImportPictures()
    {
        foreach (string folder in new[] { "Assets/Sprites/Story", "Assets/Resources/Story" })
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                bool sprite = folder.StartsWith("Assets/Sprites");
                var type = sprite ? TextureImporterType.Sprite : TextureImporterType.Default;
                if (importer.textureType == type && (!sprite || importer.spriteImportMode == SpriteImportMode.Single) && importer.maxTextureSize == 2048 && !importer.mipmapEnabled && (sprite || importer.npotScale == TextureImporterNPOTScale.None)) continue;
                importer.textureType = type;
                if (sprite) importer.spriteImportMode = SpriteImportMode.Single;
                else importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 2048;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Audio" }))
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            bool lengthy = !Path.GetFileName(importer.assetPath).StartsWith("sfx");
            var load = lengthy ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            if (settings.loadType == load && settings.compressionFormat == AudioCompressionFormat.Vorbis) continue;
            settings.loadType = load;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = .6f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }

    static T Load<T>(string path) where T : Object => FullGameStory.Load<T>(path);

    static void Theme()
    {
        const string path = "Assets/Resources/GameTheme.asset", ui = "Assets/Sprites/UI Assets/ui-pack-adventure/PNG/";
        var theme = AssetDatabase.LoadAssetAtPath<GameTheme>(path);
        if (theme == null) AssetDatabase.CreateAsset(theme = ScriptableObject.CreateInstance<GameTheme>(), path);
        theme.font = Load<TMP_FontAsset>("Assets/Fonts/veteran typewriter SDF.asset");
        theme.panel = FirstSprite(ui + "Double/panel_brown_damaged.png");
        theme.button = FirstSprite(ui + "Default/button_brown.png");
        theme.closeButton = FirstSprite(ui + "Default/button_brown_close.png");
        theme.housePhoto = Object.FindObjectsByType<HiddenObjectItem>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Select(i => i.Icon).First(i => i != null && AssetDatabase.GetAssetPath(i).ToLower().Contains("house") || i != null && i.name.ToLower().Contains("photo") || i != null && IsPhoto(i));
        SerializedProperty pages = new SerializedObject(FindAny("Drawer Contents").GetComponent<InspectPoint>()).FindProperty("pages");
        Sprite Page(int i) => pages.GetArrayElementAtIndex(i).FindPropertyRelative("image").objectReferenceValue as Sprite;
        theme.familyPhoto = Page(1);
        theme.schoolPhoto = Page(2);
        theme.invitation = Page(3);
        EditorUtility.SetDirty(theme);
        log.AppendLine($"  theme: house {theme.housePhoto?.name}, family {theme.familyPhoto?.name}, school {theme.schoolPhoto?.name}, invitation {theme.invitation?.name}");
    }
    static bool IsPhoto(Sprite icon) => Object.FindObjectsByType<HiddenObjectItem>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(i => i.Icon == icon && i.DisplayName == "Photo");

    static Sprite FirstSprite(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();

    // ---------- Finding things ----------

    static GameObject[] Roots() => EditorSceneManager.GetActiveScene().GetRootGameObjects();
    static Location Place(string id) => Object.FindObjectsByType<Location>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(l => l.LocationID == id);
    static Transform FindAny(string name)
    {
        Transform t = Roots().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x => x.name == name);
        if (t == null) throw new System.Exception("Scene object not found: " + name);
        return t;
    }
    static NPC Npc(string id) => Object.FindObjectsByType<NPC>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(n => n.npcId == id);

    static Transform Group(Transform parent)
    {
        Transform t = new GameObject(GroupName).transform;
        t.SetParent(parent, false);
        t.position = Vector3.zero;
        return t;
    }

    static int GroundLayer => Roots().First(g => g.name == "L2").transform.Find("Background/groundLayer0/temp/temp").gameObject.layer;

    static int GroundMask => Physics2D.GetLayerCollisionMask(GameObject.FindGameObjectWithTag("Player").layer);
    static bool IsGround(RaycastHit2D hit) => !hit.collider.isTrigger && hit.collider.attachedRigidbody == null;

    //The ground tiles repeat every 64 units and follow the camera while playing; near the edges of a place the height is
    //taken from the same spot of the repeating hill
    static float GroundY(float x, float fromY)
    {
        for (float at = x; Mathf.Abs(at) <= Mathf.Abs(x); at -= Mathf.Sign(x) * 64f)
        {
            foreach (RaycastHit2D hit in Physics2D.RaycastAll(new Vector2(at, fromY + 14f), Vector2.down, 60f, GroundMask))
                if (IsGround(hit)) return hit.point.y;
            if (x == 0) break;
        }
        log.AppendLine($"  PROBLEM: no ground under x {x:0.#}, y {fromY:0.#}");
        return fromY - 20f;
    }

    // ---------- Building blocks ----------

    //A picture standing on the ground: x of its centre, y of its lower edge, height in units
    static SpriteRenderer Art(Transform parent, string path, string name, float x, float bottom, float height, string layer, int order)
    {
        Sprite sprite = Load<Sprite>(path);
        var sr = new GameObject(name).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(parent, false);
        sr.sprite = sprite;
        sr.sortingLayerName = layer;
        sr.sortingOrder = order;
        float k = height / sprite.bounds.size.y;
        sr.transform.localScale = Vector3.one * k;
        sr.transform.position = new Vector3(x, bottom + height / 2f - sprite.bounds.center.y * k, 0f);
        return sr;
    }

    static TextMeshPro Label(Transform parent, string text, Vector2 at, Vector2 size, float fontSize, Color color, string layer, int order)
    {
        var tmp = new GameObject("Text " + text).AddComponent<TextMeshPro>();
        tmp.transform.SetParent(parent, false);
        tmp.font = Load<TMP_FontAsset>("Assets/Fonts/veteran typewriter SDF.asset");
        tmp.text = text;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 1f;
        tmp.fontSizeMax = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.rectTransform.sizeDelta = size;
        tmp.sortingLayerID = SortingLayer.NameToID(layer);
        tmp.sortingOrder = order;
        tmp.transform.position = at;
        return tmp;
    }

    static GameObject Trigger(Transform parent, string name, float x, float floor, float width, float height)
    {
        var go = new GameObject(name) { layer = Load<GameObject>("Assets/Prefabs/MiniGame Items/Box 1.prefab").layer };
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, floor, 0f);
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(width, height);
        box.offset = new Vector2(0, height / 2f);
        return go;
    }

    static void Solid(Transform parent, string name, float x, float y, float width, float height)
    {
        var go = new GameObject(name) { layer = GroundLayer };
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, y, 0f);
        go.AddComponent<BoxCollider2D>().size = new Vector2(width, height);
    }

    static Transform Point(Transform parent, string name, float x, float y)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.position = new Vector3(x, y, 0f);
        return t;
    }

    static MapTransition Door(Transform parent, string name, float x, float floor, float width, float height, Location target, Transform arrival)
    {
        GameObject template = FindAny("House of Culture Door").gameObject;
        GameObject go = Trigger(parent, name, x, floor, width, height);
        go.layer = template.layer;
        go.tag = template.tag;
        go.AddComponent<SpriteRenderer>();
        var door = go.AddComponent<MapTransition>();
        door.Name = name;
        var so = new SerializedObject(door);
        so.FindProperty("targetLocation").objectReferenceValue = target;
        so.FindProperty("teleportTargetPosition").objectReferenceValue = arrival;
        so.FindProperty("isReturnTransition").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        return door;
    }

    static Location NewPlace(string rootName, string id, Vector2 origin, Vector2 size, float cameraSize, float music)
    {
        Location square = Place("5");
        var root = new GameObject(rootName) { layer = square.gameObject.layer };
        root.transform.position = origin;
        var area = root.AddComponent<PolygonCollider2D>();
        area.isTrigger = true;
        float w = size.x / 2f, h = size.y / 2f;
        area.points = new[] { new Vector2(-w, -h), new Vector2(w, -h), new Vector2(w, h), new Vector2(-w, h) };
        var location = root.AddComponent<Location>();
        var from = new SerializedObject(square);
        var so = new SerializedObject(location);
        so.FindProperty("locationID").stringValue = id;
        so.FindProperty("locationName").stringValue = rootName;
        so.FindProperty("mapBoundary").objectReferenceValue = area;
        so.FindProperty("musicClip").objectReferenceValue = from.FindProperty("musicClip").objectReferenceValue;
        so.FindProperty("musicVolume").floatValue = music;
        so.FindProperty("cameraSize").floatValue = cameraSize;
        so.ApplyModifiedPropertiesWithoutUndo();
        return location;
    }

    // ---------- Characters ----------

    static Animator ActiveBody(NPC npc) => npc.GetComponentsInChildren<Animator>(false).FirstOrDefault(a => a.gameObject != npc.gameObject);

    static NPC Character(Transform parent, string id, string bodyPath, NPCDialogue talk, float x, float floor, bool faceLeft)
    {
        var root = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(NpcPrefab), parent);
        root.name = id;
        NPC npc = root.GetComponentInChildren<NPC>(true);
        npc.npcId = id;
        npc.dialogueStages = new[] { talk };
        SwapBody(npc, bodyPath, faceLeft);
        if (npc.TryGetComponent(out NPCAnimationController animation))
        {
            var so = new SerializedObject(animation);
            so.FindProperty("defaultIdleState").intValue = (int)NPCAnimationController.AnimState.Idle;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        root.transform.position += new Vector3(x - npc.transform.position.x, 0, 0);
        Physics2D.SyncTransforms();
        Collider2D solid = npc.GetComponentsInChildren<Collider2D>(false).First(c => !c.isTrigger && c.enabled);
        root.transform.position += Vector3.up * (floor - solid.bounds.min.y + .02f);
        if (npc.TryGetComponent(out WaypointMover mover)) //Stands still
        {
            var so = new SerializedObject(mover);
            so.FindProperty("loopWaypoints").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            var points = (Transform)so.FindProperty("waypointParent").objectReferenceValue;
            if (points != null) foreach (Transform p in points) p.position = new Vector3(npc.transform.position.x, p.position.y, 0);
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(npc);
        log.AppendLine($"  {id} at x {npc.transform.position.x:0.#}, floor {floor:0.#}");
        return npc;
    }

    static void SwapBody(NPC npc, string bodyPath, bool faceLeft)
    {
        Animator old = ActiveBody(npc);
        var prefab = Load<GameObject>(Kit + bodyPath);
        if (PrefabUtility.GetCorrespondingObjectFromOriginalSource(old.gameObject) == prefab) return;
        Animator sample = ActiveBody(Npc("NPC Maria"));
        var body = (GameObject)PrefabUtility.InstantiatePrefab(prefab, old.transform.parent);
        body.name = "NPC Body";
        body.transform.localPosition = old.transform.localPosition;
        Vector3 scale = sample.transform.localScale;
        body.transform.localScale = new Vector3(Mathf.Abs(scale.x) * (faceLeft ? -1 : 1), scale.y, scale.z);
        foreach (Transform t in body.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = sample.gameObject.layer;
        var from = sample.GetComponent<CapsuleCollider2D>();
        if (!body.TryGetComponent(out CapsuleCollider2D capsule)) capsule = body.AddComponent<CapsuleCollider2D>();
        capsule.size = from.size;
        capsule.offset = from.offset;
        capsule.direction = from.direction;
        old.gameObject.SetActive(false); //NPCAnimationController uses the first active Animator
        PrefabUtility.RecordPrefabInstancePropertyModifications(old.gameObject);
    }

    // ---------- Forest ----------

    static void Forest()
    {
        Location forest = Place("1");
        Npc("NPC Hisa").transform.root.gameObject.SetActive(true);
        GameObject hisa = PrefabUtility.GetOutermostPrefabInstanceRoot(Npc("NPC Hisa").gameObject);
        hisa.SetActive(false); //The prototype coin quest
        GameObject coins = Roots().FirstOrDefault(g => g.name == "Collectable Items");
        if (coins != null) coins.SetActive(false);

        //A short walk: only the stretch from the start past Petro and Pavlo to the signpost
        var area = forest.GetComponent<PolygonCollider2D>();
        float left = -45f, right = 128f;
        Bounds b = area.bounds;
        area.points = new[] { new Vector2(left, b.min.y), new Vector2(right, b.min.y), new Vector2(right, b.max.y), new Vector2(left, b.max.y) }
            .Select(p => (Vector2)forest.transform.InverseTransformPoint(p)).ToArray();
        Transform group = Group(forest.transform);
        Solid(group, "Left Edge", left + 1.5f, -10, 1, 80);
        Solid(group, "Right Edge", right - 1.5f, -10, 1, 80);

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        var body = player.GetComponent<Collider2D>();
        player.transform.position = new Vector3(-12, 0, player.transform.position.z);
        Physics2D.SyncTransforms();
        player.transform.position += Vector3.up * (GroundY(-12, 0) - body.bounds.min.y + .1f);

        MapTransition road = FindAny("L1->L2 Waypoint").GetComponent<MapTransition>();
        Transform back = road.transform.Find("TeleportPoint");
        road.transform.position = new Vector3(118, road.transform.position.y, 0);
        if (back != null) back.position = new Vector3(109.5f, GroundY(109.5f, 0) + 2f, 0);
        var so = new SerializedObject(road);
        so.FindProperty("isReturnTransition").boolValue = true; //Open from the start
        so.ApplyModifiedPropertiesWithoutUndo();
        SwapBody(Npc("NPC Josh"), "GrownUp/Saul/GrownUp Saul Character.prefab", false);
    }

    // ---------- School Street, college, library ----------

    static Location SchoolStreet()
    {
        Location square = Place("5");
        Vector2 size = square.MapBoundary.bounds.size;
        Location street = NewPlace("School Street", "7", new Vector2(0, StreetY), new Vector2(size.x, size.y), 0, .2f);
        Transform ground = Object.Instantiate(square.transform.Find("Background"), street.transform);
        ground.name = "Background";
        ground.localPosition = square.transform.Find("Background").localPosition;
        Physics2D.SyncTransforms();
        foreach (SpriteRenderer sr in ground.GetComponentsInChildren<SpriteRenderer>(true)) //A little later in the day than the square
            sr.color = Color.Lerp(sr.color, new Color(1f, .87f, .72f, sr.color.a), .28f);
        float half = size.x / 2f;
        Solid(street.transform, "Left Edge", -half + 1.5f, StreetY, 1, 70);
        Solid(street.transform, "Right Edge", half - 1.5f, StreetY, 1, 70);

        Location college = Room("Art College", "8", CollegeY, World + "college_interior.png");
        Location library = Room("Library", "9", LibraryY, World + "library_interior.png");

        Facade(street, college, World + "college_facade.png", "Art College", 16f, 19f);
        Facade(street, library, World + "library_facade.png", "Library", -27f, 16.5f);
        foreach ((string file, float x, float h) in new[] { ("bench", -8f, 1.9f), ("lamp_post", -11.5f, 7.5f), ("lamp_post", 34f, 7.5f), ("bicycle", 32f, 2.3f), ("bench", 39f, 1.9f), ("lamp_post", -44f, 7.5f) })
            Art(street.transform, World + file + ".png", file, x, GroundY(x, StreetY) - .15f, h, "Ground1", 4);

        float collegeFloor = CollegeY - 6f, libraryFloor = LibraryY - 6f;
        Character(college.transform, "NPC Professor", "GrownUp/Mason/Mason Character.prefab", FullGameStory.Professor, 5.5f, collegeFloor, true);
        Desk(college.transform, "Register Cupboard", 12.7f, collegeFloor, DocumentDesk.Book.ClassRegister, "school_known", "Old papers. I should ask the professor first.");
        Character(library.transform, "NPC Nadiia", "Elder/Mabel/Elder Mabel Character.prefab", FullGameStory.Nadiia, 6.5f, libraryFloor, true);
        Desk(library.transform, "Reading Table", -1.3f, libraryFloor, DocumentDesk.Book.WeddingNotebook, "nadiia_notebook", "A small notebook. I should ask the librarian first.");
        return street;
    }

    static void Desk(Transform parent, string name, float x, float floor, DocumentDesk.Book book, string flag, string note)
    {
        GameObject go = Trigger(parent, name, x, floor, 4.5f, 5);
        go.AddComponent<DocumentDesk>().Set(book, flag, note);
    }

    static Location Room(string name, string id, float y, string painting)
    {
        Location room = NewPlace(name, id, new Vector2(0, y), new Vector2(RoomW, RoomH + .1f), RoomH / 2f, .12f);
        SpriteRenderer picture = Art(room.transform, painting, "Painting", 0, y - RoomH / 2f - .06f, RoomH + .12f, "Background", 0);
        float floor = y - 6f; //80 % down, like the House of Culture paintings
        Solid(room.transform, "Floor Collider", 0, floor - 2f, RoomW + 4, 4);
        Solid(room.transform, "West Wall", -RoomW / 2f - .5f, y, 1, RoomH);
        Solid(room.transform, "East Wall", RoomW / 2f + .5f, y, 1, RoomH);
        return room;
    }

    static void Facade(Location street, Location room, string path, string name, float x, float height)
    {
        float floor = GroundY(x, StreetY);
        Art(street.transform, path, name + " Facade", x, floor - .5f, height, "Ground1", 3);
        float roomFloor = room.transform.position.y - 6f;
        Transform inside = Point(room.transform, name + " Entry Arrival", -RoomW / 2f + 5.2f, roomFloor + 2f);
        Transform outside = Point(street.transform, name + " Door Arrival", x + 3.6f, floor + 2f);
        Door(street.transform, name + " Door", x, floor, 4, 7, room, inside);
        Door(room.transform, name + " Exit", -RoomW / 2f + 1.9f, roomFloor, 3f, 6.5f, street, outside);
    }

    // ---------- Market ----------

    static void Market(Location street)
    {
        Location square = Place("5");
        Transform placeholders = square.transform.Find("Placeholders");
        foreach (Renderer r in placeholders.GetComponentsInChildren<Renderer>(true))
            if (r.name == "PH_Label" || r.name == "PH_Awning" || r.name == "PH_Market Stall" || r.name == "PH_Reserved Exit Post") r.enabled = false;
        Transform group = Group(square.transform);
        float y = square.transform.position.y;
        float At(float x) => GroundY(x, y);
        foreach ((string file, float x, float h) in new[] { ("stall_antiques", -46f, 6.6f), ("stall_fish", -28f, 6.4f), ("stall_fruit", -15f, 6.4f) })
            Art(group, World + file + ".png", file, x, At(x) - .15f, h, "Ground1", 4);
        foreach ((string file, float x, float h) in new[] { ("lamp_post", -9f, 7.5f), ("bench", 12.5f, 1.9f), ("lamp_post", 50f, 7.5f), ("bicycle", 53f, 2.3f) })
            Art(group, World + file + ".png", file, x, At(x) - .15f, h, "Ground1", 4);

        Character(group, "NPC Zina", "GrownUp/Martha/Martha Character.prefab", FullGameStory.Zina, -37f, At(-37f), false);
        Memory(group, "Old Iron", "mem_iron", "tailor", -53.5f, At, 1.2f, "A tailor bends over a winter coat.",
            "\"Stand still,\" he says. \"The coat is fine. It is you who is crooked.\"", "His window is open. Everybody who walks past says good morning.");
        Memory(group, "Violin", "mem_violin", "klezmer", -48f, At, 1.3f, "Klezmer musicians play in the middle of the market.",
            "The violin laughs, the clarinet cries, the children dance.", "Somebody's grandmother claps louder than the drum.");
        Memory(group, "Peddler's Case", "mem_case", "peddler", -42.5f, At, 1.3f, "A peddler opens his case. Buttons, needles, ribbons, news.",
            "A farmer says it is too expensive. The peddler says it is a gift.", "They argue for an hour. Then they drink tea together.");
        Memory(group, "Fish Scales", "mem_scales", "friday", -23.5f, At, 1.5f, "It is Friday. A girl and her mother stand at the fish stall.",
            "\"Now we only need to bake the challah for Shabbat,\" says her mother.", "\"Then everything is ready.\" The girl carries the basket with both hands.");
        Memory(group, "Bundle by the Well", "mem_bundle", "women", -4.5f, At, 1.2f, "Two women whisper by the well.",
            "\"What time are we going to the mikvah?\"", "\"After sunset. And don't tell the whole market!\" The whole market already knows.");

        float exit = -64f;
        Transform toStreet = Point(street.transform, "Market Square Road Arrival", 58f, GroundY(58f, StreetY) + 2f);
        Transform toSquare = Point(group, "School Street Road Arrival", exit + 6f, At(exit + 6f) + 2f);
        Sign(Door(group, "Road to School Street", exit, At(exit), 3, 8, street, toStreet).transform, "School Street", true, At(exit));
        float back = 64f, backY = GroundY(back, StreetY);
        Sign(Door(street.transform, "Road to Market Square", back, backY, 3, 8, square, toSquare).transform, "Market Square", false, backY);
    }

    static void Memory(Transform parent, string name, string picture, string art, float x, System.Func<float, float> at, float height, params string[] lines)
    {
        GameObject go = Trigger(parent, name, x, at(x), 3.2f, 5);
        SpriteRenderer shine = Art(go.transform, "Assets/Sprites/Story/World/shine.png", "Shine", x, at(x) - .7f, height + 1.6f, "Ground1", 6);
        shine.gameObject.AddComponent<AmbientMotion>().Set(AmbientMotion.Kind.Glow, .8f, 1f);
        Art(go.transform, World + picture + ".png", "Picture", x, at(x) - .05f, height, "Ground1", 7);
        go.AddComponent<MemoryObject>().Set(art, "memory_" + art, lines, shine.gameObject);
    }

    // ---------- Cemetery ----------

    static void Cemetery()
    {
        Location place = Place("3");
        Transform group = Group(place.transform);
        float y = -140f;
        const float gate = -44f;
        Art(group, World + "cemetery_gate.png", "Cemetery Gate", gate, GroundY(gate, y) - .3f, 9f, "Ground1", 6);
        Character(group, "NPC Semen", "Elder/Josh/Elder Josh Character.prefab", FullGameStory.Semen, -28f, GroundY(-28f, y), true);
        var keys = new Dictionary<string, string>
        {
            ["Deer"] = "deer", ["Priestly Hands"] = "hands", ["Squirrel"] = "squirrel", ["Stork"] = "stork", ["Bird"] = "bird",
            ["Bear"] = "bear", ["Lion"] = "lion", ["Candles"] = "candles", ["Pitcher"] = "pitcher",
        };
        foreach (InteractiveGrave grave in Object.FindObjectsByType<InteractiveGrave>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(grave);
            string key = keys[so.FindProperty("symbolTitle").stringValue];
            float x = grave.transform.position.x + 2.6f;
            SpriteRenderer pebble = Art(group, World + "pebble.png", "Pebble " + key, x, GroundY(x, y) - .1f, .55f, "Ground1", 9);
            pebble.gameObject.SetActive(false);
            so.FindProperty("graveSprite").objectReferenceValue = Load<Sprite>($"Assets/Sprites/Story/Graves/{key}.png");
            so.FindProperty("compareSprite").objectReferenceValue = Load<Sprite>($"Assets/Sprites/Story/Graves/{key}_compare.png");
            so.FindProperty("graveId").stringValue = key;
            so.FindProperty("pebble").objectReferenceValue = pebble.gameObject;
            so.FindProperty("description").stringValue = Symbols[key];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    //The same meanings as before in simpler English (popup: five short lines)
    static readonly Dictionary<string, string> Symbols = new()
    {
        ["deer"] = "A deer often stands for the names Tzvi or Hirsh. It also means a wish to follow the traditions quickly and gladly.",
        ["hands"] = "Two raised hands mark the Cohanim, families of the ancient priests. The father passed this on to his sons.",
        ["squirrel"] = "In this region a squirrel could mean a person who loved to learn all their life.",
        ["stork"] = "Two storks. A stork means kindness: a person who cared for others and is remembered for good deeds.",
        ["bird"] = "Birds are often on women's stones. They can stand for the soul, or for the names Tzipora and Feiga. Both mean \"bird\".",
        ["bear"] = "A bear with grapes comes from an old Bible story. It can also stand for the names Dov or Ber.",
        ["lion"] = "The lion is the sign of the tribe of Judah. It often stands for the names Yehuda, Aryeh or Leib.",
        ["candles"] = "Candles are often on women's stones. Women lit the candles at home on Friday evening, before Shabbat.",
        ["pitcher"] = "A pitcher marks the Levites. In the Temple they poured water on the hands of the priests.",
    };

    // ---------- Signposts and the map ----------

    static void Signs()
    {
        foreach ((string name, string text, bool left, float at) in new[]
        {
            ("L1->L2 Waypoint", "Ladanivka", false, 118f), ("L2->L1 Return Waypoint", "Forest road", true, -30f),
            ("L2->L3 Waypoint", "River, cemetery", false, 184f), ("L3->L2 Return Waypoint", "Village street", false, -144f),
            ("L2->Market Square Waypoint", "Market Square", true, -183.5f), ("Market Square->L2 Waypoint", "Village street", false, 64.3f),
        })
        {
            Transform t = FindAny(name);
            Location place = t.GetComponentInParent<Location>();
            Bounds area = place.MapBoundary.bounds;
            //Fixed in the world from now on, at the place where the player used to see it (it slid with the camera before)
            if (t.TryGetComponent(out ParallaxController parallax)) Object.DestroyImmediate(parallax);
            t.position = new Vector3(at, t.position.y, t.position.z);
            Physics2D.SyncTransforms();
            float ground = GroundY(t.position.x, area.center.y);
            var box = t.GetComponent<BoxCollider2D>();
            box.size = new Vector2(3f, 9f);
            box.offset = new Vector2(0, ground + 4.5f - t.position.y);
            t.GetComponent<SpriteRenderer>().enabled = false; //The pine
            Sign(t, text, left, ground);
        }
    }

    static void Sign(Transform parent, string text, bool left, float ground)
    {
        Transform old = parent.Find("Signpost");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform sign = new GameObject("Signpost").transform;
        sign.SetParent(parent, false);
        sign.position = new Vector3(parent.position.x, ground, 0);
        SpriteRenderer post = Art(sign, World + "signpost.png", "Post", parent.position.x, ground - .2f, 8.4f, "Ground1", 8);
        post.flipX = left;
        Rect arm = SignArm;
        Bounds b = post.bounds;
        float cx = left ? 1f - arm.center.x : arm.center.x;
        Label(sign, text, new Vector2(b.min.x + b.size.x * cx, b.min.y + b.size.y * arm.center.y), new Vector2(b.size.x * arm.width, b.size.y * arm.height), 9f, new Color32(62, 44, 36, 255), "Ground1", 9);
    }
    static readonly Rect SignArm = new Rect(.07f, .77f, .68f, .12f); //Where the arm is on the picture

    static void MapPlaces()
    {
        void Add(string id, string title, string pin, float x, float y, float arrivalX, params string[] interiors)
        {
            Location location = Place(id);
            if (!location.TryGetComponent(out MapPlace place)) place = location.gameObject.AddComponent<MapPlace>();
            Transform group = location.transform.Find(GroupName) ?? (id == "2" ? Group(location.transform) : location.transform);
            place.title = title;
            place.pin = pin;
            place.mapPosition = new Vector2(x, y);
            place.interiors = interiors;
            place.arrival = Point(group, "Map Arrival", arrivalX, GroundY(arrivalX, location.MapBoundary.bounds.center.y) + 2f);
            EditorUtility.SetDirty(place);
        }
        Add("1", "Forest road", "forest", 170, 650, 20);
        Add("2", "Village street", "street", 520, 500, 40, "4");
        Add("5", "Market Square", "square", 860, 420, 24, "6");
        Add("7", "School Street", "school", 420, 240, -5, "8", "9");
        Add("3", "River, cemetery", "cemetery", 1180, 560, -36);
    }

    // ---------- Systems ----------

    static void Systems()
    {
        var root = new GameObject("Game Systems");
        root.AddComponent<Sfx>();
        root.AddComponent<PaperTheatre>();
        root.AddComponent<MainMenu>();
        root.AddComponent<Hud>();
        root.AddComponent<Atmosphere>();
        root.AddComponent<EvidenceBoard>();
        root.AddComponent<DocumentSearch>();
        root.AddComponent<TownMap>();
        var director = root.AddComponent<StoryDirector>();
        var so = new SerializedObject(director);
        SerializedProperty rules = so.FindProperty("rules");
        rules.arraySize = FullGameStory.Rules.Count;
        for (int i = 0; i < rules.arraySize; i++)
        {
            SerializedProperty rule = rules.GetArrayElementAtIndex(i);
            rule.FindPropertyRelative("requires").stringValue = FullGameStory.Rules[i].requires;
            rule.FindPropertyRelative("anyOf").stringValue = FullGameStory.Rules[i].anyOf;
            rule.FindPropertyRelative("unless").stringValue = FullGameStory.Rules[i].unless;
            rule.FindPropertyRelative("quest").objectReferenceValue = FullGameStory.Rules[i].quest;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        root.AddComponent<GameFlow>();

        var letter = Object.FindFirstObjectByType<CinematicTextController>(FindObjectsInactive.Include);
        so = new SerializedObject(letter);
        so.FindProperty("playOnStart").boolValue = false; //GameFlow plays the prologue
        so.FindProperty("typingSpeed").floatValue = .035f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Register()
    {
        Add(Object.FindFirstObjectByType<QuestController>(FindObjectsInactive.Include), "questDatabase", FullGameStory.Quests);
        Add(Object.FindFirstObjectByType<JournalController>(FindObjectsInactive.Include), "allTopics", FullGameStory.Topics);
        static void Add(Object owner, string list, IEnumerable<Object> items)
        {
            var so = new SerializedObject(owner);
            SerializedProperty p = so.FindProperty(list);
            foreach (Object item in items)
            {
                if (Enumerable.Range(0, p.arraySize).Any(i => p.GetArrayElementAtIndex(i).objectReferenceValue == item)) continue;
                p.arraySize++;
                p.GetArrayElementAtIndex(p.arraySize - 1).objectReferenceValue = item;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    //Grass, bushes and flowers lean a little in the wind
    static void Motion()
    {
        int count = 0;
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string name = sr.name.ToLower();
            if (!name.StartsWith("grass") && !name.StartsWith("bush") && !name.StartsWith("foliagepack") || sr.GetComponent<Collider2D>() != null) continue;
            if (!sr.TryGetComponent(out AmbientMotion motion)) motion = sr.gameObject.AddComponent<AmbientMotion>();
            motion.Set(AmbientMotion.Kind.Sway, name.StartsWith("bush") ? .7f : 1.6f, .55f);
            EditorUtility.SetDirty(motion);
            count++;
        }
        log.AppendLine($"  {count} plants move in the wind");
    }

    //Every screen shape shows the whole interface (it used to follow the width only)
    static void Canvases()
    {
        foreach (CanvasScaler scaler in Object.FindObjectsByType<CanvasScaler>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            EditorUtility.SetDirty(scaler);
        }
    }

    // ---------- Checks ----------

    [MenuItem("Shtetl/Validate Full Game")]
    public static void ValidateMenu() => Debug.Log(Validate());

    public static string Validate()
    {
        var report = new StringBuilder("Full game validation:\n");
        int problems = 0;
        void Problem(string text) { problems++; report.AppendLine("  PROBLEM: " + text); }
        var controller = Object.FindFirstObjectByType<DialogueController>(FindObjectsInactive.Include);
        GameObject probeObject = Object.Instantiate(controller.dialogueText.gameObject);
        probeObject.hideFlags = HideFlags.HideAndDontSave;
        probeObject.SetActive(true);
        var probe = probeObject.GetComponent<TMP_Text>();
        probe.enableAutoSizing = false;
        probe.textWrappingMode = TextWrappingModes.Normal;
        int Lines(string text, float size, float width)
        {
            probe.fontSize = size;
            probe.rectTransform.sizeDelta = new Vector2(width, 1000);
            probe.text = text;
            probe.ForceMeshUpdate(true, true);
            return probe.textInfo.lineCount;
        }
        try
        {
            foreach (NPC npc in Object.FindObjectsByType<NPC>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                foreach (NPCDialogue d in npc.dialogueStages)
                {
                    if (d == null) { Problem(npc.npcId + " has an empty dialogue stage"); continue; }
                    int n = d.dialogueLines.Length;
                    if (d.npcPortrait == null) Problem(d.name + " has no portrait");
                    if (d.voiceSounds == null || d.voiceSounds.Length == 0) Problem(d.name + " has no voice");
                    foreach (string line in d.dialogueLines) if (Lines(line, 36, 679) > 2) Problem($"{d.name}: more than two lines: {line}");
                    foreach (DialogueChoice c in d.choices)
                        for (int i = 0; i < c.choices.Length; i++)
                        {
                            if (c.nextDialogueIndexes[i] < 0 || c.nextDialogueIndexes[i] >= n) Problem($"{d.name}: '{c.choices[i]}' leads nowhere");
                            probe.fontSize = 26;
                            if (probe.GetPreferredValues(c.choices[i], Mathf.Infinity, Mathf.Infinity).x > 610) Problem($"{d.name}: answer too wide: {c.choices[i]}");
                        }
                }
            foreach (KeyValuePair<string, string> s in Symbols) if (Lines(s.Value, 30, 645) > 5) Problem("grave text too long: " + s.Key);
            foreach (Quest q in FullGameStory.Quests) if (Lines(q.questName, 28, 516) > 1) Problem("quest title too long: " + q.questName);
            foreach (IGrouping<string, Location> g in Object.FindObjectsByType<Location>(FindObjectsInactive.Include, FindObjectsSortMode.None).GroupBy(l => l.LocationID))
                if (g.Count() > 1) Problem("two locations with ID " + g.Key);
            foreach (MapTransition t in Object.FindObjectsByType<MapTransition>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var so = new SerializedObject(t);
                if (so.FindProperty("targetLocation").objectReferenceValue is not Location target || so.FindProperty("teleportTargetPosition").objectReferenceValue is not Transform arrival) { Problem(t.name + " leads nowhere"); continue; }
                if (!target.MapBoundary.OverlapPoint(arrival.position)) Problem($"{t.name} arrives outside {target.LocationName}");
            }
            foreach (GameObject go in Roots().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject))
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) > 0) Problem("missing script on " + go.name);
        }
        finally { Object.DestroyImmediate(probeObject); }
        report.AppendLine(problems == 0 ? "  all checks passed" : $"  {problems} PROBLEM(S)");
        return report.ToString();
    }
}
