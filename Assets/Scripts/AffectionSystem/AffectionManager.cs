using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AffectionManager : MonoBehaviour
{
    public static AffectionManager Instance;

    [HideInInspector] public GameObject choiceButtonGroup;
    [HideInInspector] public Button[] uiButtons = new Button[3];
    [HideInInspector] public TextMeshProUGUI[] buttonTexts = new TextMeshProUGUI[3];

    [HideInInspector] public GameObject resultNoticePanel;
    [HideInInspector] public TextMeshProUGUI resultNoticeText;

    public System.Action<int> onChoiceCompleted;

    // 현재 씬의 표정/파티클 연출 (VN 씬에만 있음, 없으면 연출 생략)
    private AffectionButtonEffect reactionEffect;
    private CharacterExpressionController faceExpression;

    private ChoiceSetData currentSetData;
    private Dictionary<string, int> stageChanges = new Dictionary<string, int>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        onChoiceCompleted = null;

        // 씬이 시작될 때 이전 씬의 데이터 초기화
        choiceButtonGroup = null;
        uiButtons = new Button[3];
        buttonTexts = new TextMeshProUGUI[3];
        resultNoticePanel = null;
        resultNoticeText = null;
        reactionEffect = FindFirstObjectByType<AffectionButtonEffect>(FindObjectsInactive.Include);
        faceExpression = FindFirstObjectByType<CharacterExpressionController>(FindObjectsInactive.Include);

        // 노티스 패널 찾기
        FindNoticePanelAutomatically();

        // 씬 안에서 꺼져 있는 선택지 UI까지 매니저가 샅샅이 찾아냅니다!
        FindChoicePanelAutomatically();
    }

    private void FindNoticePanelAutomatically()
    {
        Scene currentScene = SceneManager.GetActiveScene();
        foreach (GameObject root in currentScene.GetRootGameObjects())
        {
            Transform foundNotice = FindDeepChild(root.transform, "Notice");
            if (foundNotice != null)
            {
                resultNoticePanel = foundNotice.gameObject;
                break;
            }
        }

        if (resultNoticePanel != null)
        {
            resultNoticeText = resultNoticePanel.GetComponentInChildren<TextMeshProUGUI>(true);
            resultNoticePanel.SetActive(false);
        }
    }

    private void FindChoicePanelAutomatically()
    {
        Scene currentScene = SceneManager.GetActiveScene();
        foreach (GameObject root in currentScene.GetRootGameObjects())
        {
            // true 옵션을 주면 하이어라키에서 비활성화(꺼져있는) 오브젝트까지 모두 스캔합니다.
            ChoicePanelUI[] panels = root.GetComponentsInChildren<ChoicePanelUI>(true);
            if (panels.Length > 0)
            {
                ChoicePanelUI panel = panels[0];
                // 매니저가 패널을 찾은 즉시 버튼 정보를 가져와 스스로 등록시킵니다.
                RegisterChoiceUI(panel.choiceButtonGroup, panel.uiButtons, panel.buttonTexts);
                break;
            }
        }
    }

    private Transform FindDeepChild(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name) return child;
            Transform result = FindDeepChild(child, name);
            if (result != null) return result;
        }
        return parent.name == name ? parent : null;
    }

    public void RegisterChoiceUI(GameObject group, Button[] buttons, TextMeshProUGUI[] texts)
    {
        choiceButtonGroup = group;
        uiButtons = buttons;
        buttonTexts = texts;

        if (choiceButtonGroup != null) choiceButtonGroup.SetActive(false);

        for (int i = 0; i < uiButtons.Length; i++)
        {
            if (uiButtons[i] != null)
            {
                int index = i;
                uiButtons[i].onClick.RemoveAllListeners();
                uiButtons[i].onClick.AddListener(() => OnClickChoiceButton(index));
            }
        }
        Debug.Log("[AffectionManager] 현재 씬의 꺼져 있던 선택지 UI가 성공적으로 자동 등록되었습니다!");
    }

    public void ShowChoices(ChoiceSetData setData)
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (setData == null || setData.choices == null || setData.choices.Length < 3)
        {
            Debug.LogWarning("선택지 데이터가 비어있거나 올바르지 않습니다!");
            return;
        }

        currentSetData = setData;

        for (int i = 0; i < uiButtons.Length; i++)
        {
            if (uiButtons[i] != null && buttonTexts[i] != null)
            {
                buttonTexts[i].text = setData.choices[i].choiceText;
                uiButtons[i].gameObject.SetActive(true);
            }
        }

        if (choiceButtonGroup != null)
        {
            choiceButtonGroup.SetActive(true);
            Debug.Log($"[호감도 시스템] '{setData.name}' 선택지가 화면에 켜졌습니다.");
        }
        else
        {
            Debug.LogError("[AffectionManager] choiceButtonGroup이 비어있습니다! 씬에 ChoicePanelUI가 존재하는지 확인해주세요.");
        }
    }

    public void OnClickChoiceButton(int buttonIndex)
    {
        ChoiceContent selectedChoice = currentSetData.choices[buttonIndex];

        string targetName = "캐릭터";
        if (currentSetData != null && currentSetData.targetCharacter != null)
        {
            currentSetData.targetCharacter.AddAffection(selectedChoice.scoreReward);
            targetName = currentSetData.targetCharacter.characterName;

            if (!stageChanges.ContainsKey(targetName)) stageChanges[targetName] = 0;
            stageChanges[targetName] += selectedChoice.scoreReward;
        }

        PlayReaction(selectedChoice.scoreReward);

        if (choiceButtonGroup != null)
        {
            choiceButtonGroup.SetActive(false);
        }

        ShowResultNotice(targetName, selectedChoice.scoreReward);

        onChoiceCompleted?.Invoke(buttonIndex);
        onChoiceCompleted = null;
    }

    public List<int> GetStageResults(List<CharacterData> characterOrder)
    {
        List<int> results = new List<int>();
        foreach (var charData in characterOrder)
        {
            results.Add(stageChanges.ContainsKey(charData.characterName) ? stageChanges[charData.characterName] : 0);
        }
        return results;
    }

    public void ResetStageChanges() => stageChanges.Clear();

    // 캐릭터 반응 연출: 표정 애니메이션 + 파티클 + 효과음
    private void PlayReaction(int score)
    {
        if (reactionEffect != null) reactionEffect.PlayByScore(score);

        // 얼굴 블렌드셰이프 표정 (happy / bad / none)
        if (faceExpression != null) faceExpression.SetExpressionByScore(score);

        if (SoundManager.Instance != null)
        {
            if (score > 0) SoundManager.Instance.PlayAffectionUp();
            else if (score < 0) SoundManager.Instance.PlayAffectionDown();
        }
    }

    private void ShowResultNotice(string characterName, int score)
    {
        if (resultNoticePanel == null || resultNoticeText == null) return;

        if (score > 0)
        {
            resultNoticeText.text = $"{characterName}의 호감도가 상승했습니다!";
        }
        else if (score < 0)
        {
            resultNoticeText.text = $"{characterName}의 호감도가 하락했습니다!";
        }
        else
        {
            resultNoticeText.text = $"{characterName}의 호감도가 변하지 않았습니다.";
        }

        resultNoticePanel.SetActive(true);

        CancelInvoke(nameof(CloseResultNotice));
        Invoke(nameof(CloseResultNotice), 2.0f);
    }

    private void CloseResultNotice()
    {
        if (resultNoticePanel != null)
        {
            resultNoticePanel.SetActive(false);
        }
    }

    public void ResetAllAffection()
    {
        // 1. 임시 호감도 변경사항 리셋
        ResetStageChanges();

        // 2. 캐릭터 데이터 폴더(Resources/C-DataFiles)의 CharacterData 에셋 가져오기
        //    (경로를 ""로 두면 Resources 전체를 읽게 되므로 폴더를 지정)
        CharacterData[] allCharacters = Resources.LoadAll<CharacterData>(CharacterData.ResourcesFolder);

        // Resources 폴더 밖에 있는 경우를 대비한 Fallback
        if (allCharacters == null || allCharacters.Length == 0)
        {
            allCharacters = Resources.FindObjectsOfTypeAll<CharacterData>();
        }

        foreach (var character in allCharacters)
        {
            if (character != null)
            {
                character.ResetAffection(); // CharacterData.cs의 ResetAffection() 호출
            }
        }

        Debug.Log("[AffectionManager] 모든 CharacterData 호감도가 시작값으로 리셋되었습니다.");
    }
}