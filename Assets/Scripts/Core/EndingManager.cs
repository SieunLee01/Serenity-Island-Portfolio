using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum EndingType
{
    None,
    Ending1_PureVNOnly,     // [엔딩 1] DG 탐색 없이 Day 3 VN 마침
    Ending2_AllNotes,       // [엔딩 2] 쪽지 4개 수집 완료
    Ending3_TimeOver,       // [엔딩 3] DG 씬 타임오버
    Ending4_BadAffection,   // [엔딩 4] 호감도 0 이하
    Ending5_GoodAffection,  // [엔딩 5] 호감도 10 이상
    Ending6_IncompleteNotes, // [엔딩 6] DG 탐색을 했으나 쪽지 미완성
    Ending7_EternalVoyage,   // [엔딩 7] 배를 고침 + 쪽지 미완성
    Ending8_UnpeacefulSerenity, // [엔딩 8] 배를 고침 + 쪽지 4개 완성
    Ending9_AffectionNotes,  // [엔딩 9] 호감도 최대 + 쪽지 4개 완성
    Ending10_AffectionShip,  // [엔딩 10] 호감도 최대 + 배 수리 도구 보유
    Ending11_AffectionAll    // [엔딩 11] 호감도 최대 + 쪽지 4개 완성 + 배 수리 도구 보유
}

/// <summary>
/// 엔딩 판정과 엔딩 씬 전환을 담당한다. 모든 엔딩은 PlayEnding()을 통해서만 지정/전환된다.
/// </summary>
public class EndingManager : MonoBehaviour
{
    public static EndingManager Instance { get; private set; }

    private const int RequiredNoteCount = 4;

    [Header("씬 이동 설정")]
    [SerializeField] private string endingSceneName = "Ending";

    [Header("캐릭터 데이터 연동")]
    [SerializeField] private CharacterData targetCharacter;

    /// <summary>이번 회차에 DG(밤) 씬을 한 번이라도 탐색했는지</summary>
    public bool HasExploredDG { get; private set; }

    /// <summary>판정된 엔딩 (Ending 씬의 EndingSceneUI가 읽음)</summary>
    public EndingType CurrentEnding { get; private set; } = EndingType.None;

    // 진행 상태는 캐싱하지 않고 필요한 시점에 원본(StageManager, InventorySystem)에서 바로 읽는다
    private int CurrentDay => StageManager.Instance != null ? StageManager.Instance.currentDay : 1;
    private int CollectedNoteCount => InventorySystem.Instance != null ? InventorySystem.Instance.GetNoteCount() : 0;
    private int CurrentAffection => targetCharacter != null ? targetCharacter.AffectionScore : 4;
    private bool HasAllNotes => CollectedNoteCount >= RequiredNoteCount;
    private bool HasShipKit => InventorySystem.Instance != null && InventorySystem.Instance.HasItem(CombineRecipes.ShipKitId);
    private bool IsMaxAffection => targetCharacter != null && CurrentAffection >= targetCharacter.maxAffection;

