using UnityEngine;

//A small detail the player notices (E): a short notice in the pickup popup, and a story flag that the journal
//turns into a clue line (JournalTopicData.flagLines). It can be read again; the flag is set once.
//For details noticed just by walking past, see ClueZone.
public class ClueSpot : MonoBehaviour, IInteractable
{
    [SerializeField] private string flag;
    [TextArea] [SerializeField] private string notice;
    [SerializeField] private string altNoticeFlags; //Optional "a,b": with any of these flags set, altNotice is shown instead
    [TextArea] [SerializeField] private string altNotice;
    [SerializeField] private Sprite icon; //Optional; the journal icon by default

    public bool CanInteract()
    {
        return !PauseController.IsGamePaused;
    }

    public void Interact()
    {
        Show(flag, notice, altNoticeFlags, altNotice, icon);
    }

    public static void Show(string flag, string notice, string altNoticeFlags, string altNotice, Sprite icon)
    {
        SaveController save = SaveController.Instance;
        bool alt = !string.IsNullOrEmpty(altNotice) && save.HasAnyFlag(altNoticeFlags);
        string text = alt ? altNotice : notice;

        if (!string.IsNullOrEmpty(text) && ItemPickupUIController.Instance != null)
            ItemPickupUIController.Instance.ShowItemPickup(text, icon != null ? icon : JournalController.Instance?.JournalIcon);

        if (!string.IsNullOrEmpty(flag))
            save.SetFlag(flag);
    }
}
