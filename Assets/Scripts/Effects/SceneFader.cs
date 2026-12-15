using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using DG.Tweening;

public class SceneFader : MonoBehaviour
{
    public static SceneFader Instance;

    // 직전 씬 이름을 전역으로 저장
    public static string previousSceneName = "";

    [Header("페이드 설정")]
    public Image fadeImage;
    [Tooltip("페이드 아웃/인 각각 걸리는 시간 (0.2 ~ 0.3초 권장)")]
    public float fadeDuration = 0.25f;

    private bool skipNextFadeIn = false;
    private bool isTransitioning = false;

    private void Awake()
    {
        if (Instance != null)
        {
            // ★ 중복 Canvas가 파괴되기 전 1프레임 화면을 가리며 깜빡이는 현상 방지
            if (fadeImage != null) fadeImage.gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Ending 씬이거나, VN -> DG-Room 이동(종이 찢기 연출)인 경우
        if (scene.name == "Ending" || skipNextFadeIn)
        {
            skipNextFadeIn = false;
            isTransitioning = false;
            if (fadeImage != null)
            {
                fadeImage.DOKill();
                fadeImage.gameObject.SetActive(false);
            }
            return;
        }

        // 그 외 모든 씬 로드 시 1프레임 초기화 대기 후 부드럽게 페이드 인
        if (fadeImage != null)
        {
            StartCoroutine(CoFadeInAfterLoad());
        }
        else
        {
            isTransitioning = false;
        }
    }

    private IEnumerator CoFadeInAfterLoad()
    {
        fadeImage.DOKill();
        fadeImage.gameObject.SetActive(true);
        fadeImage.color = new Color(0, 0, 0, 1);

        // ★ 핵심: 새 방의 조명/카메라/오브젝트 초기화 렉이 끝날 때까지 1프레임 대기 (끊김 방지)
        yield return null;

        fadeImage.DOFade(0f, fadeDuration)
            .SetEase(Ease.InQuad)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                fadeImage.gameObject.SetActive(false);
                isTransitioning = false;
            });
    }

    public void ChangeScene(string sceneName)
    {
        if (isTransitioning) return;

        previousSceneName = SceneManager.GetActiveScene().name;

        // 직전 씬이 "VN"이고 이동 목표가 "DG-Room"일 때만 SceneFader 제외
        if (previousSceneName == "VN" && sceneName == "DG-Room")
        {
            skipNextFadeIn = true;
            if (fadeImage != null)
            {
                fadeImage.DOKill();
                fadeImage.gameObject.SetActive(false);
            }
            SceneManager.LoadScene(sceneName);
            return;
        }

        // Ending 씬 이동 시 제외
        if (sceneName == "Ending")
        {
            if (fadeImage != null)
            {
                fadeImage.DOKill();
                fadeImage.gameObject.SetActive(false);
            }
            SceneManager.LoadScene(sceneName);
            return;
        }

        // 일반 씬 전환 (DG-Room <-> 다른 DG 씬 포함)
        if (fadeImage != null)
        {
            StartCoroutine(CoFadeOutAndLoad(sceneName));
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    private IEnumerator CoFadeOutAndLoad(string sceneName)
    {
        isTransitioning = true;

        fadeImage.DOKill();
        fadeImage.gameObject.SetActive(true);
        fadeImage.color = new Color(0, 0, 0, 0);

        // 1. 빠르게 화면 암전
        yield return fadeImage.DOFade(1f, fadeDuration)
            .SetEase(Ease.OutQuad)
            .SetUpdate(true)
            .WaitForCompletion();

        // 2. 비동기 로드로 화면 멈춤 없이 씬 전환
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
        while (!asyncLoad.isDone)
        {
            yield return null;
        }
    }
}