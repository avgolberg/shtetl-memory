using UnityEngine;

//A detail noticed just by walking into it (e.g. stepping into the light of the tall windows): the first time,
//a short notice and a story flag for the journal (see ClueSpot). Needs a trigger collider; not an interactable,
//so it never competes with E.
public class ClueZone : MonoBehaviour
{
    [SerializeField] private string flag;
    [TextArea] [SerializeField] private string notice;
    [SerializeField] private string altNoticeFlags;
    [TextArea] [SerializeField] private string altNotice;
    [SerializeField] private Sprite icon;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player") || string.IsNullOrEmpty(flag) || SaveController.Instance.HasFlag(flag))
            return;

        ClueSpot.Show(flag, notice, altNoticeFlags, altNotice, icon);
    }
}
