using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Paints the outdoor places: every tree, house, fence and ground layer of the old background pack gets a painted
// picture laid over it (a child called "Painted"); the old renderer is only switched off, so positions, colliders and
// parallax stay as they were and the step can be repeated or undone (delete the "Painted" objects, switch the
// renderers on). FullGameSetup runs it. The pictures come from Tools/ArtGen/paintings.py.
public static class PaintedWorld
{
    const string Name = "Painted", World = "Assets/Sprites/Story/World/", Folder = World + "Painted/";
    const string Pack = "Assets/Sprites/Background/";
    static System.Func<float, float, float> ground;
    static System.Random random;
    static int count, pine;

    static readonly Dictionary<string, string> Themes = new() { ["1"] = "forest", ["2"] = "village", ["3"] = "cemetery", ["5"] = "square", ["7"] = "square" };
    static readonly Color Warm = new(1f, .94f, .86f), Pale = new(.86f, .9f, .87f), Far = new(.86f, .92f, .9f);

    public static string Apply(System.Func<float, float, float> groundY)
    {
        ground = groundY;
        count = 0;
        Import();
        foreach (Location place in Object.FindObjectsByType<Location>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!Themes.TryGetValue(place.LocationID, out string theme)) continue;
            random = new System.Random(place.LocationID[0] * 31);
            Restore(place);
            Color tint = place.LocationID == "3" ? Pale : place.LocationID == "7" ? Warm : Color.white;
            foreach (SpriteRenderer old in place.GetComponentsInChildren<SpriteRenderer>(true).Where(IsOld).OrderBy(r => r.transform.position.x).ToArray())
                Repaint(place.LocationID, theme, old, tint);
            Dress(place, tint);
        }
        Flowers();
        Popups();
        Boxes();
        return $"  painted world: {count} pictures\n";
    }

    static bool IsOld(SpriteRenderer r) => r.sprite != null && r.enabled && AssetDatabase.GetAssetPath(r.sprite).StartsWith(Pack);

    static void Restore(Location place)
    {
        foreach (Transform t in place.GetComponentsInChildren<Transform>(true).Where(t => t != null && t.name == Name).ToArray())
        {
            if (t == null) continue;
            if (t.parent.TryGetComponent(out SpriteRenderer old)) old.enabled = true;
            Object.DestroyImmediate(t.gameObject);
        }
    }

    // ---------- One old picture → one painted picture ----------

    static void Repaint(string id, string theme, SpriteRenderer old, Color tint)
    {
        string sprite = old.sprite.name;
        Bounds b = old.bounds;
        float x = b.center.x, y = b.min.y;
        bool far = old.sortingLayerName == "Ground2";

        if (sprite == "groundLayer1_0")
        {
            if (old.name.Contains("Mikvah") || old.name == "temp (2)" && b.size.x < 60) return; //The water
            if (old.name.Contains("Slope")) { old.color = new Color(.505f, .385f, .255f); return; } //Its bank: the tone of the painted path
            bool front = b.min.y < FrontBottom(old, b) + .5f;
            Cover(old, (front ? "ground_" : "back_") + theme, tint);
            return;
        }
        if (sprite == "groundLayer2_0")
        {
            Cover(old, "hill", id == "3" ? new Color(.86f, .9f, .9f) : tint, -2); //Behind the far houses, and those behind the gravestones
            if (id == "1") return;
            //A far row of houses in place of the small ones; it moves with this parallax layer
            string row = id == "5" ? "far_town" : "far_gardens";
            Color haze = id == "3" ? new Color(.8f, .87f, .88f) : id == "7" ? new Color(1f, .95f, .88f) : new Color(.95f, .98f, 1f);
            SpriteRenderer strip = Put(old.transform, row, x, b.max.y - 4.9f, b.size.x / 5.333f, haze, old.sortingLayerName, -1);
            strip.transform.localScale = Vector3.Scale(strip.transform.localScale, new Vector3(1.002f, 1, 1)); //No hairline between the pieces
            return;
        }
        if (sprite.StartsWith("cloudLayer")) return;

        if (far && id != "1") { old.enabled = false; Mark(old); return; } //The far row replaces them
        if (id == "2" && old.name != "Chest" && old.transform.parent.name is "Houses" or "Trees") { old.enabled = false; Mark(old); return; } //Its own list below

        string picture = sprite switch
        {
            "treePine_0" => far ? "spruce" : id != "1" ? "poplar" : new[] { "spruce", "birch", "spruce", "linden", "spruce", "oak", "birch" }[pine++ % 7],
            "treeSmall_greenAlt2_0" or "treeSmall_green1_0" => "spruce",
            "treeDead_0" or "foliagePack_024_0" or "foliagePack_034_0" or "foliagePack_035_0" or "foliagePack_036_0" => "bare",
            "foliagePack_007_0" or "foliagePack_012_0" => "poplar",
            "foliagePack_008_0" or "foliagePack_011_0" => "linden",
            "foliagePack_009_0" => "birch",
            "foliagePack_010_0" => "willow",
            "foliagePack_019_0" or "foliagePack_020_0" or "foliagePack_021_0" => "grass",
            "foliagePack_054_0" or "foliagePack_056_0" or "foliagePack_057_0" => "stones",
            "foliagePack_052_0" or "bush1_0" or "bushAlt1_0" => "bush",
            "fence_0" => "../stone_wall",
            _ => null,
        };
        if (picture == null)
        {
            if (sprite.StartsWith("foliagePack")) picture = b.size.x > b.size.y * 1.3f ? "bush" : b.size.y > 6 ? "bare" : "grass";
            else { Debug.Log($"Not repainted: {sprite} in {old.transform.parent.name}/{old.name}"); return; }
        }
        bool plant = picture is "grass" or "stones" or "bush" or "../stone_wall";
        float h = b.size.y * (picture switch { "spruce" => far ? 1.25f : 1.2f, "oak" or "birch" => 1.05f, "bare" => 1.05f, "../stone_wall" => .72f, "bush" => 1.1f, _ => 1f });
        SpriteRenderer art = Put(old.transform, picture, x, y - (plant ? 0 : .25f), h, far ? Far : tint, old.sortingLayerName, old.sortingOrder);
        art.flipX = random.Next(2) == 0;
        old.enabled = false;
        if (!far) Sway(art, picture);
    }

    //Two layers share one picture: the lower one is the path in front
    static float FrontBottom(SpriteRenderer old, Bounds b) =>
        old.transform.root.GetComponentsInChildren<SpriteRenderer>(true)
            .Where(r => r.sprite != null && r.sprite.name == "groundLayer1_0" && r.bounds.size.x > 60 && Mathf.Abs(r.bounds.min.y - b.min.y) < 5)
            .Min(r => r.bounds.min.y);

    static void Cover(SpriteRenderer old, string picture, Color tint, int? order = null)
    {
        Bounds b = old.bounds;
        SpriteRenderer art = Put(old.transform, picture, b.center.x, b.min.y, b.size.y, tint, old.sortingLayerName, order ?? old.sortingOrder);
        Vector3 s = art.transform.localScale;
        art.transform.localScale = new Vector3(s.x * b.size.x / art.bounds.size.x * 1.0015f, s.y, 1);
        old.enabled = false;
    }

    static void Mark(SpriteRenderer old) => new GameObject(Name).transform.SetParent(old.transform, false); //Remembers that this step switched it off

    static SpriteRenderer Put(Transform parent, string picture, float x, float bottom, float height, Color tint, string layer, int order)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(picture.StartsWith("../") ? World + picture[3..] + ".png" : Folder + picture + ".png");
        if (sprite == null) throw new System.Exception("No painted picture: " + picture);
        var sr = new GameObject(Name).AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = tint;
        sr.sortingLayerName = layer;
        sr.sortingOrder = order;
        float k = height / sprite.bounds.size.y;
        sr.transform.localScale = Vector3.one * k;
        sr.transform.position = new Vector3(x - sprite.bounds.center.x * k, bottom - sprite.bounds.min.y * k, parent.position.z);
        sr.transform.SetParent(parent, true);
        count++;
        return sr;
    }

    static void Sway(SpriteRenderer art, string picture)
    {
        float amount = picture switch
        {
            "grass" or "dry_grass" or "cornflowers" or "poppies" or "clover" => 1.8f,
            "fern" or "burdock" or "../sunflowers" or "../periwinkle" => .9f,
            "bush" or "blackberry" => .5f,
            "birch" or "willow" or "poplar" => .45f,
            "linden" or "apple" or "spruce" or "oak" => .25f,
            _ => 0f,
        };
        if (amount > 0) art.gameObject.AddComponent<AmbientMotion>().Set(AmbientMotion.Kind.Sway, amount, .45f);
    }

    // ---------- What the places did not have before ----------

    static void Dress(Location place, Color tint)
    {
        Transform group = new GameObject(Name).transform;
        group.SetParent(place.transform, false);
        float fromY = place.LocationID switch { "1" => 0, "2" => -75f, "3" => -140f, "5" => place.transform.position.y, _ => -510f };
        fromY = place.LocationID == "7" ? place.transform.position.y : fromY;
        SpriteRenderer At(string picture, float x, float height, int order = 2, float down = .15f, bool flip = false)
        {
            SpriteRenderer art = Put(group, picture, x, ground(x, fromY) - down, height, tint, "Ground1", order);
            art.flipX = flip;
            Sway(art, picture);
            return art;
        }

        if (place.LocationID == "1") //A deeper wood: pale trees further back, others between the old ones
        {
            string[] wood = { "spruce", "birch", "spruce", "linden", "oak" };
            for (float x = -72; x < 134; x += 5.5f + (float)random.NextDouble() * 6f)
            {
                SpriteRenderer art = At(wood[random.Next(wood.Length)], x, 11f + (float)random.NextDouble() * 4f, 0, -2.6f, random.Next(2) == 0);
                art.color = new Color(.8f, .89f, .86f);
                art.sortingLayerName = "Ground2";
                art.sortingOrder = 3;
            }
            foreach ((string tree, float x, float h) in new[] { ("birch", -31f, 17f), ("linden", 32f, 16f), ("birch", 48f, 17f), ("apple", 57f, 9f), ("birch", 100f, 17f), ("linden", 126f, 17f) }) At(tree, x, h, 1, -.8f);
        }
        if (place.LocationID == "2")
        {
            //Houses: the lower edge follows the lowest ground under them
            void House(string picture, float x, float height, bool flip = false)
            {
                SpriteRenderer art = At("house_" + picture, x, height, 1, 0, flip);
                float half = art.bounds.extents.x * .8f, low = (Mathf.Min(ground(x - half, fromY), Mathf.Min(ground(x, fromY), ground(x + half, fromY))) + ground(x, fromY)) / 2f;
                art.transform.position += new Vector3(0, low + .1f - art.bounds.min.y, 0);
                art.sortingOrder = 2;
            }
            House("log", -163, 12.4f); House("thatch", -134, 13f); House("blue", -106, 13f, true); House("red", -80, 13f);
            House("thatch", -49, 13f); House("log", -9, 12.4f); House("blue", 16, 13f);
            House("red", 59.4f, 13f, true); //Halyna's house: its door is where the old one was
            House("thatch", 88, 13f); House("blue", 114, 13f, true); House("log", 139, 12.4f); House("red", 167, 13f);
            foreach ((string tree, float x, float h) in new[]
                     {
                         ("poplar", -178f, 17f), ("linden", -149f, 17.5f), ("birch", -120f, 18f), ("apple", -93f, 10f), ("oak", -64.5f, 15f), ("birch", -36f, 18f), ("poplar", -23f, 17f),
                         ("linden", 3.5f, 17f), ("birch", 45.5f, 17.5f), ("apple", 74f, 10.5f), ("linden", 101f, 17f), ("poplar", 126.5f, 17f), ("birch", 153f, 18f), ("linden", 181f, 16f),
                     }) At(tree, x, h, 1);
            At("../stork_nest", 30, 16f, 1); At("../well", 38.5f, 5.6f, 1); At("../laundry", -122, 5.4f, 3); At("../beehives", 99.5f, 3.6f, 3);
            At("../wattle_fence", -64.5f, 3.4f, 3); At("../wattle_fence", 152, 3.4f, 3); At("../wattle_fence", 126.5f, 3.4f, 3); At("../wattle_fence", -149.5f, 3.4f, 3);
            At("../sunflowers", -93, 5.2f, 3); At("../sunflowers", 70.5f, 4.8f, 3); At("../sunflowers", -20, 5f, 3); At("../bench_cat", -131, 2.7f, 3);
            At("../bench_cat", 84, 2.7f, 3); At("../hand_cart", 3.5f, 3.6f, 3); At("../hand_cart", 181, 3.4f, 3);
        }
        if (place.LocationID == "5")
        {
            At("../hand_cart", -21.5f, 3.4f, 3); At("../planter", 14.8f, 2.5f, 4); At("linden", 5.5f, 15f, 1); At("linden", 60, 15f, 1); At("birch", -68, 15f, 1); At("linden", -56.5f, 14f, 1);
        }
        if (place.LocationID == "7")
        {
            At("../easel", 4.2f, 4.4f, 4); At("../planter", -9.6f, 2.5f, 4); At("linden", -48, 16f, 1); At("birch", -6.5f, 15.5f, 1); At("linden", 39, 15.5f, 1); At("apple", 53, 10f, 1); At("poplar", -60, 15f, 1);
            At("../sunflowers", -40.5f, 4.4f, 4);
        }
        if (place.LocationID == "3")
        {
            foreach (float x in new[] { -57f, -51.8f, -36.5f }) At("../stone_wall", x, 3.1f, 4, .4f);
            foreach (InteractiveGrave grave in Object.FindObjectsByType<InteractiveGrave>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                At("../periwinkle", grave.transform.position.x - 2.9f, 1.7f, 8, .2f);
        }

        //Low plants along the path and big soft ones near the lower edge of the view
        (string[] low, float step) = place.LocationID switch
        {
            "1" => (new[] { "grass", "fern", "grass", "clover", "stones", "fern", "grass", "stump", "blackberry", "cornflowers" }, 4.6f),
            "2" => (new[] { "grass", "clover", "fern", "grass", "burdock", "grass", "stones" }, 6.4f),
            "3" => (new[] { "grass", "dry_grass", "grass", "clover", "fern", "leaves", "grass", "stones" }, 6.2f),
            _ => (new[] { "grass", "clover" }, 15f),
        };
        Bounds area = place.MapBoundary.bounds;
        float left = Mathf.Max(area.min.x + 8, place.LocationID == "3" ? -146f : -999), right = area.max.x - 8;
        for (float x = left; x < right; x += step * (.6f + (float)random.NextDouble() * .8f))
        {
            string plant = low[random.Next(low.Length)];
            At(plant, x, (plant is "fern" or "burdock" or "stump" or "blackberry" ? 1.9f : 1.35f) * (.8f + (float)random.NextDouble() * .45f), 4, .12f, random.Next(2) == 0);
        }
        if (place.LocationID is "5" or "7") return;
        string[] near = place.LocationID == "3" ? new[] { "fern", "dry_grass", "grass", "burdock" } : new[] { "fern", "grass", "burdock", "grass", "blackberry" };
        for (float x = left; x < right; x += 11f + (float)random.NextDouble() * 12f)
        {
            SpriteRenderer art = At(near[random.Next(near.Length)], x, 4.2f + (float)random.NextDouble() * 1.6f, 9, 9.6f, random.Next(2) == 0);
            art.color = tint * new Color(.62f, .66f, .6f, 1f); //In the shade, close to the eye
        }
    }

    // ---------- Things to pick up, close-ups ----------

    static void Flowers()
    {
        foreach ((string file, string color) in new[] { ("Flower Variant", "red"), ("Flower Variant 1", "blue"), ("Flower Variant 2", "purple") })
        {
            string path = $"Assets/Prefabs/Items/{file}.prefab", picture = $"{World}flower_{color}.png";
            GameObject prefab = PrefabUtility.LoadPrefabContents(path);
            foreach (SpriteRenderer r in prefab.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (AssetDatabase.GetAssetPath(r.sprite) == picture) continue;
                var importer = (TextureImporter)AssetImporter.GetAtPath(picture);
                importer.spritePixelsPerUnit = AssetDatabase.LoadAssetAtPath<Texture2D>(picture).height / (r.sprite.bounds.size.y * 1.15f); //As tall as the old flower
                importer.SaveAndReimport();
                r.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(picture);
            }
            foreach (UnityEngine.UI.Image i in prefab.GetComponentsInChildren<UnityEngine.UI.Image>(true)) { i.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(picture); i.preserveAspect = true; }
            PrefabUtility.SaveAsPrefabAsset(prefab, path);
            PrefabUtility.UnloadPrefabContents(prefab);
        }
    }

    static void Popups()
    {
        const string drawer = "Assets/Sprites/Interiors/Halyna House/drawer_open_top.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(drawer);
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        foreach (InspectPoint point in Object.FindObjectsByType<InspectPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(point);
            SerializedProperty pages = so.FindProperty("pages");
            for (int i = 0; i < pages.arraySize; i++)
            {
                SerializedProperty page = pages.GetArrayElementAtIndex(i);
                string title = page.FindPropertyRelative("title").stringValue;
                if (title == "Old drawer") page.FindPropertyRelative("image").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(drawer);
                if (title.StartsWith("Visitors")) page.FindPropertyRelative("imageTextArea").rectValue = new Rect(.55f, .34f, .27f, .47f); //The right page of the painted book
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    //The search boxes: a linen-lined chest with old household things, and the inside of the tree
    static void Boxes()
    {
        Sprite Get(string n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{World}Clutter/{n}.png");
        (string name, float size)[] things =
        {
            ("book", 120), ("letter", 105), ("wallet", 90), ("tin", 85), ("wool", 80), ("scissors", 100), ("spoon", 110), ("pen", 95),
            ("handkerchief", 95), ("watch", 90), ("postcards", 115), ("thread", 65), ("magnifier", 105), ("mirror", 100), ("scarf", 125), ("bell", 80),
        };
        int next = 0;
        foreach (var image in Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                     .Where(i => i.transform.root.name == "UI" && i.GetComponentInParent<Canvas>(true)?.transform.parent?.name.StartsWith("HiddenObjectGame") == true)
                     .OrderBy(i => i.transform.GetSiblingIndex()))
        {
            string game = image.GetComponentInParent<Canvas>(true).transform.parent.name;
            if (image.name == "Background")
            {
                image.sprite = Get(game.EndsWith("(1)") ? "tree_inside" : "box_inside");
                image.type = UnityEngine.UI.Image.Type.Simple;
                EditorUtility.SetDirty(image);
            }
            else if (game == "HiddenObjectGame" && image.name.StartsWith("Item"))
            {
                (string thing, float size) = things[next++ % things.Length];
                image.sprite = Get(thing);
                image.preserveAspect = true;
                image.rectTransform.sizeDelta = Vector2.one * size;
                EditorUtility.SetDirty(image);
            }
        }
        foreach (RectTransform area in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (area.name == "ItemsArea" && area.parent.parent.name == "HiddenObjectGame" && area.localScale.x > .95f) //Everything lies on the linen, not on the frame
            {
                area.localScale = Vector3.one * .9f;
                area.anchoredPosition += new Vector2(0, -70);
                EditorUtility.SetDirty(area);
            }
        if (next == 0) throw new System.Exception("The search box has no things to repaint");

        //Talk: darker letters on a warmer, less transparent panel
        foreach (DialogueController talk in Object.FindObjectsByType<DialogueController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            talk.dialogueText.color = UIKit.Ink;
            talk.nameText.color = new Color32(140, 62, 44, 255);
            EditorUtility.SetDirty(talk.dialogueText);
            EditorUtility.SetDirty(talk.nameText);
            var panel = talk.dialogueText.transform.parent.GetComponentInParent<UnityEngine.UI.Image>(true);
            if (panel != null) { panel.color = new Color(1f, .97f, .9f, .9f); EditorUtility.SetDirty(panel); }
        }
        //The papercut game in the game's own letters
        var font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/Fonts/veteran typewriter SDF.asset");
        foreach (var game in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m != null && m.GetType().Name.StartsWith("Vytynanka")))
            foreach (var text in game.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if (text.font == font) continue;
                float size = text.fontSize;
                text.font = font;
                text.enableAutoSizing = true;
                text.fontSizeMax = size;
                text.fontSizeMin = size * .55f;
                EditorUtility.SetDirty(text);
            }
    }

    // ---------- Import ----------

    static void Import()
    {
        var paths = AssetDatabase.FindAssets("t:Texture2D", new[] { Folder.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath)
            .Concat(new[] { "sunflowers", "periwinkle" }.Select(n => World + n + ".png"));
        foreach (string path in paths) //Plants bend from the root: their pivot is at the bottom
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteAlignment == (int)SpriteAlignment.BottomCenter && settings.spriteMeshType == SpriteMeshType.FullRect) continue;
            settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}
