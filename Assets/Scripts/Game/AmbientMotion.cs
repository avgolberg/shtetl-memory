using UnityEngine;

//Small life in the scenery: plants lean in the wind, lamps breathe, light things float.
public class AmbientMotion : MonoBehaviour
{
    public enum Kind { Sway, Glow, Float }
    [SerializeField] Kind kind;
    [SerializeField] float amount = 1.2f, speed = .6f;
    SpriteRenderer sprite;
    Quaternion rotation;
    Vector3 position;
    Color color;
    float phase;

    public void Set(Kind newKind, float newAmount, float newSpeed) { kind = newKind; amount = newAmount; speed = newSpeed; }

    void Start()
    {
        sprite = GetComponent<SpriteRenderer>();
        rotation = transform.localRotation;
        position = transform.localPosition;
        if (sprite != null) color = sprite.color;
        phase = Mathf.Abs(transform.position.x * .37f + transform.position.y) % 6.28f;
    }

    void Update()
    {
        if (sprite != null && !sprite.isVisible) return;
        float wave = Mathf.Sin(Time.time * speed * 2f + phase) + .4f * Mathf.Sin(Time.time * speed * 5.3f + phase * 2f);
        if (kind == Kind.Sway) transform.localRotation = rotation * Quaternion.Euler(0, 0, wave * amount);
        else if (kind == Kind.Float) transform.localPosition = position + Vector3.up * (wave * amount);
        else if (sprite != null) sprite.color = new Color(color.r, color.g, color.b, color.a * (1f - amount * (.5f + .5f * wave) * .5f));
    }
}
