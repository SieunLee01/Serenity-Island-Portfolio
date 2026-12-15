using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 배 수리 도구를 가진 채 해변의 부서진 배(Ship-1)를 클릭하면 "이 배를 고칠까?"를 묻고,
/// 고치기를 고르면 엔딩(7/8, 호감도 최대면 10/11)으로 간다.
/// </summary>
public class ShipRepairPrompt : MonoBehaviour
{
    [Header("UI 연결")]
    [Tooltip("어두운 배경 + 질문 상자 (평소엔 꺼 둠)")]
    [SerializeField] private GameObject popupPanel;
    [SerializeField] private TextMeshProUGUI questionText;
    [SerializeField] private Button yesButton;
    [SerializeField] private Button noButton;

    [Header("설정")]
    [Tooltip("배 가구의 inspectKey")]
    [SerializeField] private string shipInspectKey = "Ship-1";
    [TextArea(2, 3)] [SerializeField] private string question = "이 배를 고칠까?";
    [Tooltip("가구 확대 후 질문이 뜨기까지 기다리는 시간 (초)")]
    [SerializeField] private float showDelay = 0.6f;
    [SerializeField] private float fadeDuration = 0.2f;

    private CanvasGroup group;
    private bool isOpen;

    private void Awake()
    {
        if (popupPanel != null)
        {
            if (!popupPanel.TryGetComponent(out group)) group = popupPanel.AddComponent<CanvasGroup>();
            popupPanel.SetActive(false);
        }
        if (yesButton != null) yesButton.onClick.AddListener(OnClickYes);
        if (noButton != null) noButton.onClick.AddListener(OnClickNo);
    }

    private void OnEnable()
    {
        FurnitureTarget.Clicked += OnFurnitureClicked;
        FurnitureTarget.ClickedWhileZoomed += OnShipClickedAgain;
    }

    private void OnDisable()
    {
        FurnitureTarget.Clicked -= OnFurnitureClicked;
        FurnitureTarget.ClickedWhileZoomed -= OnShipClickedAgain;
    }

    // 처음 클릭: 카메라가 배로 다가간 뒤 질문
    private void OnFurnitureClicked(FurnitureTarget target) => TryOpen(target, showDelay);

    // "아직은…"으로 닫은 뒤, 확대된 상태에서 배를 다시 클릭: 바로 질문
    private void OnShipClickedAgain(FurnitureTarget target) => TryOpen(target, 0f);

    private void TryOpen(FurnitureTarget target, float delay)
    {
        if (isOpen || target == null || target.inspectKey != shipInspectKey) return;
        if (InventorySystem.Instance == null || !InventorySystem.Instance.HasItem(CombineRecipes.ShipKitId)) return;
        if (ItemShowcase.IsBusy) return;

        isOpen = true;
        DOVirtual.DelayedCall(delay, Open, ignoreTimeScale: true).SetTarget(this);
    }

    private void Open()
    {
        if (popupPanel == null) return;
        GameTimer.PauseTimer();
        if (questionText != null) questionText.text = question;
        popupPanel.SetActive(true);
        if (group != null)
        {
            group.DOKill();
            group.alpha = 0f;
            group.interactable = true;
            group.blocksRaycasts = true;
            group.DOFade(1f, fadeDuration).SetUpdate(true);
        }
    }

    private void OnClickYes()
    {
        if (group != null) group.interactable = false;
        GameTimer.StopAndDestroyTimer(); // 엔딩 씬에서 타임오버가 나지 않도록
        if (EndingManager.Instance != null) EndingManager.Instance.TriggerShipRepairEnding();
    }

    private void OnClickNo()
    {
        GameTimer.ResumeTimer();
        isOpen = false;
        if (group == null) { popupPanel.SetActive(false); return; }
        group.DOKill();
        group.interactable = false;
        group.blocksRaycasts = false;
        group.DOFade(0f, fadeDuration).SetUpdate(true).OnComplete(() => popupPanel.SetActive(false));
    }

    private void OnDestroy()
    {
        DOTween.Kill(this);
        if (group != null) group.DOKill();
    }
}
