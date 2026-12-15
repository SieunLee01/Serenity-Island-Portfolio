using System;
using UnityEngine;
using DG.Tweening;

public class UIHandSlideAnimation : MonoBehaviour
{
    [Header("위치 설정")]
    [SerializeField] private RectTransform handRectTransform;

    [Tooltip("손이 시작/퇴장할 위쪽 Y 오프셋 (예: 500이면 시작/퇴장 시 화면 위로 이동)")]
    [SerializeField] private float startYOffset = 500f;

    [Header("애니메이션 설정")]
    [SerializeField] private float duration = 0.6f;
    [SerializeField] private Ease slideInEase = Ease.OutCubic; // 등장 시 (부드럽게 감속)
    [SerializeField] private Ease slideOutEase = Ease.InCubic; // 퇴장 시 (가속하며 위로 올라감)

    private Vector2 targetAnchoredPosition;

    private void Awake()
    {
        if (handRectTransform == null)
            handRectTransform = GetComponent<RectTransform>();

        // 원래 배치해둔 최종 위치 기억
        targetAnchoredPosition = handRectTransform.anchoredPosition;
    }

    private void OnEnable()
    {
        // 1. 활성화 시 화면 위쪽 시작 위치로 즉시 이동 후 아래로 스르륵 등장
        handRectTransform.DOKill();
        handRectTransform.anchoredPosition = targetAnchoredPosition + new Vector2(0, startYOffset);

        handRectTransform.DOAnchorPos(targetAnchoredPosition, duration)
            .SetEase(slideInEase)
            .SetUpdate(true);
    }

    /// <summary>
    /// 팝업이 닫힐 때 손이 다시 위로 스르륵 올라가는 퇴장 애니메이션
    /// </summary>
    public void CloseHand(Action onComplete = null)
    {
        if (handRectTransform == null)
            handRectTransform = GetComponent<RectTransform>();

        handRectTransform.DOKill();

        // 화면 위쪽 오프셋 위치로 이동
        Vector2 exitPosition = targetAnchoredPosition + new Vector2(0, startYOffset);

        handRectTransform.DOAnchorPos(exitPosition, duration)
            .SetEase(slideOutEase)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                onComplete?.Invoke();
            });
    }

    private void OnDisable()
    {
        handRectTransform.DOKill();
    }
}