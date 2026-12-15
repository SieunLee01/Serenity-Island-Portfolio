using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class SparkleRandomSpawner : MonoBehaviour
{
    [Header("프리팹 및 영역")]
    [Tooltip("순수 UI Image 프리팹 (이 스크립트가 붙어있지 않아야 함)")]
    [SerializeField] private Image sparklePrefab;
    [SerializeField] private RectTransform spawnArea;

    [Header("생성 제어")]
    [Tooltip("생성 간격 (초 단위, 예: 0.5초마다 하나씩)")]
    [SerializeField] private float spawnInterval = 0.5f;
    [Tooltip("화면에 동시에 존재할 수 있는 최대 반짝이 개수")]
    [SerializeField] private int maxSparkleCount = 8;

    private float timer;
    private int currentCount = 0;

    private void Update()
    {
        // 현재 생성된 반짝이가 최대 개수 이상이면 생성 중단
        if (currentCount >= maxSparkleCount) return;

        timer += Time.deltaTime;
        if (timer >= spawnInterval)
        {
            timer = 0f;
            SpawnSparkle();
        }
    }

    private void SpawnSparkle()
    {
        if (sparklePrefab == null || spawnArea == null) return;

        // 1. 영역 내 랜덤 위치 계산
        Vector2 randomPos = new Vector2(
            Random.Range(-spawnArea.rect.width / 2f, spawnArea.rect.width / 2f),
            Random.Range(-spawnArea.rect.height / 2f, spawnArea.rect.height / 2f)
        );

        // 2. 반짝이 생성
        Image sparkle = Instantiate(sparklePrefab, spawnArea);
        sparkle.rectTransform.anchoredPosition = randomPos;
        sparkle.transform.localScale = Vector3.zero;
        currentCount++;

        // 3. DOTween 연출 후 자동 삭제 및 개수 차감
        Sequence seq = DOTween.Sequence();
        seq.Append(sparkle.transform.DOScale(1f, 0.4f).SetEase(Ease.OutBack))
           .Append(sparkle.transform.DOScale(0f, 0.4f).SetEase(Ease.InBack))
           .OnComplete(() =>
           {
               currentCount--;
               Destroy(sparkle.gameObject);
           });
    }
}