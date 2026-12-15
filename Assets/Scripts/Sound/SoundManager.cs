using System.Collections;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    [Header("Audio Source 연결")]
    [SerializeField] private AudioSource bgmSource;     // BGM 전용 (Loop 체크)
    [SerializeField] private AudioSource sfxSource;     // 단발성 효과음 전용 (PlayOneShot)
    [SerializeField] private AudioSource loopSfxSource; // 반복 효과음 전용 (heart-beat 등)

    [Header("공용 효과음 (인스펙터에서 할당)")]
    public AudioClip buttonClickClip;
    public AudioClip itemGetClip;
    public AudioClip affectionUpClip;
    public AudioClip affectionDownClip;

    [Header("BGM 페이드 전환 시간 (초)")]
    [SerializeField] private float bgmFadeDuration = 0.6f;

    private float bgmVolume = 0.8f;
    private float sfxVolume = 1.0f;
    private Coroutine bgmFadeCoroutine;

    private const string BGM_VOL_KEY = PlayerPrefsKeys.BgmVolume;
    private const string SFX_VOL_KEY = PlayerPrefsKeys.SfxVolume;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadVolumeSettings();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void LoadVolumeSettings()
    {
        bgmVolume = PlayerPrefs.GetFloat(BGM_VOL_KEY, 0.8f);
        sfxVolume = PlayerPrefs.GetFloat(SFX_VOL_KEY, 1.0f);

        if (bgmSource != null) bgmSource.volume = bgmVolume;
        if (sfxSource != null) sfxSource.volume = sfxVolume;
        if (loopSfxSource != null) loopSfxSource.volume = sfxVolume;
    }

    // ★ BGM 재생 (같은 곡이 이미 재생 중이면 처음부터 다시 틀지 않고 유지)
    public void PlayBGM(AudioClip clip, bool fade = true)
    {
        if (bgmSource == null || clip == null) return;
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;

        if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);

        if (fade && bgmFadeDuration > 0f)
        {
            bgmFadeCoroutine = StartCoroutine(CoSwitchBGM(clip));
        }
        else
        {
            bgmSource.clip = clip;
            bgmSource.loop = true;
            bgmSource.volume = bgmVolume;
            bgmSource.Play();
        }
    }

    public void StopBGM(bool fade = true)
    {
        if (bgmSource == null || !bgmSource.isPlaying) return;

        if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);

        if (fade && bgmFadeDuration > 0f)
        {
            bgmFadeCoroutine = StartCoroutine(CoFadeOutBGM());
        }
        else
        {
            bgmSource.Stop();
            bgmSource.clip = null;
        }
    }

    private IEnumerator CoSwitchBGM(AudioClip nextClip)
    {
        float halfDuration = bgmFadeDuration * 0.5f;

        if (bgmSource.isPlaying)
        {
            float startVol = bgmSource.volume;
            float elapsed = 0f;
            while (elapsed < halfDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                bgmSource.volume = Mathf.Lerp(startVol, 0f, elapsed / halfDuration);
                yield return null;
            }
        }

        bgmSource.clip = nextClip;
        bgmSource.loop = true;
        bgmSource.volume = 0f;
        bgmSource.Play();

        float inElapsed = 0f;
        while (inElapsed < halfDuration)
        {
            inElapsed += Time.unscaledDeltaTime;
            bgmSource.volume = Mathf.Lerp(0f, bgmVolume, inElapsed / halfDuration);
            yield return null;
        }

        bgmSource.volume = bgmVolume;
        bgmFadeCoroutine = null;
    }

    private IEnumerator CoFadeOutBGM()
    {
        float startVol = bgmSource.volume;
        float elapsed = 0f;

        while (elapsed < bgmFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            bgmSource.volume = Mathf.Lerp(startVol, 0f, elapsed / bgmFadeDuration);
            yield return null;
        }

        bgmSource.Stop();
        bgmSource.clip = null;
        bgmSource.volume = bgmVolume;
        bgmFadeCoroutine = null;
    }

    // ★ 단발성 효과음 1회 재생 (dooropen, 버튼음 등)
    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    // ★ 반복 효과음 재생 (heart-beat 등)
    public void PlayLoopSFX(AudioClip clip, float volumeScale = 1f)
    {
        if (loopSfxSource == null || clip == null) return;
        if (loopSfxSource.clip == clip && loopSfxSource.isPlaying) return;

        loopSfxSource.clip = clip;
        loopSfxSource.loop = true;
        loopSfxSource.volume = sfxVolume * volumeScale;
        loopSfxSource.Play();
    }

    // ★ 반복 효과음 정지
    public void StopLoopSFX()
    {
        if (loopSfxSource == null) return;
        loopSfxSource.Stop();
        loopSfxSource.clip = null;
    }

    // ★ 재생 중인 효과음(단발 + 반복) 모두 즉시 정지 (엔딩 사운드가 타이틀까지 이어지는 것 방지)
    public void StopAllSFX()
    {
        if (sfxSource != null) sfxSource.Stop();
        StopLoopSFX();
    }

    // ★ 편의 함수
    public void PlayButtonClick() => PlaySFX(buttonClickClip);
    public void PlayItemGet() => PlaySFX(itemGetClip);
    public void PlayAffectionUp() => PlaySFX(affectionUpClip);
    public void PlayAffectionDown() => PlaySFX(affectionDownClip);

    // ★ 볼륨 설정
    public void SetBGMVolume(float value)
    {
        bgmVolume = Mathf.Clamp01(value);
        if (bgmSource != null) bgmSource.volume = bgmVolume;
        PlayerPrefs.SetFloat(BGM_VOL_KEY, bgmVolume);
    }

    public void SetSFXVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        if (sfxSource != null) sfxSource.volume = sfxVolume;
        if (loopSfxSource != null) loopSfxSource.volume = sfxVolume;
        PlayerPrefs.SetFloat(SFX_VOL_KEY, sfxVolume);
    }

    public float GetBGMVolume() => bgmVolume;
    public float GetSFXVolume() => sfxVolume;
}