using System.Collections;
using UnityEngine;

public class PaperTearEffect : MonoBehaviour
{
    [Header("프레임 오브젝트 설정")]
    [Tooltip("F-12부터 F-1까지 인스펙터에 할당")]
    public GameObject[] frameObjects;

    [Header("연출 속도")]
    public float frameRate = 0.04f;

    private void Start()
    {
        string prevScene = SceneFader.previousSceneName;
        Debug.Log($"[PaperTearEffect] 감지된 직전 씬 이름: '{prevScene}'");

        if (prevScene == "VN")
        {
            StartCoroutine(CoPlayTearOpen());
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    private IEnumerator CoPlayTearOpen()
    {
        gameObject.SetActive(true);

        // ★ [수정] 배열 마지막 요소(F-12)부터 0번(F-1)까지 역순으로 재생하여 화면이 열리도록 변경
        for (int i = frameObjects.Length - 1; i >= 0; i--)
        {
            for (int j = 0; j < frameObjects.Length; j++)
            {
                if (frameObjects[j] != null)
                {
                    frameObjects[j].SetActive(j == i);
                }
            }

            yield return new WaitForSecondsRealtime(frameRate);
        }

        // 연출 완료 후 트랜지션 UI 완전히 비활성화
        gameObject.SetActive(false);
    }
}