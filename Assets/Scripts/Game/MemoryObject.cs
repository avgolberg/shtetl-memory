using UnityEngine;

//An old thing on the flea-market tables: looking at it opens a papercut scene of the market it comes from.
public class MemoryObject : MonoBehaviour, IInteractable
{
    [SerializeField] string art; //Papercut scene
    [SerializeField] string flag;
    [TextArea] [SerializeField] string[] lines;
    [SerializeField] GameObject shine; //Hidden once seen

    public void Set(string newArt, string newFlag, string[] newLines, GameObject newShine) { art = newArt; flag = newFlag; lines = newLines; shine = newShine; }

    void Update()
    {
        if (shine != null) shine.SetActive(!SaveController.Instance.HasFlag(flag));
    }

    public bool CanInteract() => !GameFlow.Busy;
    public void Interact() => GameFlow.Instance.ShowMemory(art, lines, flag);
}
