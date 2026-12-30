using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;

public class SaveController : MonoBehaviour
{
    public static SaveController Instance { get; private set; }
    private string saveLocation;
    private Location currentLocation;
    private List<string> collectedItemIds = new();
    private HashSet<string> collectedItemIdsSet = new();
    private List<string> openedChestIds = new();
    private HashSet<string> openedChestIdsSet = new();
    private List<MiniGameItemSaveData> spawnedItems = new();
    private List<string> storyFlags = new();
    private HashSet<string> storyFlagsSet = new();
    public bool HasSeenIntro { get; private set; }
    public Location CurrentLocation => currentLocation;

    //A story flag was set for the first time during play (not when a save is loaded); the journal shows new clues with it
    public static event System.Action<string> FlagSet;

#if UNITY_EDITOR
    public const string TestSavePathKey = "Shtetl.TestSavePath"; //SessionState key (editor only)
#endif

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        saveLocation = Path.Combine(Application.persistentDataPath, "saveData.json");
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
        //The autopilot plays with its own save, never with the player's
        string[] args = System.Environment.GetCommandLineArgs();
        int own = System.Array.IndexOf(args, "-save");
        if (own >= 0 && own + 1 < args.Length) saveLocation = args[own + 1];
        else if (System.Array.IndexOf(args, "-autopilot") >= 0) saveLocation = Path.Combine(Application.persistentDataPath, "autopilotSave.json");
#endif
#if UNITY_EDITOR
        //Automated play tests use a save file of their own, never the player's
        string testSave = UnityEditor.SessionState.GetString(TestSavePathKey, "");
        if (!string.IsNullOrEmpty(testSave)) saveLocation = testSave;
#endif
        LoadGame();
    }

    public void SaveGame()
    {
        SaveData sd = new SaveData();

        sd.playerPosition = GameObject.FindGameObjectWithTag("Player").transform.position;
        sd.currentLocationID = currentLocation != null ? currentLocation.LocationID : null;
        sd.inventorySaveData = InventoryController.Instance.GetInventoryItems();
        sd.spawnedItemSaveData = spawnedItems;
        sd.collectedItemIds = collectedItemIds;
        sd.openedChestIds = openedChestIds;
        sd.journalTopics = JournalController.Instance.GetSaveData();
        sd.questProgressData = QuestController.Instance.activeQuests;
        sd.handinQuestIDs = QuestController.Instance.handinQuestIDs;
        sd.storyFlags = storyFlags;
        sd.sfxVolume = SoundEffectManager.SFXVolume;
        sd.musicVolume = SoundEffectManager.MusicVolume;
        sd.hasSeenIntro = HasSeenIntro;
        sd.selectedCharacter = PlayerCharacterState.SelectedCharacter;

        //Written next to the save first, so a crash while writing never leaves a broken save; the last good one is kept
        string temp = saveLocation + ".tmp";
        File.WriteAllText(temp, JsonUtility.ToJson(sd));
        if (File.Exists(saveLocation)) File.Copy(saveLocation, BackupLocation, true);
        File.Copy(temp, saveLocation, true);
        File.Delete(temp);
    }

    private string BackupLocation => saveLocation + ".bak";
    public bool HasSave => File.Exists(saveLocation);

    //New Game: the old save is kept once as saveData.previous.json; the scene is loaded again by the caller
    public void ResetSave()
    {
        if (File.Exists(saveLocation))
        {
            File.Copy(saveLocation, Path.Combine(Path.GetDirectoryName(saveLocation), "saveData.previous.json"), true);
            File.Delete(saveLocation);
        }
        if (File.Exists(BackupLocation)) File.Delete(BackupLocation);
    }

    //A damaged save falls back to the previous one; if that is damaged too, it is set aside and a new game starts
    private SaveData ReadSave()
    {
        foreach (string path in new[] { saveLocation, BackupLocation })
        {
            if (!File.Exists(path)) continue;
            try
            {
                SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data != null) return data;
            }
            catch (System.Exception e) when (e is System.ArgumentException || e is IOException)
            {
                Debug.LogWarning($"Save file '{Path.GetFileName(path)}' can't be read: {e.Message}");
            }
        }
        if (File.Exists(saveLocation)) File.Copy(saveLocation, saveLocation + ".damaged", true);
        return null;
    }

    public void LoadGame()
    {
        SaveData saveData = ReadSave();
        if (saveData != null)
        {
            Location[] locations = FindObjectsByType<Location>(FindObjectsSortMode.None);
            Location targetLocation = locations.FirstOrDefault(l => l.LocationID == saveData.currentLocationID);
            if (targetLocation == null)
            {
                Debug.LogWarning($"Saved location '{saveData.currentLocationID}' not found, using fallback location.");
                targetLocation = FindFallbackLocation(saveData.playerPosition);
            }
            SetCurrentLocation(targetLocation);

            HasSeenIntro = saveData.hasSeenIntro;
            PlayerCharacterState.SelectedCharacter = saveData.selectedCharacter;

            SoundEffectManager.InitializeVolumes(saveData.sfxVolume, saveData.musicVolume);

            if (targetLocation != null)
            {
                targetLocation.ApplyToCamera(FindFirstObjectByType<CinemachineConfiner2D>());
                SoundEffectManager.PlayMusic(targetLocation.MusicClip, targetLocation.MusicVolume, targetLocation.MusicFadeDuration);
            }

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            player.transform.position = saveData.playerPosition;

            JournalController.Instance.LoadFromSave(saveData.journalTopics);
            InventoryController.Instance.SetInventoryItems(saveData.inventorySaveData);
            LoadSpawnedItems(saveData.spawnedItemSaveData);
            LoadCollectedItemIds(saveData.collectedItemIds);
            LoadOpenedChestIds(saveData.openedChestIds);
            LoadStoryFlags(saveData.storyFlags); //Before quests: custom objectives are completed from the flags
            //Before the quests too: a quest completed from the flags may be handed in while loading
            QuestController.Instance.handinQuestIDs = saveData.handinQuestIDs ?? new List<string>();
            QuestController.Instance.LoadQuestProgress(saveData.questProgressData);
            JournalController.Instance.UpdateUI(); //Clue lines come from the flags
        }
        else
        {
            //First launch: start in the location the player is placed in, create empty inventory, then write the save
            SetCurrentLocation(FindFallbackLocation(GameObject.FindGameObjectWithTag("Player").transform.position));
            if (currentLocation != null) currentLocation.ApplyToCamera(FindFirstObjectByType<CinemachineConfiner2D>());
            InventoryController.Instance.SetInventoryItems(new List<InventorySaveData>());
            SaveGame();
        }
    }

    //Location whose boundary contains the position, otherwise the one with the lowest ID
    private Location FindFallbackLocation(Vector3 position)
    {
        Location[] locations = FindObjectsByType<Location>(FindObjectsSortMode.None);

        Location containing = locations.FirstOrDefault(l => l.MapBoundary != null && l.MapBoundary.OverlapPoint(position));
        if (containing != null) return containing;

        return locations.OrderBy(l => l.LocationID).FirstOrDefault();
    }

    public void SetCurrentLocation(Location location)
    {
        if (location == null) return;
        currentLocation = location;
    }

    public void MarkItemCollected(string uniqueId)
    {
        if (collectedItemIdsSet.Add(uniqueId))
        {
            collectedItemIds.Add(uniqueId);
        }
    }

    public bool IsItemCollected(string uniqueId)
    {
        return collectedItemIdsSet.Contains(uniqueId);
    }

    public void LoadCollectedItemIds(List<string> ids)
    {
        collectedItemIds = ids ?? new List<string>();
        collectedItemIdsSet = new HashSet<string>(collectedItemIds);
    }

    public void MarkChestOpened(string uniqueId)
    {
        if (openedChestIdsSet.Add(uniqueId))
        {
            openedChestIds.Add(uniqueId);
        }
    }

    public bool IsChestOpened(string uniqueId)
    {
        return openedChestIdsSet.Contains(uniqueId);
    }

    public void LoadOpenedChestIds(List<string> ids)
    {
        openedChestIds = ids ?? new List<string>();
        openedChestIdsSet = new HashSet<string>(openedChestIds);
    }

    public void SetFlag(string flag)
    {
        if (storyFlagsSet.Add(flag))
        {
            storyFlags.Add(flag);
            FlagSet?.Invoke(flag);
        }
    }

    public bool HasFlag(string flag)
    {
        return storyFlagsSet.Contains(flag);
    }

    //Conditions written as "a,b": every listed flag is set (an empty list is true)
    public bool HasAllFlags(string flags)
    {
        if (string.IsNullOrWhiteSpace(flags)) return true;
        return flags.Split(',').All(f => string.IsNullOrWhiteSpace(f) || HasFlag(f.Trim()));
    }

    //"a,b": at least one listed flag is set (an empty list is false)
    public bool HasAnyFlag(string flags)
    {
        if (string.IsNullOrWhiteSpace(flags)) return false;
        return flags.Split(',').Any(f => !string.IsNullOrWhiteSpace(f) && HasFlag(f.Trim()));
    }

    //E.g. undo a choice that couldn't be completed (Vytynanka with a full inventory), or a development reset
    public void ClearFlag(string flag)
    {
        if (storyFlagsSet.Remove(flag))
            storyFlags.Remove(flag);
    }

    public void LoadStoryFlags(List<string> flags)
    {
        storyFlags = flags ?? new List<string>();
        storyFlagsSet = new HashSet<string>(storyFlags);
    }

    public void MarkItemSpawned(int miniGameId, string uniqueId, Vector3 spawnPos)
    {
        if (spawnedItems == null)
            spawnedItems = new List<MiniGameItemSaveData>();

        var existingItem = spawnedItems.Find(i => i.uniqueID == uniqueId);

        if (existingItem == null)
        {
            spawnedItems.Add(new MiniGameItemSaveData
            {
                miniGameItemID = miniGameId,
                uniqueID = uniqueId,
                wasSpawned = true,
                isCompleted = false,
                spawnPosition = spawnPos
            });
        }
        else
        {
            existingItem.wasSpawned = true;
            existingItem.isCompleted = false;
            existingItem.spawnPosition = spawnPos;
        }
    }
    public void MarkMiniGameCompleted(int miniGameId, string uniqueId, Vector3 spawnPos)
    {
        if (spawnedItems == null)
            spawnedItems = new List<MiniGameItemSaveData>();

        var itemData = spawnedItems.Find(i => i.uniqueID == uniqueId);

        //No entry yet: the item was placed in the scene, not spawned by a reward, so it must not be spawned again on load
        if (itemData == null)
        {
            spawnedItems.Add(new MiniGameItemSaveData
            {
                miniGameItemID = miniGameId,
                uniqueID = uniqueId,
                wasSpawned = false,
                isCompleted = true,
                spawnPosition = spawnPos
            });
        }
        else
        {
            itemData.isCompleted = true;
        }
    }

    public MiniGameItemSaveData GetSpawnedItemData(string uniqueId)
    {
        if (spawnedItems == null)
            spawnedItems = new List<MiniGameItemSaveData>();

        return spawnedItems.Find(i => i.uniqueID == uniqueId);
    }

    public bool IsItemSpawned(string uniqueId)
    {
        var itemData = GetSpawnedItemData(uniqueId);
        return itemData != null && itemData.wasSpawned;
    }

    public bool IsMiniGameCompleted(string uniqueId)
    {
        var itemData = GetSpawnedItemData(uniqueId);
        return itemData != null && itemData.isCompleted;
    }

    public void LoadSpawnedItems(List<MiniGameItemSaveData> items)
    {
        spawnedItems = items ?? new List<MiniGameItemSaveData>();

        foreach (var spawnedItem in spawnedItems)
        {
            if (!spawnedItem.wasSpawned) continue;

            var prefab = FindAnyObjectByType<MiniGameItemDictionary>()?.GetMiniGameItemPrefab(spawnedItem.miniGameItemID);
            if (prefab == null) continue;
            if (spawnedItem.isCompleted && prefab.GetComponent<MiniGameItem>()?.RemovesOnComplete == true) continue;

            ItemDropSpawner.SpawnItemAtposition(prefab, spawnedItem.spawnPosition);
        }
    }
    public void MarkIntroSeen()
    {
        HasSeenIntro = true;
        SaveGame();
    }
}
