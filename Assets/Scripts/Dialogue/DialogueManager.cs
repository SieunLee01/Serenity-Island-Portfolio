using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance;

    [Header("UI References")]
    public GameObject dialogueBoxPanel;
    public GameObject dialogueClickArea;
    public TextMeshProUGUI speakerNameText;
    public TextMeshProUGUI dialogueText;

    [Header("Settings")]
    public float typingSpeed = 0.02f;

    private List<DialogueItem> currentDialogueList;
    private int currentLineIndex = 0;
    private Coroutine typingCoroutine;
    private bool isTyping = false;
    private bool isWaitingForChoice = false;
    private bool isWaitingForCheckpoint = false;
    private string currentSentence = "";
    private string currentScriptKey;

    private bool? pendingCheckpointChoice = null;

    // DG 씬 조사 모드 여부 플래그
    private bool isInspectMode = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    private void Start()
    {
        if (dialogueBoxPanel != null) dialogueBoxPanel.SetActive(false);
        if (dialogueClickArea != null) dialogueClickArea.SetActive(false);
    }

    // 일반 VN 씬 시나리오 대사 시작
    public void StartDialogue(string scriptKey)
    {
        isInspectMode = false; // VN 모드
        currentScriptKey = scriptKey;
        currentDialogueList = DialogueDatabase.GetDialogueScript(scriptKey);

        if (currentDialogueList == null || currentDialogueList.Count == 0)
        {
            Debug.LogWarning($"'{scriptKey}'에 해당하는 대사 데이터를 찾을 수 없습니다!");
            return;
        }

        currentLineIndex = 0;
        isWaitingForChoice = false;
        isWaitingForCheckpoint = false;
        pendingCheckpointChoice = null;

        if (dialogueBoxPanel != null) dialogueBoxPanel.SetActive(true);
        if (dialogueClickArea != null) dialogueClickArea.SetActive(true);

        DisplayLine();
    }

    // =========================================================
    // DG 씬 가구/아이템 조사 전용 함수
    // =========================================================

    /// <summary>
    /// DialogueItem 리스트로 조사 대사를 출력합니다 (isInspect = true 시 클릭 넘김 없이 유지)
    /// </summary>
    public void StartCustomDialogue(List<DialogueItem> customDialogueList, bool isInspect = true)
    {
        if (customDialogueList == null || customDialogueList.Count == 0) return;

        textToken++; // 앞서 띄운 시간제한 텍스트가 이 대사를 닫지 않게
        isInspectMode = isInspect;
        currentScriptKey = null;
        currentDialogueList = customDialogueList;
        currentLineIndex = 0;
        isWaitingForChoice = false;
        isWaitingForCheckpoint = false;
        pendingCheckpointChoice = null;

        if (dialogueBoxPanel != null) dialogueBoxPanel.SetActive(true);

        // 줌인 조사 모드일 때는 대사창 클릭 영역을 켜지 않음 (카메라/화면 클릭 방해 안 받게)
        if (dialogueClickArea != null) dialogueClickArea.SetActive(!isInspectMode);

        DisplayLine();
    }

    /// <summary>
    /// 단순 1줄 텍스트만 띄우고 싶을 때 사용
    /// </summary>
    public void ShowInspectText(string sentence, string speakerName = " ")
    {
        List<DialogueItem> inspectList = new List<DialogueItem>
        {
            new DialogueItem(speakerName, sentence)
        };
        StartCustomDialogue(inspectList, true);
    }

    private int textToken;

    /// <summary>
    /// 1줄 텍스트를 띄우고 seconds초 뒤 자동으로 닫음 (아이템 획득 혼잣말 등).
    /// 그 사이 다른 대사가 시작되면 그 대사는 닫지 않는다.
    /// </summary>
    public void ShowTimedText(string sentence, float seconds, string speakerName = " ")
    {
        ShowInspectText(sentence, speakerName);
        StartCoroutine(HideTimedText(textToken, seconds));
    }

    private IEnumerator HideTimedText(int token, float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (token == textToken && isInspectMode) HideInspectText();
    }

    /// <summary>
    /// {PLAYER}를 플레이어 이름으로 바꾼다. 바로 뒤 조사(은/는, 이/가, 을/를, 과/와)는
    /// 이름의 받침에 맞게 고친다. 예: "{PLAYER}는" → "지민은" / "하나는"
    /// </summary>
    public static string ReplacePlayer(string text, string playerName)
    {
        if (string.IsNullOrEmpty(text) || !text.Contains("{PLAYER}")) return text;
        bool batchim = HasBatchim(playerName);
        return System.Text.RegularExpressions.Regex.Replace(text, @"\{PLAYER\}(은|는|이|가|을|를|과|와)?", m =>
        {
            string josa = m.Groups[1].Value;
            switch (josa)
            {
                case "은": case "는": josa = batchim ? "은" : "는"; break;
                case "을": case "를": josa = batchim ? "을" : "를"; break;
                case "과": case "와": josa = batchim ? "과" : "와"; break;
                case "이": case "가":
                    // "{PLAYER}이에요" 같은 서술격 '이'는 건드리지 않도록 뒤 글자가 없거나 공백/문장부호일 때만
                    int next = m.Index + m.Length;
                    bool isSubject = next >= text.Length || !char.IsLetter(text[next]);
                    if (isSubject) josa = batchim ? "이" : "가";
                    break;
            }
            return playerName + josa;
        });
    }

    private static bool HasBatchim(string word)
    {
        if (string.IsNullOrEmpty(word)) return false;
        char c = word[word.Length - 1];
        if (c >= 0xAC00 && c <= 0xD7A3) return (c - 0xAC00) % 28 != 0;
        // 한글이 아니면(영문/숫자) 받침 없는 것으로 처리
        return false;
    }

    /// <summary>
    /// DG 씬에서 줌아웃 시 대사창을 끄는 함수
    /// </summary>
    public void HideInspectText()
    {
        isInspectMode = false;
        CloseDialogue();
    }

    // =========================================================

    private void DisplayLine()
    {
        if (currentLineIndex < currentDialogueList.Count)
        {
            var line = currentDialogueList[currentLineIndex];

            // ★ 1. PlayerPrefs에서 저장된 플레이어 이름 가져오기 (없으면 "주인공")
            string playerName = PlayerPrefs.GetString(PlayerPrefsKeys.PlayerName, "주인공");

            // ★ 2. 화자 이름과 대사 본문의 {PLAYER} 태그를 플레이어 이름으로 치환
            string finalSpeaker = ReplacePlayer(line.speakerName, playerName);
            string finalSentence = ReplacePlayer(line.sentence, playerName);

            // ★ 3. "다희퇴장" 등 연출용 키워드일 경우 UI 이름표를 비워둠 (나레이션 처리)
            if (finalSpeaker.Equals("다희퇴장") || finalSpeaker.Contains("{HIDE_"))
            {
                speakerNameText.text = "";
            }
            else
            {
                speakerNameText.text = finalSpeaker;
            }

            currentSentence = finalSentence;

            // ★ 4. 화자(speaker) 변경에 따른 3D 캐릭터 연출(이동/퇴장/딤처리) 자동 감지 및 갱신
            if (CharacterManager.Instance != null)
            {
                CharacterManager.Instance.OnLineDisplayed(finalSpeaker);
            }

            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            typingCoroutine = StartCoroutine(TypeSentence(finalSentence));
        }
        else
        {
            // 조사 모드일 때는 대사가 끝나도 텍스트창을 닫거나 시나리오를 진행하지 않고 화면을 유지
            if (isInspectMode) return;

            string nextKey = DialogueDatabase.GetNextScriptKey(currentScriptKey);

            if (!string.IsNullOrEmpty(nextKey))
            {
                StartDialogue(nextKey);
            }
            else
            {
                CloseDialogue();

                // 엔딩 조건 체크 (Day 3 YES 선택 또는 호감도 조건)
                bool isYesSelected = (pendingCheckpointChoice == true);
                if (EndingManager.Instance != null)
                {
                    bool isEndingTriggered = EndingManager.Instance.CheckVNStageEnd(isYesSelected);
                    if (isEndingTriggered) return;
                }

                if (pendingCheckpointChoice != null)
                {
                    ExecuteCheckpointResult();
                }
            }
        }
    }

    private IEnumerator TypeSentence(string sentence)
    {
        dialogueText.text = "";
        isTyping = true;

        foreach (char letter in sentence.ToCharArray())
        {
            dialogueText.text += letter;
            yield return new WaitForSeconds(typingSpeed);
        }

        isTyping = false;

        if (!isInspectMode)
        {
            CheckAndShowChoice();
        }
    }

    private void CheckAndShowChoice()
    {
        var line = currentDialogueList[currentLineIndex];
        if (line.linkedChoice != null && AffectionManager.Instance != null)
        {
            isWaitingForChoice = true;
            AffectionManager.Instance.ShowChoices(line.linkedChoice);

            AffectionManager.Instance.onChoiceCompleted = (selectedIndex) =>
            {
                isWaitingForChoice = false;

                // 현재 대사 키(currentScriptKey)와 선택 번호로 올바른 분기 키 구하기
                string nextRouteKey = GetNextRouteKey(currentScriptKey, selectedIndex);

                if (!string.IsNullOrEmpty(nextRouteKey))
                {
                    StartDialogue(nextRouteKey);
                }
                else
                {
                    Debug.LogError($"[DialogueManager] '{currentScriptKey}'에 대한 선택지 분기 키를 찾을 수 없습니다.");
                }
            };
        }
    }

    /// <summary>
    /// 대사 키와 클릭한 선택지 번호(0, 1, 2)에 따라 다단계 분기 키를 반환하는 함수
    /// </summary>
    private string GetNextRouteKey(string scriptKey, int selectedIndex)
    {
        char optionLetter = selectedIndex == 0 ? 'A' : (selectedIndex == 1 ? 'B' : 'C');

        switch (scriptKey)
        {
            // ===== DAY 1 =====
            case "Chapter1_Event":
                return $"Route_{optionLetter}1";
            case "Chapter1_Next":
                return $"Route_{optionLetter}1-1";

            // ===== DAY 2 =====
            case "Chapter2_Intro":
                return $"Route_{optionLetter}2";
            case "Chapter2_Event1":
                return $"Route_{optionLetter}2-1";

            // ===== DAY 3 =====
            case "Chapter3_Intro":
                return $"Route_{optionLetter}3";
            case "Chapter3_Event1":
                return $"Route_{optionLetter}3-1";

            default:
                int day = (StageManager.Instance != null) ? StageManager.Instance.currentDay : 1;
                return $"Route_{optionLetter}{day}";
        }
    }

    public void OnClickDialogueBox()
    {
        // DG 조사 모드이거나 선택지/체크포인트 대기 중일 때는 대사창 클릭 무시
        if (isInspectMode || isWaitingForChoice || isWaitingForCheckpoint) return;

        bool isCheckpointActive = GameController.Instance != null && GameController.Instance.checkpointPanel != null && GameController.Instance.checkpointPanel.activeSelf;
        if (isCheckpointActive) return;

        if (isTyping)
        {
            StopCoroutine(typingCoroutine);
            dialogueText.text = currentSentence;
            isTyping = false;
            CheckAndShowChoice();
        }
        else
        {
            var line = currentDialogueList[currentLineIndex];

            if (line.triggerCheckpoint && pendingCheckpointChoice == null)
            {
                TriggerCheckpointPopup();
                return;
            }

            currentLineIndex++;
            DisplayLine();
        }
    }

    private void TriggerCheckpointPopup()
    {
        isWaitingForCheckpoint = true;

        if (GameController.Instance == null)
        {
            GameController.Instance = FindFirstObjectByType<GameController>();
        }

        if (GameController.Instance != null)
        {
            GameController.Instance.OpenCheckpointPanel();
        }
    }

    public void OnCheckpointChoiceMade(bool isYes)
    {
        pendingCheckpointChoice = isYes;
        isWaitingForCheckpoint = false;

        if (GameController.Instance != null && GameController.Instance.checkpointPanel != null)
        {
            GameController.Instance.checkpointPanel.SetActive(false);
        }

        currentLineIndex++;
        DisplayLine();
    }

    private void ExecuteCheckpointResult()
    {
        if (pendingCheckpointChoice == true)
        {
            // StageManager 내부에서 자동으로 SleepEffect 재생 후 결과창 출력
            if (StageManager.Instance != null)
            {
                StageManager.Instance.TriggerStageEndDynamic();
            }
            Debug.Log("[Checkpoint 결과] Yes 선택 반영 -> 눈 감김 연출 후 결과창 출력!");
        }
        else
        {
            string targetScene = (StageManager.Instance != null) ? StageManager.Instance.dgRoomSceneName : "DG-Room";

            if (SleepEffect.Instance != null)
            {
                SleepEffect.Instance.PlaySleepEffect(() =>
                {
                    if (SceneFader.Instance != null)
                        SceneFader.Instance.ChangeScene(targetScene);
                    else
                        SceneManager.LoadScene(targetScene);
                });
            }
            else
            {
                if (SceneFader.Instance != null)
                    SceneFader.Instance.ChangeScene(targetScene);
                else
                    SceneManager.LoadScene(targetScene);
            }

            Debug.Log("[Checkpoint 결과] No 선택 반영 -> 눈 감김 연출 후 DG 씬으로 이동!");
        }
    }

    public void CloseDialogue()
    {
        if (dialogueBoxPanel != null) dialogueBoxPanel.SetActive(false);
        if (dialogueClickArea != null) dialogueClickArea.SetActive(false);

        // 대화 종료 시 다희 퇴장 및 사라 위치 복귀
        if (CharacterManager.Instance != null)
        {
            CharacterManager.Instance.HideDaheeAndResetSara();
        }

        Debug.Log("[DialogueManager] 대화가 모두 종료되었습니다.");
    }
}
