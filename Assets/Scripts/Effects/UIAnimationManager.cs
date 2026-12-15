using System;
using UnityEngine;
using DG.Tweening;

public class UIAnimationManager : MonoBehaviour
{
    [Header("실제 크기가 줄어들 가운데 팝업 이미지")]
    [SerializeField] private RectTransform popupTarget;

    [Header("켜지는 시간 (초)")]
    [SerializeField] private float duration = 0.4f;

    [Header("애니메이션 효과 종류")]
    [SerializeField] private Ease openEase = Ease.OutQuad;
    [SerializeField] private Ease closeEase = Ease.InCubic;

    private Vector3 originalScale;

    private void Awake()
    {
        if (popupTarget == null) popupTarget = GetComponent<RectTransform>();
        originalScale = popupTarget.localScale == Vector3.zero ? Vector3.one : popupTarget.localScale;
    }

    private void OnEnable()
    {
        popupTarget.DOKill();
        popupTarget.localScale = Vector3.zero;
        popupTarget.DOScale(originalScale, duration)
            .SetEase(openEase)
            .SetUpdate(true);
    }

    /// <summary>
    /// [추가] 유니티 버튼 OnClick() 이벤트 직접 연결용 (매개변수 없음)
    /// </summary>
    public void ClosePopup()
    {
        ClosePopup(null);
    }

    /// <summary>
    /// 스크립트에서 콜백과 함께 호출하는 용도
    /// </summary>
    public void ClosePopup(Action onComplete)
    {
        if (popupTarget == null) popupTarget = GetComponent<RectTransform>();

        UIHandSlideAnimation handAnim = GetComponentInChildren<UIHandSlideAnimation>();
        if (handAnim != null)
        {
            handAnim.CloseHand();
        }

        popupTarget.DOKill();
        popupTarget.DOScale(Vector3.zero, duration)
            .SetEase(closeEase)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                gameObject.SetActive(false);
                onComplete?.Invoke();
            });
    }
}