using UnityEngine;

public class CharacterSelectionUI : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private CinematicTextController cinematicController;
    [SerializeField] private PlayerVisualSelector playerVisualSelector;

    public static event System.Action Chosen;

    public void Show()
    {
        if (cinematicController != null)
            cinematicController.SetCinematicPanelRaycastState(false);

        panel.SetActive(true);
    }

    public void SelectBoy()
    {
        ApplySelection(PlayerCharacterType.Boy);
    }

    public void SelectGirl()
    {
        ApplySelection(PlayerCharacterType.Girl);
    }

    private void ApplySelection(PlayerCharacterType type)
    {
        PlayerCharacterState.SelectedCharacter = type;
        SaveController.Instance?.SaveGame();

        if (playerVisualSelector != null)
            playerVisualSelector.ApplySelectedCharacter();

        panel.SetActive(false);
        Chosen?.Invoke();

        if (cinematicController != null)
        {
            cinematicController.SetCinematicPanelRaycastState(true);
            cinematicController.ResumeAfterExternalAction();
        }
    }
}

public enum PlayerCharacterType
{
    Girl, Boy
}

public static class PlayerCharacterState
{
    public static PlayerCharacterType SelectedCharacter = PlayerCharacterType.Girl;
}