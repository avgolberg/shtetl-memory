using UnityEngine;

//A gravestone: its symbol, its name in Hebrew letters, and (once Semen has written Natan's name) the search for his stone.
public class InteractiveGrave : MonoBehaviour, IInteractable
{
    [Header("Grave Info")]
    [SerializeField] private Sprite graveSprite;
    [SerializeField] private string symbolTitle;
    [TextArea]
    [SerializeField] private string description;
    [SerializeField] private string graveId; //Story flags "stone:<id>"
    [SerializeField] private Sprite compareSprite; //Semen's note above this stone's name
    [SerializeField] private GameObject pebble; //Shown once a stone was left here

    [Header("Letter")]
    [SerializeField] private bool hasLetter; //Natan's grave
    [SerializeField] private CinematicTextController cinematicController;
    [SerializeField] private CinematicSequenceSO letterSequence;

    public const string NameWritten = "semen_wrote_name", Found = "grave_found", LetterRead = "letter_read";
    static SaveController Save => SaveController.Instance;
    string StoneFlag => "stone:" + graveId;

    private void Update()
    {
        if (pebble != null && !pebble.activeSelf && Save.HasFlag(StoneFlag)) pebble.SetActive(true);
    }

    public bool CanInteract() => !GameFlow.Busy;

    public void Interact()
    {
        if (hasLetter && Save.HasFlag(Found) && !Save.HasFlag(LetterRead)) { ShowFound(); return; }
        if (Save.HasFlag(NameWritten) && !Save.HasFlag(Found))
            GraveInfoUI.Instance.Show(graveSprite, symbolTitle, description, Compare, "Compare");
        else if (!Save.HasFlag(StoneFlag))
            GraveInfoUI.Instance.Show(graveSprite, symbolTitle, description, LeaveStone, "Leave a stone");
        else
            GraveInfoUI.Instance.Show(graveSprite, symbolTitle, description);
    }

    private void LeaveStone()
    {
        Sfx.Play("sfx_stone");
        Save.SetFlag(StoneFlag);
    }

    private void Compare()
    {
        GraveInfoUI.Instance.Show(compareSprite, "The same name?", "Above is Semen's note. Below is the name on this stone. Hebrew is read from right to left.", Decide, "It is him");
    }

    private void Decide()
    {
        LeaveStone();
        if (!hasLetter)
        {
            ItemPickupUIController.Instance.ShowItemPickup("Some letters are different. I leave a small stone for this person too.", JournalController.Instance.JournalIcon);
            return;
        }
        Sfx.Play("sfx_understand");
        QuestController.Instance.CompleteObjective(Found);
        ShowFound();
    }

    private void ShowFound()
    {
        GraveInfoUI.Instance.Show(graveSprite, "Natan ben Shlomo", "Every letter is the same. Feiga's father. I put a stone on his grave. Semen comes, puts on his glasses, and opens the old envelope.", ReadLetter, "Read letter");
    }

    private void ReadLetter()
    {
        SoundEffectManager.PlayMusic(Sfx.Clip("mus_memory"), .3f, 1f);
        PauseController.SetPause(true);
        cinematicController.onSequenceFinished.AddListener(Finished);
        cinematicController.Play(letterSequence, true);
    }

    private void Finished()
    {
        cinematicController.onSequenceFinished.RemoveListener(Finished);
        PauseController.SetPause(false);
        QuestController.Instance.CompleteObjective(LetterRead);
        GameFlow.PlayPlaceMusic();
    }
}
