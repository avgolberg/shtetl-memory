using System.Collections;
using UnityEngine;

public class NPC : MonoBehaviour, IInteractable
{
    public string npcId;
    public NPCDialogue[] dialogueStages;
    private NPCDialogue dialogueData;
    private int currentStageIndex = 0;
    private DialogueController dialogueUI;
    private int dialogueIndex;
    private Coroutine typingCoroutine;
    private Coroutine autoProgressCoroutine;
    private bool isTyping, isDialogueActive, isChoosing;
    private float nextVoiceTime;
    private enum QuestState { NotStarted, InProgress, Completed }
    private QuestState questState = QuestState.NotStarted;
    private NPCAnimationController animationController;
    [SerializeField] private bool switchToIdleAfterFirstDialogue;
    private bool hasSwitchedAnimation;
    private WaypointMover waypointMover;
    private bool hasFinishedDialogueOnce;

    private void Start()
    {
        dialogueUI = DialogueController.Instance;
        waypointMover = GetComponent<WaypointMover>();
        animationController = GetComponent<NPCAnimationController>();
        ResolveCurrentDialogueData();
        SyncQuestState();
    }

    public bool CanInteract()
    {
        return !isDialogueActive;
    }

    public void Interact()
    {
        if (dialogueData == null || (PauseController.IsGamePaused && !isDialogueActive))
            return;

        if (isDialogueActive)
        {
            NextLine();
        }
        else
        {
            StartDialogue();
        }
    }

    private void ResolveCurrentDialogueData()
    {
        if (dialogueStages == null || dialogueStages.Length == 0)
            return;

        currentStageIndex = 0;
        dialogueData = dialogueStages[0];

        for (int i = 0; i < dialogueStages.Length; i++)
        {
            NPCDialogue stage = dialogueStages[i];
            if (stage == null || stage.quest == null)
            {
                currentStageIndex = i;
                dialogueData = stage;
                return;
            }

            string questId = stage.quest.questID;

            if (QuestController.Instance.IsQuestHandedIn(questId))
            {
                if (i + 1 < dialogueStages.Length)
                {
                    currentStageIndex = i + 1;
                    dialogueData = dialogueStages[i + 1];
                }
                else
                {
                    currentStageIndex = i;
                    dialogueData = stage;
                }
            }
            else
            {
                currentStageIndex = i;
                dialogueData = stage;
                return;
            }
        }
    }

    //Turns to the player; somebody who sits keeps sitting as they are
    void FacePlayer()
    {
        PlayerMovement player = PlayerMovement.Current;
        if (player == null) return;
        player.StandBeside(transform);
        if (animationController != null && animationController.DefaultIdleState is NPCAnimationController.AnimState.Sit or NPCAnimationController.AnimState.SitSwing) return;
        float side = player.transform.position.x < transform.position.x ? -1 : 1;
        Vector3 s = transform.localScale;
        Transform body = GetComponentInChildren<Animator>()?.transform;
        bool mirrored = body != null && body != transform && body.localScale.x < 0; //Some bodies were turned by hand in the scene
        transform.localScale = new Vector3(side * (mirrored ? -1 : 1) * Mathf.Abs(s.x), s.y, s.z);
    }

    void StartDialogue()
    {
        dialogueUI.SetActiveNPC(this);
        waypointMover?.SetTalking(true);
        FacePlayer();

        //A quest may have been handed in since the last talk: move on to the stage that follows it
        ResolveCurrentDialogueData();
        SyncQuestState();
        bool isQuestDialogue = dialogueData.quest != null;
        bool isQuestGivenByThisNpc = isQuestDialogue && dialogueData.quest.giverNpcId == npcId;

        //Set dialogue line based on questState
        if (dialogueData.quest == null || !isQuestGivenByThisNpc)
        {
            bool talkedBefore = hasFinishedDialogueOnce ||
                (!string.IsNullOrEmpty(dialogueData.repeatAfterFlag) && SaveController.Instance.HasFlag(dialogueData.repeatAfterFlag));
            dialogueIndex = talkedBefore && dialogueData.repeatDialogueIndex >= 0
                ? dialogueData.repeatDialogueIndex
                : 0;
        }
        else if (questState == QuestState.NotStarted)
        {
            dialogueIndex = 0;
        }
        else if (questState == QuestState.InProgress)
        {
            if (IsQuestReadyToHandIn())
            {
                if (TryHandInQuest())
                    dialogueIndex = dialogueData.questCompletedIndex;
                else
                    dialogueIndex = dialogueData.questInProgressIndex;
            }
            else
            {
                dialogueIndex = dialogueData.questInProgressIndex;
            }
        }
        else if (questState == QuestState.Completed)
        {
            dialogueIndex = dialogueData.questCompletedIndex;
        }

        isDialogueActive = true;
        isChoosing = false;

        dialogueUI.SetNPCInfo(Loc.T(dialogueData.npcName), dialogueData.npcPortrait);
        dialogueUI.ShowDialogueUI(true);
        PauseController.SetPause(true);

        DisplayCurrentLine();
    }

