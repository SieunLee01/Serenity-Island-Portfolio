/// <summary>
/// 게임에서 사용하는 PlayerPrefs 키 모음. 문자열 오타로 저장/삭제가 어긋나지 않도록 한 곳에서 관리한다.
/// </summary>
public static class PlayerPrefsKeys
{
    // 회차 진행 기록 (타이틀 복귀 시 GameSession.ResetAll()에서 삭제)
    public const string PlayerName = "PlayerName";
    public const string HasSetPlayerName = "HasSetPlayerName";
    public const string HasSeenDGTutorial = "HasSeenDGTutorial_Panel_v1";

    // 설정값 (회차와 무관하게 유지)
    public const string BgmVolume = "BGMVolume";
    public const string SfxVolume = "SFXVolume";
    public const string MasterVolume = "MasterVolume"; // 설정창 "사운드" 슬라이더 (전체 소리)
}