    private bool isLoadingEnding = false;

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
        }
    }

    /// <summary>
    /// EndingManager는 Title 씬에만 배치되어 있다.
    /// 에디터에서 VN/DG 씬부터 바로 플레이해도 엔딩 판정이 동작하도록, 없으면 자동으로 만든다.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (Instance != null) return;

        var manager = new GameObject(nameof(EndingManager)).AddComponent<EndingManager>();
        // 첫 씬의 sceneLoaded 이벤트는 이미 지나갔으므로 직접 반영 (DG 씬에서 바로 시작한 경우)
        manager.OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void Start()
    {
        // targetCharacter가 인스펙터에서 비어있을 경우 Resources에서 자동으로 탐색 및 할당
        if (targetCharacter == null)
        {
            targetCharacter = Resources.Load<CharacterData>($"{CharacterData.ResourcesFolder}/Sara");
            if (targetCharacter == null)
            {
                foreach (CharacterData character in Resources.LoadAll<CharacterData>(CharacterData.ResourcesFolder))
                {
                    if (character.characterName == "Sara") { targetCharacter = character; break; }
                }
            }
        }
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name.StartsWith("DG"))
        {
            HasExploredDG = true;
        }
    }

    // =========================================================
    // 1. [VN 스테이지 대사 종료 시점] 호출
    // returns: 엔딩으로 직행하면 true, 일반 진행(결과창 등)이면 false
    // =========================================================
    public bool CheckVNStageEnd(bool isYesSelectedAtCheckpoint)
    {
        int affection = CurrentAffection;
        Debug.Log($"[EndingManager] CheckVNStageEnd - Day: {CurrentDay}, Affection: {affection}, YesSelected: {isYesSelectedAtCheckpoint}");

        // [우선순위 1] 호감도 0 이하 (체크포인트 선택지 상관없이 즉시 엔딩 4)
        if (targetCharacter != null && affection <= 0)
        {
            PlayEnding(EndingType.Ending4_BadAffection);
            return true;
        }

        // [우선순위 2] 호감도 최대치 이상 (체크포인트 선택지 상관없이 즉시 엔딩)
        // 쪽지 완성 / 배 수리 도구 보유와 겹치면 전용 엔딩 9~11, 아니면 엔딩 5
        if (IsMaxAffection)
        {
            PlayEnding(GetMaxAffectionEnding());
            return true;
        }

        // [우선순위 3] Day 3 VN 종료 시점에 체크포인트 YES 선택
        if (CurrentDay >= 3 && isYesSelectedAtCheckpoint)
        {
            TriggerFinalEnding();
            return true;
        }

        // 엔딩 조건 미충족 -> 일반 진행 (다음 씬 진행 또는 결과창 출력)
        return false;
    }

    // =========================================================
    // 2. [DG 씬 체크포인트 YES 시점] DGCheckpointPopup이 호출
    // returns: 엔딩으로 직행하면 true, 일반 결과창 출력이면 false
    // =========================================================
    public bool CheckDGCheckpointEnd()
    {
        if (CurrentDay >= 3)
        {
            TriggerFinalEnding();
            return true;
        }
        return false;
    }

    // =========================================================
    // 3. [최종 엔딩 분기] Day 3 완료 시점 (쪽지 보유량에 따라 분기)
    // =========================================================
    private void TriggerFinalEnding()
    {
        int notes = CollectedNoteCount;

        if (notes >= RequiredNoteCount)
            PlayEnding(EndingType.Ending2_AllNotes);          // 쪽지 4개 완성
        else if (HasExploredDG || notes > 0)
            PlayEnding(EndingType.Ending6_IncompleteNotes);   // DG 탐색 or 쪽지 일부
        else
            PlayEnding(EndingType.Ending1_PureVNOnly);        // VN만 진행
    }

    private EndingType GetMaxAffectionEnding()
    {
        bool notes = HasAllNotes, ship = HasShipKit;
        if (notes && ship) return EndingType.Ending11_AffectionAll;
        if (ship) return EndingType.Ending10_AffectionShip;
        if (notes) return EndingType.Ending9_AffectionNotes;
        return EndingType.Ending5_GoodAffection;
    }

    // =========================================================
    // 3-1. [배 수리] 해변의 배를 고치기로 했을 때 ShipRepairPrompt가 호출
    // =========================================================
    public void TriggerShipRepairEnding()
    {
        if (IsMaxAffection)
            PlayEnding(HasAllNotes ? EndingType.Ending11_AffectionAll : EndingType.Ending10_AffectionShip);
        else
            PlayEnding(HasAllNotes ? EndingType.Ending8_UnpeacefulSerenity : EndingType.Ending7_EternalVoyage);
    }

    // =========================================================
    // 4. [타임오버] GameTimer가 호출
    // presentationDelay: 타임오버 연출을 보여줄 시간(초). 그동안 엔딩 씬을 미리 비동기 로딩한다.
    // =========================================================
    public void TriggerTimeOverEnding(float presentationDelay = 0f)
    {
        PlayEnding(EndingType.Ending3_TimeOver, presentationDelay);
    }

    private void PlayEnding(EndingType ending, float delay = 0f)
    {
        if (isLoadingEnding) return;
        isLoadingEnding = true;

        CurrentEnding = ending;
        // 저장 기록은 지우지 않음: 이전 날부터 다시 해서 다른 엔딩을 볼 수 있게
        EndingRecords.MarkSeen(ending); // 갤러리에 등록
        Debug.Log($"[EndingManager] 엔딩 판정: {CurrentEnding} -> '{endingSceneName}' 씬으로 이동");
        StartCoroutine(CoLoadEndingScene(delay));
    }

    private IEnumerator CoLoadEndingScene(float delay)
    {
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(endingSceneName);
        asyncLoad.allowSceneActivation = false; // 연출이 끝날 때까지 전환 보류

        // 일시정지(timeScale=0) 상태에서도 흐르도록 실시간 기준 대기
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

        while (asyncLoad.progress < 0.9f) yield return null;

        asyncLoad.allowSceneActivation = true;
        while (!asyncLoad.isDone) yield return null;

        isLoadingEnding = false;
    }

    /// <summary>
    /// 새 회차 시작을 위해 엔딩 판정/탐색 기록 초기화 (GameSession.ResetAll에서 호출)
    /// </summary>
    /// <summary>이어하기: 저장된 DG 탐색 기록 복원</summary>
    public void RestoreExploredDG(bool explored) => HasExploredDG = explored;

    public void ResetEndingData()
    {
        CurrentEnding = EndingType.None;
        HasExploredDG = false;
        isLoadingEnding = false;
    }
}
