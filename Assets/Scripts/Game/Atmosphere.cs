using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

//The air of each place: drifting leaves and pollen outside, dust in the window light inside, a soft shade at the edges
//of the picture, a small shadow under everybody, and a camera that looks a little ahead of the walker.
public class Atmosphere : MonoBehaviour
{
    class Mote { public Transform t; public SpriteRenderer r; public Vector2 drift; public float phase, life, age, alpha, spin; }

    static readonly Dictionary<string, (int leaves, int dust, Color leaf, Color light, Color shade)> Places = new()
    {
        ["1"] = (7, 12, new Color(.62f, .68f, .35f), new Color(1f, .97f, .8f), new Color(.05f, .1f, .08f, .42f)),
        ["2"] = (3, 12, new Color(.68f, .7f, .4f), new Color(1f, .96f, .8f), new Color(.12f, .08f, .05f, .34f)),
        ["3"] = (8, 6, new Color(.86f, .66f, .3f), new Color(.93f, .97f, 1f), new Color(.05f, .08f, .11f, .5f)),
        ["4"] = (0, 14, default, new Color(1f, .93f, .75f), new Color(.14f, .06f, .02f, .5f)),
        ["5"] = (3, 10, new Color(.7f, .68f, .4f), new Color(1f, .96f, .82f), new Color(.12f, .08f, .05f, .34f)),
        ["6"] = (0, 18, default, new Color(1f, .95f, .8f), new Color(.1f, .06f, .04f, .55f)),
        ["7"] = (5, 10, new Color(.84f, .68f, .34f), new Color(1f, .92f, .74f), new Color(.16f, .08f, .03f, .4f)),
        ["8"] = (0, 14, default, new Color(1f, .96f, .85f), new Color(.08f, .06f, .05f, .45f)),
        ["9"] = (0, 16, default, new Color(1f, .87f, .6f), new Color(.14f, .06f, .02f, .55f)),
    };

    readonly List<Mote> motes = new();
    Sprite leaf, dot;
    Image shade;
    Location place;
    CinemachinePositionComposer composer;
    float ahead;

