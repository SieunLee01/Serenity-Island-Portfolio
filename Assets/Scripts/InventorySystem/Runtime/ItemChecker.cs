using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 씬에 배치된 획득 아이템의 "있음/없음" 상태를 관리한다.
/// 획득한 아이템은 삭제하지 않고 꺼 둔다(SetActive false). 인벤토리에서 버리면
/// Respawn(itemId)으로 원래 자리에 다시 켜진다. 다른 씬에 있다면 그 씬에 들어갈 때 다시 나타난다.
/// </summary>
public class ItemChecker : MonoBehaviour
{
    public string itemId; // 인스펙터에서 설정

    [Header("2회 바운스(띠용) 획득 연출 설정")]
    [SerializeField] private float firstPopMultiplier = 1.35f;  // 1차로 커지는 배율
    [SerializeField] private float dipMultiplier = 0.85f;       // 중간에 살짝 작아지는 배율
    [SerializeField] private float secondPopMultiplier = 1.25f; // 2차로 다시 커지는 배율
    [SerializeField] private float bounceStepDuration = 0.1f;   // 1~3단계 각 구간 시간 (초)
    [SerializeField] private float finalShrinkDuration = 0.18f; // 마지막에 0으로 사라지는 시간 (초)

    // 현재 열려 있는 씬의 아이템들 (꺼진 것 포함) — 버린 아이템을 다시 켜기 위해 기억
    private static readonly List<ItemChecker> loaded = new List<ItemChecker>();

    private bool isCollecting = false;
    private Vector3 homePosition;
    private Quaternion homeRotation;
    private Vector3 homeScale;

    private void Awake()
    {
        homePosition = transform.position;
        homeRotation = transform.rotation;
        homeScale = transform.localScale;
        loaded.Add(this);
    }

    private void OnDestroy() => loaded.Remove(this);

    private void Start()
    {
        if (InventorySystem.Instance != null && InventorySystem.Instance.collectedItemIds.Contains(itemId))
        {
            gameObject.SetActive(false); // 이미 획득함 → 숨김 (버리면 다시 나타남)
        }
    }

    /// <summary>획득 처리 완료: 원래 모습으로 되돌린 뒤 숨김</summary>
    public void HideAsCollected()
    {
        isCollecting = false;
        transform.SetPositionAndRotation(homePosition, homeRotation);
        transform.localScale = homeScale;
        foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = true;
        foreach (var c in GetComponentsInChildren<Collider2D>(true)) c.enabled = true;
        gameObject.SetActive(false);
    }

    /// <summary>버린 아이템: 지금 열려 있는 씬에 있으면 원래 자리에 다시 나타나게 함</summary>
    public static void Respawn(string id)
    {
        foreach (var checker in loaded)
        {
            if (checker == null || checker.itemId != id || checker.gameObject.activeSelf) continue;
            checker.transform.SetPositionAndRotation(checker.homePosition, checker.homeRotation);
            checker.transform.localScale = checker.homeScale;
            checker.gameObject.SetActive(true);
        }
    }

    public void CollectAndDestroy()
    {
        if (isCollecting) return;
        isCollecting = true;

        if (TryGetComponent<Collider>(out var col3D)) col3D.enabled = false;
        if (TryGetComponent<Collider2D>(out var col2D)) col2D.enabled = false;

        StartCoroutine(CoAcquireAndDestroy());
    }

    private IEnumerator CoAcquireAndDestroy()
    {
        Vector3 originalScale = transform.localScale;
        Vector3 firstPopScale = originalScale * firstPopMultiplier;
        Vector3 dipScale = originalScale * dipMultiplier;
        Vector3 secondPopScale = originalScale * secondPopMultiplier;

        // 1. 첫 번째 커짐
        yield return ScaleTo(originalScale, firstPopScale, bounceStepDuration, easeOut: true);

        // 2. 살짝 작아짐 (반동)
        yield return ScaleTo(firstPopScale, dipScale, bounceStepDuration, easeOut: false);

        // 3. 두 번째 커짐
        yield return ScaleTo(dipScale, secondPopScale, bounceStepDuration, easeOut: true);

        // 4. 제자리에서 0으로 작아지며 사라짐
        yield return ScaleTo(secondPopScale, Vector3.zero, finalShrinkDuration, easeOut: false);

        HideAsCollected();
    }

    private IEnumerator ScaleTo(Vector3 fromScale, Vector3 toScale, float duration, bool easeOut)
    {
        float safeDuration = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        while (elapsed < safeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            float easedT = easeOut ? (1f - Mathf.Pow(1f - t, 2f)) : (t * t);
            transform.localScale = Vector3.Lerp(fromScale, toScale, easedT);
            yield return null;
        }

        transform.localScale = toScale;
    }
}