    private void SyncQuestState()
    {
        if (dialogueData == null || dialogueData.quest == null) return;

        string questID = dialogueData.quest.questID;

        if (QuestController.Instance.IsQuestHandedIn(questID))
        {
            questState = QuestState.Completed;
        }
        else if (QuestController.Instance.IsQuestActive(questID))
        {
            questState = QuestState.InProgress;
        }
        else
        {
            questState = QuestState.NotStarted;
        }
    }

    IEnumerator TypeLine()
    {
        if (!isDialogueActive)
            yield break;

        isTyping = true;
        string line = Loc.T(dialogueData.dialogueLines[dialogueIndex]);
        dialogueUI.SetDialogueText(line, true);
        int skipped = 0;

        for (int i = 0; i < line.Length; i++)
        {
            if (!isDialogueActive)
                yield break;

            char letter = line[i];
            dialogueUI.SetVisibleCharacters(i + 1);
            if (!char.IsWhiteSpace(letter) && Time.unscaledTime >= nextVoiceTime)
            {
                AudioClip clip = dialogueData.voiceSounds[
                    Random.Range(0, dialogueData.voiceSounds.Length)
                ];
                SoundEffectManager.PlayVoice(
                    new AudioClipData(clip, dialogueData.voiceVolume),
                    dialogueData.voicePitch
                );

                nextVoiceTime = Time.unscaledTime + Random.Range(0.04f, 0.08f);
            }
            float delay = dialogueData.typingSpeed * Prefs.TypingFactor * PauseAfter(letter, line, i);
            if (delay > 0f || ++skipped % 20 == 0) yield return new WaitForSecondsRealtime(delay);
        }

        isTyping = false;
        typingCoroutine = null;

        OnLineShown();
    }

    //Runs once per line when its text is complete, whether it was typed out or revealed early
    void OnLineShown()
    {
        if (!isDialogueActive)
            return;

        HandleJournalUpdateForCurrentLine();
        HandleLineEvents();

        if (HandleQuestHandInJump())
            return;

        // Auto progress
        if (Prefs.AutoContinue && dialogueData.autoProgressLines.Length > dialogueIndex &&
            dialogueData.autoProgressLines[dialogueIndex])
        {
            if (autoProgressCoroutine != null)
                StopCoroutine(autoProgressCoroutine);

            autoProgressCoroutine = StartCoroutine(AutoProgress());
        }
    }

