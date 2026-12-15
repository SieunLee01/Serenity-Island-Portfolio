using UnityEngine;

public class EndingPanelSound : MonoBehaviour
{
    [Header("이 패널이 열릴 때 재생할 게임오버/엔딩 사운드")]
    [SerializeField] private AudioClip endingSoundClip;

    [Tooltip("배경음악처럼 반복 재생할지 여부 (1회만 울리는 징글이면 체크 해제)")]
    [SerializeField] private bool loopSound = false;

    [Tooltip("패널이 켜질 때 기존 BGM을 끌지 여부")]
    [SerializeField] private bool stopCurrentBgm = true;

    private void OnEnable()
    {
        if (SoundManager.Instance == null) return;

        // 심장박동 반복 효과음 즉시 정지
        SoundManager.Instance.StopLoopSFX();

        // 기존 BGM 정지
        if (stopCurrentBgm)
        {
            SoundManager.Instance.StopBGM(false);
        }

        // 패널에 할당된 게임오버 사운드 재생
        if (endingSoundClip != null)
        {
            if (loopSound)
                SoundManager.Instance.PlayBGM(endingSoundClip, false);
            else
                SoundManager.Instance.PlaySFX(endingSoundClip);
        }
    }
}