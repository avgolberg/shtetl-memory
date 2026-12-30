using TMPro;
using UnityEngine;

//Look of the screens built in code (menu, map, board, paper theatre). One asset: Resources/GameTheme.
[CreateAssetMenu(menuName = "Shtetl/Game Theme")]
public class GameTheme : ScriptableObject
{
    public TMP_FontAsset font;
    public Sprite panel, button, closeButton, icon;
    [Header("Evidence pictures that already exist in the game")]
    public Sprite housePhoto, familyPhoto, schoolPhoto, invitation;

    static GameTheme instance;
    public static GameTheme Get => instance != null ? instance : instance = Resources.Load<GameTheme>("GameTheme");
}