    void Start()
    {
        leaf = Load("Story/UI/leaf");
        dot = Load("Story/UI/glow");
        Canvas canvas = UIKit.Canvas("Edge Shade", -5, transform);
        shade = UIKit.Box(UIKit.Fill(UIKit.Rect(canvas.transform, "Shade", UIKit.Center, Vector2.zero, Vector2.zero)), Color.clear, Load("Story/UI/vignette"));
        composer = FindFirstObjectByType<CinemachinePositionComposer>();

        foreach (NPC npc in FindObjectsByType<NPC>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Shadow(npc.transform);
        if (PlayerMovement.Current != null) Shadow(PlayerMovement.Current.transform);
    }

    static Sprite Load(string path)
    {
        var texture = Resources.Load<Texture2D>(path);
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), texture.width); //One unit wide
    }

    void Shadow(Transform who)
    {
        Collider2D solid = null;
        foreach (Collider2D c in who.GetComponentsInChildren<Collider2D>(true)) if (!c.isTrigger) { solid = c; break; }
        if (solid == null) return;
        var r = new GameObject("Contact Shadow").AddComponent<SpriteRenderer>();
        r.sprite = dot;
        r.color = new Color(.1f, .07f, .05f, .55f);
        r.sortingLayerName = "Ground1";
        r.sortingOrder = 20;
        r.gameObject.AddComponent<ContactShadow>().Follow(solid);
        r.transform.SetParent(transform, false);
    }

    void LateUpdate()
    {
        Location now = SaveController.Instance != null ? SaveController.Instance.CurrentLocation : null;
        if (now != place) Enter(now);
        if (place == null || Camera.main == null) return;

        Camera cam = Camera.main;
        Vector2 centre = cam.transform.position;
        float h = cam.orthographicSize, w = h * cam.aspect;
        foreach (Mote m in motes)
        {
            m.age += Time.deltaTime;
            Vector2 p = m.t.position;
            if (m.age > m.life || Mathf.Abs(p.x - centre.x) > w * 1.3f || p.y < centre.y - h * 1.1f) Place(m, centre, w, h, m.age > m.life);
            p = m.t.position;
            float wave = Mathf.Sin(Time.time * .8f + m.phase);
            m.t.position = p + new Vector2(m.drift.x + wave * .35f, m.drift.y + Mathf.Cos(Time.time * .6f + m.phase) * .15f) * Time.deltaTime;
            m.t.Rotate(0, 0, (m.spin + wave * 30f) * (m.spin == 0 ? 0 : 1) * Time.deltaTime);
            Color c = m.r.color;
            c.a = m.alpha * Mathf.Clamp01(Mathf.Min(m.age, m.life - m.age) * .7f);
            m.r.color = c;
        }

        if (composer == null || PlayerMovement.Current == null) return;
        float vx = place.CameraSize > 0 || PauseController.IsGamePaused ? 0 : PlayerMovement.Current.Velocity.x;
        ahead = Mathf.MoveTowards(ahead, Mathf.Abs(vx) > 1f ? Mathf.Sign(vx) * 4.5f : ahead * .98f, Time.deltaTime * 4f);
        if (place.CameraSize > 0) ahead = 0;
        composer.TargetOffset = new Vector3(ahead, composer.TargetOffset.y, composer.TargetOffset.z);
    }

    void Enter(Location now)
    {
        place = now;
        foreach (Mote m in motes) Destroy(m.t.gameObject);
        motes.Clear();
        if (now == null || !Places.TryGetValue(now.LocationID, out var look)) { shade.color = Color.clear; return; }
        shade.color = look.shade;
        bool inside = now.CameraSize > 0;
        for (int i = 0; i < look.leaves + look.dust; i++)
        {
            bool isLeaf = i < look.leaves;
            var r = new GameObject(isLeaf ? "Leaf" : "Mote").AddComponent<SpriteRenderer>();
            r.transform.SetParent(transform, false);
            r.sprite = isLeaf ? leaf : dot;
            r.sortingLayerName = "NPC";
            r.sortingOrder = 200;
            r.color = isLeaf ? look.leaf * Random.Range(.85f, 1.1f) : look.light;
            r.transform.localScale = Vector3.one * (isLeaf ? Random.Range(.45f, .8f) : Random.Range(.16f, .34f) * (inside ? .75f : 1f));
            motes.Add(new Mote
            {
                t = r.transform, r = r, phase = Random.value * 6.28f, life = Random.Range(7f, 16f), age = 99,
                alpha = isLeaf ? .95f : inside ? .5f : .6f, spin = isLeaf ? Random.Range(-50f, 50f) : 0,
                drift = isLeaf ? new Vector2(Random.Range(-1.6f, -.6f), Random.Range(-1.3f, -.7f)) : inside ? new Vector2(Random.Range(-.12f, .12f), Random.Range(-.12f, .08f)) : new Vector2(Random.Range(-.6f, -.15f), Random.Range(-.1f, .15f)),
            });
        }
        first = true;
    }

    bool first;

    void Place(Mote m, Vector2 centre, float w, float h, bool anywhere)
    {
        m.t.position = centre + new Vector2(Random.Range(-w, w) * 1.1f, anywhere ? Random.Range(-h * .5f, h * .9f) : Random.Range(0, h));
        m.age = first ? Random.Range(0, m.life * .8f) : 0;
        if (m == motes[^1]) first = false;
    }
}

//Lies on the ground under a body
public class ContactShadow : MonoBehaviour
{
    Collider2D body;
    SpriteRenderer picture;

    public void Follow(Collider2D solid) { body = solid; picture = GetComponent<SpriteRenderer>(); }

    void LateUpdate()
    {
        if (body == null) { Destroy(gameObject); return; }
        picture.enabled = body.enabled && body.gameObject.activeInHierarchy;
        if (!picture.enabled) return;
        Bounds b = body.bounds;
        transform.position = new Vector3(b.center.x, b.min.y + .06f, 0);
        transform.localScale = new Vector3(3.1f, .75f, 1);
    }
}