    //Space: shows the whole typing line, or goes on to the next line. Choices wait for the player's click.
    public void Advance()
    {
        if (!isDialogueActive || isChoosing)
            return;

        NextLine();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    //Development only: plays the rest of the conversation at once through the normal line logic (journal updates,
    //quest hand-ins, rewards, stage changes) and stops at the next choice, which the tester still makes
    public void DevSkipToChoiceOrEnd()
    {
        for (int guard = 0; guard < 500 && isDialogueActive && !isChoosing; guard++)
            NextLine();
    }
#endif

    //Short natural pauses after punctuation; the NPC's typingSpeed sets the overall pace
    static float PauseAfter(char letter, string line, int index)
    {
        bool lineEnds = index == line.Length - 1;
        if (lineEnds) return 1f;
        if (letter == '.' && line[index + 1] == '.') return 1f; //"..." pauses once, after the last dot
        if (letter == '.' || letter == '!' || letter == '?') return 6f;
        if (letter == ',' || letter == ':' || letter == ';' || letter == '…') return 3f;
        return 1f;
    }

    void NextLine()
    {
        if (!isDialogueActive)
            return;

        SoundEffectManager.StopVoice();

        if (isTyping)
        {
            if (typingCoroutine != null)
            {
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
            }
            dialogueUI.SetDialogueText(Loc.T(dialogueData.dialogueLines[dialogueIndex]));
            isTyping = false;

            OnLineShown();
            return;
        }

        //A pending auto progress would skip a second line after this one
        if (autoProgressCoroutine != null)
        {
            StopCoroutine(autoProgressCoroutine);
            autoProgressCoroutine = null;
        }

        dialogueUI.ClearChoices();

        if (HandleQuestHandInJump())
            return;

        if (dialogueData.endDialogueLines.Length > dialogueIndex && dialogueData.endDialogueLines[dialogueIndex])
        {
            EndDialogue();
            return;
        }

        foreach (DialogueChoice dialogueChoice in dialogueData.choices)
        {
            //A line whose options are all hidden by story flags simply goes on
            if (dialogueChoice.dialogueIndex == dialogueIndex && DisplayChoices(dialogueChoice))
                return;
        }

        if (dialogueIndex + 1 < dialogueData.dialogueLines.Length)
        {
            dialogueIndex++;
            DisplayCurrentLine();
        }
        else
        {
            if (currentStageIndex + 1 < dialogueStages.Length)
            {
                currentStageIndex++;
                dialogueData = dialogueStages[currentStageIndex];
                dialogueIndex = 0;
                questState = QuestState.NotStarted;
                DisplayCurrentLine();
            }
            else
            {
                EndDialogue();
            }
        }
    }

    bool TryHandInQuest()
    {
        if (dialogueData.quest == null) return false;

        string id = dialogueData.quest.questID;

        if (!QuestController.Instance.IsQuestCompleted(id)) return false;
        if (QuestController.Instance.IsQuestHandedIn(id)) return false;

        RewardsController.Instance.GiveQuestReward(dialogueData.quest, gameObject);
        QuestController.Instance.HandInQuest(id);
        questState = QuestState.Completed;

        return true;
    }

    bool HandleQuestHandInJump()
    {
        if (dialogueData.quest == null) return false;

        if (dialogueData.questHandInIndex == null) return false;
        if (dialogueIndex < 0 || dialogueIndex >= dialogueData.questHandInIndex.Length) return false;

        if (!dialogueData.questHandInIndex[dialogueIndex]) return false;

        if (TryHandInQuest())
        {
            dialogueIndex = dialogueData.questCompletedIndex;
            dialogueUI.ClearChoices();

            if (dialogueIndex >= 0 && dialogueIndex < dialogueData.dialogueLines.Length)
            {
                DisplayCurrentLine();
            }
            else
            {
                EndDialogue();
            }
            return true;
        }

        return false;
    }

    //Shows the options whose story-flag conditions are met; false if none is
    bool DisplayChoices(DialogueChoice choice)
    {
        int shown = 0;
        for (int i = 0; i < choice.choices.Length; i++)
        {
            if (!IsChoiceVisible(choice, i))
                continue;

            int nextIndex = choice.nextDialogueIndexes[i];
            bool givesQuest = choice.givesQuest != null && i < choice.givesQuest.Length && choice.givesQuest[i];

            dialogueUI.CreateChoiceButton(
                Loc.T(choice.choices[i]),
                () => ChooseOption(nextIndex, givesQuest)
            );
            shown++;
        }
        if (shown == 0)
            return false;

        dialogueUI.FitChoiceButtonsWidth();
        dialogueUI.AdjustDialoguePanelPosition(shown);
        isChoosing = true;
        return true;
    }

    static bool IsChoiceVisible(DialogueChoice choice, int i)
    {
        SaveController save = SaveController.Instance;
        string requires = choice.requiresFlags != null && i < choice.requiresFlags.Length ? choice.requiresFlags[i] : null;
        string hiddenBy = choice.hiddenByFlags != null && i < choice.hiddenByFlags.Length ? choice.hiddenByFlags[i] : null;
        return save.HasAllFlags(requires) && !save.HasAnyFlag(hiddenBy);
    }

    void HandleLineEvents()
    {
        if (dialogueData.lineEvents == null) return;

        foreach (DialogueLineEvent lineEvent in dialogueData.lineEvents)
        {
            if (lineEvent == null || lineEvent.lineIndex != dialogueIndex) continue;

            //The journal stage first: its popup then also covers the clue lines the flags show in the same topic
            if (!string.IsNullOrEmpty(lineEvent.journalTopicId))
                JournalController.Instance.AdvanceTopicTo(lineEvent.journalTopicId, lineEvent.journalStage);

            if (!string.IsNullOrWhiteSpace(lineEvent.setFlags))
            {
                foreach (string flag in lineEvent.setFlags.Split(','))
                {
                    if (!string.IsNullOrWhiteSpace(flag))
                        SaveController.Instance.SetFlag(flag.Trim());
                }
            }

            if (!string.IsNullOrEmpty(lineEvent.completeObjective))
                QuestController.Instance.CompleteObjective(lineEvent.completeObjective);

            if (!string.IsNullOrEmpty(lineEvent.reachLocation))
                QuestController.Instance.NotifyLocationReached(lineEvent.reachLocation);

            QuestController.Instance.StartQuest(lineEvent.startQuest);
        }
    }

    void ChooseOption(int nextIndex, bool givesQuest)
    {
        isChoosing = false;
        if (givesQuest)
        {
            QuestController.Instance.AcceptQuest(dialogueData.quest);
            questState = QuestState.InProgress;
        }

        dialogueIndex = nextIndex;
        dialogueUI.ClearChoices();
        DisplayCurrentLine();
    }

    void DisplayCurrentLine()
    {
        if (!isDialogueActive)
            return;

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }
        if (autoProgressCoroutine != null)
        {
            StopCoroutine(autoProgressCoroutine);
            autoProgressCoroutine = null;
        }
        nextVoiceTime = Time.unscaledTime;
        typingCoroutine = StartCoroutine(TypeLine());
    }

