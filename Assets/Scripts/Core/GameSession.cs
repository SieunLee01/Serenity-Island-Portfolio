using UnityEngine;

/// <summary>
/// 회차(플레이 세션) 단위 상태를 한 번에 초기화하는 진입점.
/// 각 매니저는 자기 데이터의 Reset만 책임지고, "무엇을 어떤 순서로 리셋하는가"는 여기서만 관리한다.
/// </summary>
public static class GameSession
{
    /// <summary>
    /// 타이틀로 돌아갈 때 호출: 진행도, 호감도, 인벤토리, 엔딩 기록, 회차용 PlayerPrefs, 타이머를 모두 초기화
    /// </summary>
    public static void ResetAll()
    {
        Time.timeScale = 1f;

        // 엔딩 패널 사운드(효과음 채널)가 타이틀까지 계속 재생되지 않도록 정지 (BGM은 타이틀 SceneBGM이 교체)
        if (SoundManager.Instance != null) SoundManager.Instance.StopAllSFX();

        if (StageManager.Instance != null) StageManager.Instance.ResetStageData();
        if (AffectionManager.Instance != null) AffectionManager.Instance.ResetAllAffection();
        if (InventorySystem.Instance != null) InventorySystem.Instance.ResetInventory();
        if (EndingManager.Instance != null) EndingManager.Instance.ResetEndingData();

        // 다음 회차에 이름 입력/DG 튜토리얼을 다시 보여주기 위해 회차 기록 삭제 (볼륨 설정은 유지)
        PlayerPrefs.DeleteKey(PlayerPrefsKeys.HasSeenDGTutorial);
        PlayerPrefs.DeleteKey(PlayerPrefsKeys.HasSetPlayerName);
        PlayerPrefs.DeleteKey(PlayerPrefsKeys.PlayerName);
        PlayerPrefs.Save();

        GameTimer.StopAndDestroyTimer();

        Debug.Log("[GameSession] 회차 데이터 전체 초기화 완료");
    }
}
