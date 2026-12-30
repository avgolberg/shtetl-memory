using UnityEngine;
using UnityEngine.InputSystem;

public class MenuController : MonoBehaviour
{
    [SerializeField] GameObject menuCanvas;

    public void OnToggleMenu(InputAction.CallbackContext context)
    {
        if (!context.performed) return;
        if (!menuCanvas.activeSelf && GameFlow.Busy) return; //Not over a talk, a mini-game or a story scene
        Toggle();
    }

    public static MenuController Instance { get; private set; }
    public bool IsOpen => menuCanvas.activeSelf;
    void Awake() => Instance = this;

    public void Toggle()
    {
        menuCanvas.SetActive(!menuCanvas.activeSelf);
        PauseController.SetPause(menuCanvas.activeSelf);
        SoundEffectManager.Play("MenuToggle");
    }
}