    IEnumerator AutoProgress()
    {
        //Time to read: at least the character's own pause, longer for long lines and slow text
        float reading = 1.2f + 0.06f * dialogueData.dialogueLines[dialogueIndex].Length;
        yield return new WaitForSecondsRealtime(Mathf.Max(dialogueData.autoProgressDelay, reading) * Mathf.Max(0.8f, Prefs.TypingFactor));

        autoProgressCoroutine = null;

        if (!isDialogueActive)
            yield break;

        NextLine();
    }
    public void EndDialogue()
    {
        isDialogueActive = false;
        isTyping = false;
        isChoosing = false;

        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        if (autoProgressCoroutine != null)
        {
            StopCoroutine(autoProgressCoroutine);
            autoProgressCoroutine = null;
        }

        SoundEffectManager.StopVoice();
        dialogueUI.SetDialogueText("");
        //Closed while choosing: the old buttons would still show (and work) at the start of the next talk
        dialogueUI.ClearChoices();
        dialogueUI.ShowDialogueUI(false);

        if (switchToIdleAfterFirstDialogue && !hasSwitchedAnimation && animationController != null)
        {
            animationController.SetDefaultIdleState(NPCAnimationController.AnimState.Idle);
            hasSwitchedAnimation = true;
        }

        dialogueUI.SetActiveNPC(null);
        waypointMover?.SetTalking(false);
        PauseController.SetPause(false);
        hasFinishedDialogueOnce = true;
    }

    private bool IsQuestReadyToHandIn()
    {
        if (dialogueData.quest == null) return false;

        string questID = dialogueData.quest.questID;
        return QuestController.Instance.IsQuestCompleted(questID)
            && !QuestController.Instance.IsQuestHandedIn(questID);
    }

    void HandleJournalUpdateForCurrentLine()
    {
        if (dialogueData.journalUpdates == null) return;
        if (dialogueIndex < 0 || dialogueIndex >= dialogueData.journalUpdates.Length) return;

        DialogueJournal update = dialogueData.journalUpdates[dialogueIndex];
        if (update == null || !update.trigger) return;

        if (!string.IsNullOrEmpty(update.topicId))
        {
            JournalController.Instance.UnlockOrUpdateTopic(update.topicId, update.stageIndex);
        }
    }
}
