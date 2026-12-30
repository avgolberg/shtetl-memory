using UnityEngine;

//Player preferences that belong to the computer, not to a save
public static class Prefs
{
    public static readonly string[] SpeedNames = { "Slow", "Normal", "Fast", "Instant" };
    static readonly float[] SpeedFactor = { 1.6f, 1f, 0.45f, 0f };

    public static int TextSpeed
    {
        get => Forced ?? Mathf.Clamp(PlayerPrefs.GetInt("textSpeed", 1), 0, SpeedNames.Length - 1);
        set => PlayerPrefs.SetInt("textSpeed", value);
    }
    public static int? Forced; //The autopilot's text speed; the player's own setting stays as it is
    public static float TypingFactor => SpeedFactor[TextSpeed]; //Multiplies the delay between letters

    //On: a finished dialogue line moves on by itself. Off: it waits for the player.
    public static bool AutoContinue
    {
        get => PlayerPrefs.GetInt("autoContinue", 1) == 1;
        set => PlayerPrefs.SetInt("autoContinue", value ? 1 : 0);
    }
}
