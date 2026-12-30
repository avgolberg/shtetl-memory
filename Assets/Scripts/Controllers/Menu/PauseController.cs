using UnityEngine;

public class PauseController : MonoBehaviour
{
    public static bool IsGamePaused { get; private set; } = false;

    public static void SetPause(bool pause)
    {
        IsGamePaused = pause;
    }

    //The editor enters Play Mode without a domain reload (Enter Play Mode Options): a session stopped during a
    //conversation or a mini-game would otherwise start the next one paused
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        IsGamePaused = false;
    }
}
