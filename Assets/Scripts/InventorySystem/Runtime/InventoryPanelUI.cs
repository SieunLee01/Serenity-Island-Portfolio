using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class InventoryPanelUI : MonoBehaviour
{
    public static InventoryPanelUI Instance;

    [Header("슬롯 상태 스프라이트")]
    [Tooltip("미수집 상태 이미지 (물음표 등)")]
    public Sprite disabledSprite;
    [Tooltip("수집 완료 기본 상태 이미지")]
    public Sprite defaultSprite;
    [Tooltip("수집 완료 후 현재 선택된 상태 이미지")]
    public Sprite selectedSprite;

    [Header("인벤 슬롯 UI")]
    [Tooltip("9개 슬롯의 Button 컴포넌트들")]
    public Button[] slotButtons;
    [Tooltip("9개 슬롯의 프레임/배경 Image 컴포넌트들 (slotButtons의 Image와 같다면 비워두셔도 됩니다)")]
    public Image[] slotFrameImages;
    [Tooltip("9개 슬롯 내부의 아이템 아이콘 Image들")]
    public Image[] Icons;
    [Tooltip("9개 슬롯의 아이템 이름 텍스트들")]
    public TextMeshProUGUI[] slotNameTexts;

    [Header("우측 상세 정보 UI 연동")]
    public Image detailDisplayImage;
    public TextMeshProUGUI detailNameText;
    public TextMeshProUGUI detailText;

    [Header("수집 현황 (설명 아래)")]
    [Tooltip("합치기 재료를 골랐을 때 '쪽지 2 / 4'처럼 모은 개수를 보여줄 글자")]
    public TextMeshProUGUI progressText;
    [Tooltip("{0} 재료 이름, {1} 가진 개수, {2} 필요한 개수")]
    public string progressFormat = "{0}  {1} / {2}";
    [Tooltip("다 모았을 때 문구. {0} 재료 이름")]
    public string progressReadyFormat = "{0} 다 모았어!";

    [Header("아이템 버리기")]
    [Tooltip("휴지통 버튼 (아이템을 선택했을 때만 보임)")]
    public Button discardButton;
    [Tooltip("\"버릴까?\" 확인창 (평소엔 꺼 둠)")]
    public GameObject discardConfirmPanel;
    public TextMeshProUGUI discardConfirmText;
    public Button discardYesButton;
    public Button discardNoButton;
    [Tooltip("{0} 자리에 아이템 이름이 들어갑니다")]
    [TextArea(2, 3)] public string discardConfirmFormat = "{0}\n버릴까?";

    [Header("버리기 연출")]
    [Tooltip("확인창의 어두운 배경이 덮을 영역 (비우면 Tablet-Panel 자동 탐색)")]
    public RectTransform discardDimArea;
    [Tooltip("버릴 때 아래로 내려갔다 올라오는 아이템 사진 (비우면 아이템 이름 텍스트의 부모 = Item-Photo)")]
    public RectTransform discardPhoto;
    [Tooltip("사진이 내려가는 거리")]
    public float photoDropDistance = 260f;
    [Tooltip("내려가는 시간 / 다시 올라오는 시간")]
    public float photoDropDuration = 0.35f;
    public float photoRiseDuration = 0.35f;
    [Tooltip("확인창 어두운 배경이 나타나고 사라지는 시간")]
    public float dimFadeDuration = 0.15f;

    [Header("아이템 합치기")]
    [Tooltip("메모탭의 합치기 버튼")]
    public Button combineButton;
    [Tooltip("합치기 중에 보이는 화면 (어두운 배경 + \"어떤걸 합칠까?\" + 합치기/취소 버튼)")]
    public GameObject combineOverlay;
    public TextMeshProUGUI combinePromptText;
    public Button combineConfirmButton;
    public Button combineCancelButton;
    [Tooltip("결과 문구 창 (합치기 성공 / 합칠 수 없음)")]
    public GameObject combineResultPanel;
    public TextMeshProUGUI combineResultText;
    public Button combineResultOkButton;
    [Tooltip("9개 슬롯을 담은 부모 (합치기 중 어두운 배경 위로 올라옴)")]
    public RectTransform slotsRoot;
    [Tooltip("슬롯 테두리 이미지 (9-slice)")]
    public Sprite combineOutlineSprite;
    public Color outlineIdleColor = new Color(0.24f, 0.19f, 0.15f, 0.95f);
    public Color outlineSelectedColor = new Color(1f, 0.86f, 0.18f, 1f);
    [Tooltip("테두리가 슬롯 밖으로 나오는 정도")]
    public float outlinePadding = 7f;
    public int maxCombineSelect = 4;
    [Tooltip("합치기 결과 아이템들 (CombineRecipes의 결과 id와 같은 itemId)")]
    public ItemData[] combineResultItems;
    [TextArea(2, 3)] public string combinePrompt = "어떤걸 합칠까?";
    [TextArea(2, 3)] public string combineFailMessage = "이건 합칠 수\n없을 것 같아...";
    [Tooltip("{0} 자리에 만들어진 아이템 이름")]
    [TextArea(2, 3)] public string combineSuccessFormat = "{0}\n완성!";

    private int selectedIndex = -1; // 현재 선택된 슬롯 (-1: 선택 없음)
    private bool isDiscarding;      // 사진 연출 중 (슬롯 클릭 잠금)
    private Vector2 photoHomePos;
    private CanvasGroup photoGroup, detailTextGroup, confirmGroup;

    private bool isCombining;                                  // 합치기 모드
    private bool combineSucceeded;                             // 결과창 닫을 때 모드 종료 여부
    private readonly List<int> combineSelection = new List<int>();
    private Image[] slotOutlines;
    private Canvas slotsCanvas;
    private CanvasGroup combineGroup, combineResultGroup;

    private void Awake()
    {
        Instance = this;

        if (discardButton != null) discardButton.onClick.AddListener(OnClickDiscard);
        if (discardYesButton != null) discardYesButton.onClick.AddListener(OnConfirmDiscard);
        if (discardNoButton != null) discardNoButton.onClick.AddListener(CloseDiscardConfirm);

        // 확인창 어두운 배경이 타블렛 패널 전체를 덮도록 옮김 (팝업 상자 위치는 그대로)
        if (discardConfirmPanel != null) MoveToDimArea(discardConfirmPanel);

        SetupCombine();

        // 위치를 어디로 옮겨도 다른 UI(설명 글 등)에 가려 클릭이 막히지 않도록 맨 위로 올림
        // (확인창은 휴지통보다 한 단계 더 위)
        if (discardButton != null) BringToFront(discardButton.gameObject, 1);
        if (discardConfirmPanel != null)
        {
            BringToFront(discardConfirmPanel, 2);
            confirmGroup = GetOrAdd<CanvasGroup>(discardConfirmPanel);
        }

        if (discardPhoto == null) discardPhoto = FindPhoto();
        if (discardPhoto != null)
        {
            photoHomePos = discardPhoto.anchoredPosition;
            photoGroup = GetOrAdd<CanvasGroup>(discardPhoto.gameObject);
        }
        SetupDescriptionScroll();
        // 버리기 연출 때 설명 글과 스크롤바가 함께 사라지도록 스크롤 영역 전체에 CanvasGroup
        if (descScroll != null) detailTextGroup = GetOrAdd<CanvasGroup>(descScroll.gameObject);
        else if (detailText != null) detailTextGroup = GetOrAdd<CanvasGroup>(detailText.gameObject);

        CloseDiscardConfirmImmediate();
    }

    // =========================================================
    // 설명 글 스크롤 (긴 쪽지 내용을 아래까지 읽을 수 있게)
    // =========================================================

    [Header("설명 글 스크롤")]
    [Tooltip("설명 글이 칸보다 길면 스크롤바가 나타납니다")]
    public bool scrollableDescription = true;
    public float scrollbarWidth = 8f;
    public Color scrollbarTrackColor = new Color(0.48f, 0.38f, 0.31f, 0.18f);
    public Color scrollbarHandleColor = new Color(0.48f, 0.29f, 0.18f, 0.85f);
    [Tooltip("마우스 휠 한 칸에 움직이는 양")]
    public float scrollSensitivity = 25f;

    private ScrollRect descScroll;

    /// <summary>
    /// 설명 글(detailText) 자리에 ScrollRect를 만들고 글을 그 안으로 옮긴다.
    /// 씬은 건드리지 않고 실행 시 만든다. 글이 짧으면 스크롤바는 숨겨진다.
    /// </summary>
    private void SetupDescriptionScroll()
    {
        if (!scrollableDescription || detailText == null || descScroll != null) return;

        var textRT = detailText.rectTransform;
        var parent = textRT.parent;
        int layer = detailText.gameObject.layer;

        // 1) 스크롤 영역: 설명 글이 있던 자리 그대로
        var root = NewUI("Description-Scroll", parent, layer);
        root.anchorMin = textRT.anchorMin; root.anchorMax = textRT.anchorMax;
        root.pivot = textRT.pivot;
        // 글의 위/아래 여백(Margin)만큼 영역을 줄임 → 글이 시작하는 줄 위로는 보이지 않게
        var margin = detailText.margin;
        root.anchoredPosition = textRT.anchoredPosition + new Vector2(0f, -margin.y * (1f - textRT.pivot.y) + margin.w * textRT.pivot.y);
        root.sizeDelta = textRT.sizeDelta - new Vector2(0f, margin.y + margin.w);
        detailText.margin = new Vector4(margin.x, 0f, margin.z, 0f);
        root.SetSiblingIndex(textRT.GetSiblingIndex());
        var hit = root.gameObject.AddComponent<Image>(); // 휠/드래그를 받기 위한 투명 영역
        hit.color = new Color(0, 0, 0, 0);

        // 2) 보이는 창 (밖으로 나간 글은 잘림)
        var viewport = NewUI("Viewport", root, layer);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();

        // 3) 글: 위쪽에 붙이고 길이만큼 늘어나게
        textRT.SetParent(viewport, false);
        textRT.anchorMin = new Vector2(0f, 1f); textRT.anchorMax = new Vector2(1f, 1f);
        textRT.pivot = new Vector2(0.5f, 1f);
        textRT.anchoredPosition = Vector2.zero;
        textRT.sizeDelta = new Vector2(0f, root.sizeDelta.y);
        detailText.textWrappingMode = TextWrappingModes.Normal;
        detailText.overflowMode = TextOverflowModes.Overflow;
        var fitter = detailText.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 4) 스크롤바 (오른쪽 세로)
        var bar = NewUI("Scrollbar", root, layer);
        bar.anchorMin = new Vector2(1f, 0f); bar.anchorMax = new Vector2(1f, 1f);
        bar.pivot = new Vector2(1f, 0.5f);
        bar.sizeDelta = new Vector2(scrollbarWidth, 0f);
        bar.anchoredPosition = Vector2.zero;
        var track = bar.gameObject.AddComponent<Image>();
        track.color = scrollbarTrackColor;
        var area = NewUI("Sliding Area", bar, layer);
        Stretch(area);
        var handle = NewUI("Handle", area, layer);
        Stretch(handle);
        var handleImg = handle.gameObject.AddComponent<Image>();
        handleImg.color = scrollbarHandleColor;
        var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = handleImg;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.transition = Selectable.Transition.None;
        var nav = scrollbar.navigation; nav.mode = Navigation.Mode.None; scrollbar.navigation = nav;

        // 5) ScrollRect 연결
        descScroll = root.gameObject.AddComponent<ScrollRect>();
        descScroll.viewport = viewport;
        descScroll.content = textRT;
        descScroll.horizontal = false;
        descScroll.vertical = true;
        descScroll.movementType = ScrollRect.MovementType.Clamped;
        descScroll.scrollSensitivity = scrollSensitivity;
        descScroll.verticalScrollbar = scrollbar;
        descScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
        descScroll.verticalScrollbarSpacing = 6f;
    }

    /// <summary>새 글을 넣은 뒤: 길이를 다시 계산하고 맨 위로</summary>
    private void ResetDescriptionScroll()
    {
        if (descScroll == null) return;
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(detailText.rectTransform);
        descScroll.verticalNormalizedPosition = 1f;
        descScroll.velocity = Vector2.zero;
    }

    private static RectTransform NewUI(string name, Transform parent, int layer)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    /// <summary>
    /// 사진 자동 탐색: 아이템 이름과 설명 글을 함께 담고 있는 가장 가까운 부모 (예: Item-Info/BG).
    /// 설명 글이 없으면 이름 텍스트의 부모.
    /// </summary>
    private RectTransform FindPhoto()
    {
        if (detailNameText == null) return null;
        Transform nameT = detailNameText.transform;
        if (detailText == null) return nameT.parent as RectTransform;

        for (var t = nameT.parent; t != null; t = t.parent)
        {
            if (detailText.transform.IsChildOf(t)) return t as RectTransform;
        }
        return nameT.parent as RectTransform;
    }

    // 주의: 유니티 오브젝트는 ?? 로 null 검사가 안 됨 → TryGetComponent 사용
    private static T GetOrAdd<T>(GameObject go) where T : Component
    {
        if (!go.TryGetComponent<T>(out var c)) c = go.AddComponent<T>();
        return c;
    }

    private void MoveToDimArea(GameObject go)
    {
        if (discardDimArea == null)
        {
            for (var t = go.transform.parent; t != null; t = t.parent)
            {
                if (t.name == "Tablet-Panel") { discardDimArea = t as RectTransform; break; }
            }
        }
        if (discardDimArea == null || go.transform.parent == discardDimArea) return;

        var panel = (RectTransform)go.transform;

        // 자식(팝업 상자 등)의 화면 위치를 기억했다가 옮긴 뒤 되돌림
        var kids = new List<RectTransform>();
        var kidPos = new List<Vector3>();
        foreach (RectTransform k in panel) { kids.Add(k); kidPos.Add(k.position); }

        panel.SetParent(discardDimArea, false);
        panel.SetAsLastSibling();
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.offsetMin = panel.offsetMax = Vector2.zero;

        for (int i = 0; i < kids.Count; i++) kids[i].position = kidPos[i];
    }

    /// <summary>
    /// 오브젝트에 하위 Canvas를 달아 같은 화면의 다른 UI보다 위에 그려지고 클릭도 먼저 받게 한다.
    /// </summary>
    private static void BringToFront(GameObject go, int orderOffset)
    {
        var parentCanvas = go.transform.parent != null ? go.transform.parent.GetComponentInParent<Canvas>(true) : null;
        if (parentCanvas == null) return;

        // 주의: 유니티 오브젝트는 ?? 로 null 검사가 안 됨 → TryGetComponent 사용
        if (!go.TryGetComponent<Canvas>(out var canvas)) canvas = go.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingLayerID = parentCanvas.rootCanvas.sortingLayerID;
        canvas.sortingOrder = parentCanvas.rootCanvas.sortingOrder + orderOffset;
        if (go.GetComponent<GraphicRaycaster>() == null) go.AddComponent<GraphicRaycaster>();
    }

    private ItemData SelectedItem =>
        InventorySystem.Instance != null && selectedIndex >= 0 && selectedIndex < InventorySystem.Instance.acquiredItems.Count
            ? InventorySystem.Instance.acquiredItems[selectedIndex]
            : null;

    // 휴지통 버튼 → 확인창 열기 (어두운 배경 페이드 인)
    private void OnClickDiscard()
    {
        var item = SelectedItem;
        if (item == null || discardConfirmPanel == null || isDiscarding) return;

        if (discardConfirmText != null) discardConfirmText.text = string.Format(discardConfirmFormat, item.itemName);
        discardConfirmPanel.SetActive(true);
        if (confirmGroup != null)
        {
            confirmGroup.DOKill();
            confirmGroup.alpha = 0f;
            confirmGroup.interactable = true;
            confirmGroup.blocksRaycasts = true;
            confirmGroup.DOFade(1f, dimFadeDuration).SetUpdate(true);
        }
    }

    // 확인창 "버릴래" → 사진이 아래로 슥 내려가며 아이템 삭제 → 빈 사진이 다시 올라옴
    private void OnConfirmDiscard()
    {
        var item = SelectedItem;
        CloseDiscardConfirm();
        if (item == null || InventorySystem.Instance == null || isDiscarding) return;

        isDiscarding = true;
        if (discardButton != null) discardButton.gameObject.SetActive(false);

        void DoDiscard()
        {
            // 사진이 다 내려간 순간: 아이템과 정보 삭제
            selectedIndex = -1;
            ClearDetailWindow();
            InventorySystem.Instance.DiscardItem(item); // 내부에서 RefreshInventoryUI 호출
            RefreshInventoryUI();
        }

        if (discardPhoto == null)
        {
            DoDiscard();
            isDiscarding = false;
            return;
        }

        discardPhoto.DOKill();
        discardPhoto.anchoredPosition = photoHomePos;
        var seq = DOTween.Sequence().SetUpdate(true).SetTarget(discardPhoto);

        // 1. 내려가며 사라짐 (설명 글도 함께)
        seq.Append(discardPhoto.DOAnchorPosY(photoHomePos.y - photoDropDistance, photoDropDuration).SetEase(Ease.InCubic));
        if (photoGroup != null) seq.Join(photoGroup.DOFade(0f, photoDropDuration).SetEase(Ease.InQuad));
        if (detailTextGroup != null) seq.Join(detailTextGroup.DOFade(0f, photoDropDuration * 0.6f));

        // 2. 다 내려간 순간 삭제
        seq.AppendCallback(DoDiscard);

        // 3. 빈 사진이 다시 올라옴
        seq.Append(discardPhoto.DOAnchorPosY(photoHomePos.y, photoRiseDuration).SetEase(Ease.OutCubic));
        if (photoGroup != null) seq.Join(photoGroup.DOFade(1f, photoRiseDuration).SetEase(Ease.OutQuad));
        if (detailTextGroup != null) seq.Join(detailTextGroup.DOFade(1f, photoRiseDuration));

        seq.OnComplete(() => isDiscarding = false);
        seq.OnKill(ResetPhoto);
    }

    private void ResetPhoto()
    {
        isDiscarding = false;
        if (discardPhoto != null) discardPhoto.anchoredPosition = photoHomePos;
        if (photoGroup != null) photoGroup.alpha = 1f;
        if (detailTextGroup != null) detailTextGroup.alpha = 1f;
    }

    // 확인창 닫기 (어두운 배경 페이드 아웃)
    private void CloseDiscardConfirm()
    {
        if (discardConfirmPanel == null || !discardConfirmPanel.activeSelf) return;
        if (confirmGroup == null) { discardConfirmPanel.SetActive(false); return; }

        confirmGroup.DOKill();
        confirmGroup.interactable = false;
        confirmGroup.blocksRaycasts = false;
        confirmGroup.DOFade(0f, dimFadeDuration).SetUpdate(true)
            .OnComplete(() => discardConfirmPanel.SetActive(false));
    }

    private void CloseDiscardConfirmImmediate()
    {
        if (confirmGroup != null) confirmGroup.DOKill();
        if (discardConfirmPanel != null) discardConfirmPanel.SetActive(false);
    }

    private void UpdateDiscardButton()
    {
        // 합치기로 만든 아이템은 돌아갈 자리가 없어서 버릴 수 없음
        var item = SelectedItem;
        bool canDiscard = item != null && !isCombining && !CombineRecipes.IsResult(item.itemId);
        if (discardButton != null) discardButton.gameObject.SetActive(canDiscard);
        // 아이템을 선택했고, 합칠 아이템이 있을 때만 (2개 이상) 합치기 버튼 표시
        int count = InventorySystem.Instance != null ? InventorySystem.Instance.acquiredItems.Count : 0;
        if (combineButton != null) combineButton.gameObject.SetActive(item != null && !isCombining && count >= minItemsToCombine);
    }

    [Tooltip("인벤토리에 이 개수 이상 있을 때만 합치기 버튼이 보임")]
    public int minItemsToCombine = 2;

    // =========================================================
    // 아이템 합치기
    // =========================================================
    private void SetupCombine()
    {
        if (combineButton != null)
        {
            combineButton.onClick.AddListener(OnClickCombine);
            BringToFront(combineButton.gameObject, 1);
        }
        if (combineConfirmButton != null) combineConfirmButton.onClick.AddListener(OnConfirmCombine);
        if (combineCancelButton != null) combineCancelButton.onClick.AddListener(() => ExitCombineMode(false));
        if (combineResultOkButton != null) combineResultOkButton.onClick.AddListener(OnCloseCombineResult);

        // 어두운 배경은 타블렛 전체, 순서: 어두운 배경(+3) < 슬롯(+4) < 결과창(+5)
        if (combineOverlay != null)
        {
            MoveToDimArea(combineOverlay);
            BringToFront(combineOverlay, 3);
            combineGroup = GetOrAdd<CanvasGroup>(combineOverlay);
            combineOverlay.SetActive(false);
        }
        if (combineResultPanel != null)
        {
            MoveToDimArea(combineResultPanel);
            BringToFront(combineResultPanel, 5);
            combineResultGroup = GetOrAdd<CanvasGroup>(combineResultPanel);
            combineResultPanel.SetActive(false);
        }

        // 슬롯 묶음에 하위 Canvas를 달아 두고, 합치기 중에만 어두운 배경 위로 올림
        if (slotsRoot != null)
        {
            BringToFront(slotsRoot.gameObject, 4);
            slotsRoot.TryGetComponent(out slotsCanvas);
            if (slotsCanvas != null) slotsCanvas.overrideSorting = false;
        }

        // 슬롯마다 테두리 이미지 생성 (평소엔 꺼 둠)
        int n = slotButtons != null ? slotButtons.Length : 0;
        slotOutlines = new Image[n];
        for (int i = 0; i < n; i++)
        {
            if (slotButtons[i] == null) continue;
            var go = new GameObject("CombineOutline", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(slotButtons[i].transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-outlinePadding, -outlinePadding);
            rt.offsetMax = new Vector2(outlinePadding, outlinePadding);
            var img = go.GetComponent<Image>();
            img.sprite = combineOutlineSprite;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            go.SetActive(false);
            slotOutlines[i] = img;
        }
    }

    private void OnClickCombine()
    {
        if (isDiscarding || isCombining || InventorySystem.Instance == null) return;

        isCombining = true;
        combineSucceeded = false;
        combineSelection.Clear();
        CloseDiscardConfirmImmediate();

        // 보고 있던 상세 정보는 비움
        selectedIndex = -1;
        ClearDetailWindow();

        if (combinePromptText != null) combinePromptText.text = combinePrompt;
        if (slotsCanvas != null)
        {
            // 켤 때마다 순서를 다시 지정 (껐다 켜면 값이 부모 값으로 바뀌어 있을 수 있음)
            slotsCanvas.overrideSorting = true;
            slotsCanvas.sortingLayerID = slotsCanvas.rootCanvas.sortingLayerID;
            slotsCanvas.sortingOrder = slotsCanvas.rootCanvas.sortingOrder + 4;
        }
        FadeIn(combineOverlay, combineGroup);

        RefreshInventoryUI();
    }

    private void ToggleCombineSlot(int slotIndex)
    {
        if (combineSelection.Contains(slotIndex)) combineSelection.Remove(slotIndex);
        else if (combineSelection.Count < maxCombineSelect) combineSelection.Add(slotIndex);
        RefreshInventoryUI();
    }

    private void OnConfirmCombine()
    {
        if (!isCombining || InventorySystem.Instance == null || combineSelection.Count < 2) return;
        if (combineResultPanel != null && combineResultPanel.activeSelf) return;

        var items = new List<ItemData>();
        foreach (int i in combineSelection)
        {
            if (i >= 0 && i < InventorySystem.Instance.acquiredItems.Count) items.Add(InventorySystem.Instance.acquiredItems[i]);
        }

        var recipe = CombineRecipes.Find(items.ConvertAll(it => it != null ? it.itemId : ""));
        ItemData result = null;
        if (recipe != null && combineResultItems != null)
        {
            foreach (var r in combineResultItems)
            {
                if (r != null && r.itemId == recipe.outputId) { result = r; break; }
            }
            if (result == null) Debug.LogWarning($"[InventoryPanelUI] 합치기 결과 '{recipe.outputId}'의 ItemData가 combineResultItems에 없습니다.");
        }

        if (result == null)
        {
            combineSucceeded = false;
            combineSelection.Clear();
            RefreshInventoryUI();
            ShowCombineResult(combineFailMessage);
            return;
        }

        combineSucceeded = true;
        combineSelection.Clear();
        InventorySystem.Instance.CombineItems(items, result); // 내부에서 RefreshInventoryUI 호출
        if (SoundManager.Instance != null) SoundManager.Instance.PlayItemGet();
        ShowCombineResult(string.Format(combineSuccessFormat, result.itemName));
    }

    private void ShowCombineResult(string message)
    {
        if (combineResultPanel == null)
        {
            Debug.Log("[InventoryPanelUI] " + message.Replace("\n", " "));
            if (combineSucceeded) ExitCombineMode(true);
            return;
        }
        if (combineResultText != null) combineResultText.text = message;
        FadeIn(combineResultPanel, combineResultGroup);
        KeepResultAboveSlots();
    }

    /// <summary>
    /// 결과창을 슬롯보다 확실히 위에 그림.
    /// (슬롯 Canvas의 overrideSorting을 껐다 켜면 유니티가 순서 값을 부모 값으로 바꿔 두는 경우가 있어,
    ///  처음에 정한 순서만 믿으면 결과창이 슬롯 뒤로 깔렸음)
    /// </summary>
    private void KeepResultAboveSlots()
    {
        if (combineResultPanel == null || !combineResultPanel.TryGetComponent<Canvas>(out var resultCanvas)) return;
        var root = resultCanvas.rootCanvas;
        int slotsOrder = slotsCanvas != null && slotsCanvas.overrideSorting ? slotsCanvas.sortingOrder : root.sortingOrder + 4;
        resultCanvas.overrideSorting = true;
        resultCanvas.sortingLayerID = slotsCanvas != null ? slotsCanvas.sortingLayerID : root.sortingLayerID;
        resultCanvas.sortingOrder = Mathf.Max(slotsOrder, root.sortingOrder + 4) + 1;
    }

    private void OnCloseCombineResult()
    {
        FadeOut(combineResultPanel, combineResultGroup);
        if (combineSucceeded) ExitCombineMode(true);
    }

    private void ExitCombineMode(bool showResultItem)
    {
        if (!isCombining) return;
        isCombining = false;
        combineSelection.Clear();
        if (slotsCanvas != null) slotsCanvas.overrideSorting = false;
        FadeOut(combineOverlay, combineGroup);

        RefreshInventoryUI();

        // 성공했다면 새로 만든 아이템(맨 뒤)을 바로 보여줌
        if (showResultItem && InventorySystem.Instance != null && InventorySystem.Instance.acquiredItems.Count > 0)
            OnClickItemSlot(InventorySystem.Instance.acquiredItems.Count - 1);
    }

    // 합치기 도중 타블렛을 닫거나 다른 탭으로 가면 합치기 취소 (어두운 화면이 남지 않도록)
    private void LateUpdate()
    {
        if (isCombining && (slotsRoot == null || !slotsRoot.gameObject.activeInHierarchy))
        {
            ExitCombineModeImmediate();
            RefreshInventoryUI();
        }
    }

    private void ExitCombineModeImmediate()
    {
        isCombining = false;
        combineSucceeded = false;
        combineSelection.Clear();
        if (slotsCanvas != null) slotsCanvas.overrideSorting = false;
        if (combineGroup != null) combineGroup.DOKill();
        if (combineResultGroup != null) combineResultGroup.DOKill();
        if (combineOverlay != null) combineOverlay.SetActive(false);
        if (combineResultPanel != null) combineResultPanel.SetActive(false);
    }

    private void UpdateCombineOutlines(int acquiredCount)
    {
        if (slotOutlines == null) return;
        for (int i = 0; i < slotOutlines.Length; i++)
        {
            var o = slotOutlines[i];
            if (o == null) continue;
            bool show = isCombining && i < acquiredCount; // 아이템이 없는 슬롯은 테두리 없음
            o.gameObject.SetActive(show);
            if (show) o.color = combineSelection.Contains(i) ? outlineSelectedColor : outlineIdleColor;
        }
        if (combineConfirmButton != null) combineConfirmButton.interactable = combineSelection.Count >= 2;
    }

    private void FadeIn(GameObject go, CanvasGroup group)
    {
        if (go == null) return;
        go.SetActive(true);
        if (group == null) return;
        group.DOKill();
        group.alpha = 0f;
        group.interactable = true;
        group.blocksRaycasts = true;
        group.DOFade(1f, dimFadeDuration).SetUpdate(true);
    }

    private void FadeOut(GameObject go, CanvasGroup group)
    {
        if (go == null || !go.activeSelf) return;
        if (group == null) { go.SetActive(false); return; }
        group.DOKill();
        group.interactable = false;
        group.blocksRaycasts = false;
        group.DOFade(0f, dimFadeDuration).SetUpdate(true).OnComplete(() => go.SetActive(false));
    }

    private void Start()
    {
        RefreshInventoryUI();
        ClearDetailWindow();
    }

    private void OnEnable()
    {
        selectedIndex = -1;
        CloseDiscardConfirmImmediate();
        ExitCombineModeImmediate();
        if (discardPhoto != null) discardPhoto.DOKill(); // 연출 도중 닫혔다면 원위치 (OnKill → ResetPhoto)
        ResetPhoto();
        RefreshInventoryUI();
        ClearDetailWindow();
    }

    public void ClearDetailWindow()
    {
        if (detailDisplayImage != null) detailDisplayImage.gameObject.SetActive(false);
        if (detailNameText != null) detailNameText.text = "";
        if (detailText != null) detailText.text = "";
        ResetDescriptionScroll();
        ShowProgress(null);
    }

    /// <summary>고른 아이템이 합치기 재료면 같은 조합 재료를 몇 개 가졌는지 표시 (아니면 숨김)</summary>
    private void ShowProgress(ItemData item)
    {
        if (progressText == null) return;
        var recipe = item != null ? CombineRecipes.FindByInput(item.itemId) : null;
        if (recipe == null || InventorySystem.Instance == null)
        {
            progressText.gameObject.SetActive(false);
            return;
        }
        int have = 0;
        foreach (var id in recipe.inputs) if (InventorySystem.Instance.HasItem(id)) have++;
        int need = recipe.inputs.Length;
        progressText.text = have >= need ? string.Format(progressReadyFormat, recipe.label) : string.Format(progressFormat, string.IsNullOrEmpty(recipe.progressLabel) ? recipe.label : recipe.progressLabel, have, need);
        progressText.gameObject.SetActive(true);
    }

    public void RefreshInventoryUI()
    {
        if (InventorySystem.Instance == null) return;

        int acquiredCount = InventorySystem.Instance.acquiredItems.Count;
        int totalSlots = slotButtons != null ? slotButtons.Length : 9;

        for (int i = 0; i < totalSlots; i++)
        {
            bool isAcquired = i < acquiredCount;
            ItemData data = isAcquired ? InventorySystem.Instance.acquiredItems[i] : null;

            // 1. 버튼 클릭 가능 여부 제어 (미수집 시 클릭 불가)
            if (slotButtons != null && i < slotButtons.Length && slotButtons[i] != null)
            {
                slotButtons[i].interactable = isAcquired;
            }

            // 2. 슬롯 테두리/프레임 스프라이트 변경 (Disabled / Default / Selected)
            Image frameImg = GetFrameImage(i);
            if (frameImg != null)
            {
                if (!isAcquired)
                {
                    // 미수집 상태
                    if (disabledSprite != null) frameImg.sprite = disabledSprite;
                }
                else if (i == selectedIndex && !isCombining)
                {
                    // 수집됨 + 선택된 상태
                    if (selectedSprite != null) frameImg.sprite = selectedSprite;
                }
                else
                {
                    // 수집됨 + 기본 상태
                    if (defaultSprite != null) frameImg.sprite = defaultSprite;
                }
            }

            // 3. 아이콘 표시 제어
            if (Icons != null && i < Icons.Length && Icons[i] != null)
            {
                if (isAcquired && data != null)
                {
                    Icons[i].gameObject.SetActive(true);
                    Icons[i].sprite = data.itemIcon;
                }
                else
                {
                    // 미수집 슬롯은 아이콘 비활성화 (disabledSprite 프레임만 보이도록)
                    Icons[i].gameObject.SetActive(false);
                }
            }

            // 4. 아이템 이름 텍스트 제어
            if (slotNameTexts != null && i < slotNameTexts.Length && slotNameTexts[i] != null)
            {
                if (isAcquired && data != null)
                {
                    slotNameTexts[i].gameObject.SetActive(true);
                    slotNameTexts[i].text = data.itemName;
                }
                else
                {
                    slotNameTexts[i].gameObject.SetActive(false);
                }
            }
        }

        UpdateDiscardButton();
        UpdateCombineOutlines(acquiredCount);
    }

    private Image GetFrameImage(int index)
    {
        if (slotFrameImages != null && index < slotFrameImages.Length && slotFrameImages[index] != null)
            return slotFrameImages[index];

        if (slotButtons != null && index < slotButtons.Length && slotButtons[index] != null)
            return slotButtons[index].image;

        return null;
    }

    public void OnClickItemSlot(int slotIndex)
    {
        if (InventorySystem.Instance == null || isDiscarding) return; // 버리기 연출 중엔 무시

        // 획득한 아이템 슬롯만 클릭 반응
        if (slotIndex >= 0 && slotIndex < InventorySystem.Instance.acquiredItems.Count)
        {
            // 합치기 중: 슬롯 선택/해제만 (최대 maxCombineSelect개)
            if (isCombining)
            {
                if (combineResultPanel == null || !combineResultPanel.activeSelf) ToggleCombineSlot(slotIndex);
                return;
            }

            // 같은 슬롯을 다시 누르면 선택 해제 (토글)
            if (selectedIndex == slotIndex)
            {
                selectedIndex = -1;
                ClearDetailWindow();
            }
            else
            {
                selectedIndex = slotIndex;
                ItemData clickedItem = InventorySystem.Instance.acquiredItems[slotIndex];

                if (clickedItem != null)
                {
                    if (detailDisplayImage != null)
                    {
                        detailDisplayImage.sprite = clickedItem.itemIcon;
                        detailDisplayImage.gameObject.SetActive(true);
                    }

                    if (detailNameText != null) detailNameText.text = clickedItem.itemName;
                    if (detailText != null) detailText.text = clickedItem.itemDescription;
                    ResetDescriptionScroll();
                    ShowProgress(clickedItem);
                }
            }

            // 스프라이트(Selected) 및 UI 상태 전체 갱신
            RefreshInventoryUI();
        }
    }
}