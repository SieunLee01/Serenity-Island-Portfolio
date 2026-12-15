using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타이틀 Load 패널의 "이어하기": 최근 저장 기록을 세로 목록(DAY3 / DAY2 ...)으로 보여준다.
/// - 칸을 누르면 선택 (주황색 선택 이미지)
/// - 선택된 칸을 한 번 더 누르면 그 기록의 다음 날부터 이어하기
/// 칸은 실행 시 코드로 만든다 (saveSlot 아래). 기록이 없으면 안내 문구만 보인다.
/// </summary>
public class LoadPanelUI : MonoBehaviour
{
    [Header("저장 기록 목록")]
    [Tooltip("칸들이 놓일 영역 (기록이 없으면 숨김)")]
    [SerializeField] private GameObject saveSlot;
    [SerializeField] private Sprite slotSprite;
    [SerializeField] private Sprite slotSelectedSprite;
    [SerializeField] private Vector2 slotSize = new Vector2(630f, 72f);
    [Tooltip("선택 이미지는 낙서 테두리 때문에 조금 더 큼 (세로 배율)")]
    [SerializeField] private float selectedHeightScale = 1.23f;
    [SerializeField] private float slotSpacing = 15f;
    [SerializeField] private float slotFontSize = 30f;
    [SerializeField] private Color slotTextColor = new Color32(0x6B, 0x5A, 0x4A, 0xFF);
    [SerializeField] private Color slotSelectedTextColor = new Color32(0xFF, 0xF6, 0xEC, 0xFF);
    [Tooltip("{0} = 날짜")]
    [SerializeField] private string dayFormat = "DAY{0}";
    [Tooltip("칸 오른쪽에 저장 시각을 작게 표시 (같은 날 기록 구분용)")]
    [SerializeField] private bool showSavedAt = true;

    [Header("이전 버전 UI (있으면 숨김)")]
    [SerializeField] private TextMeshProUGUI dayText;
    [SerializeField] private TextMeshProUGUI infoText;
    [SerializeField] private Button continueButton;

    [Header("저장 기록 없을 때")]
    [SerializeField] private TextMeshProUGUI emptyText;
    [TextArea(2, 3)] [SerializeField] private string emptyMessage = "저장된 기록이 없어요.\n하루를 마치면 자동으로 저장돼요.";

    [Header("설정")]
    [SerializeField] private string vnSceneName = "VN";

    private readonly List<Slot> slots = new List<Slot>();
    private List<SaveData> saves = new List<SaveData>();
    private int selected = -1;
    private bool isLoading;

    private class Slot
    {
        public RectTransform root;
        public Image image;
        public TextMeshProUGUI day, date;
    }

    private void Awake()
    {
        // 예전 1칸 UI(카드 배경, DAY 글자, 이어하기 버튼)는 숨김
        if (saveSlot != null && saveSlot.TryGetComponent(out Image bg)) bg.enabled = false;
        if (dayText != null) dayText.gameObject.SetActive(false);
        if (infoText != null) infoText.gameObject.SetActive(false);
        if (continueButton != null) continueButton.gameObject.SetActive(false);
    }

    private void OnEnable() => Refresh();

    public void Refresh()
    {
        saves = SaveSystem.LoadAll();
        bool has = saves.Count > 0;
        selected = -1;

        if (saveSlot != null) saveSlot.SetActive(has);
        if (emptyText != null)
        {
            emptyText.gameObject.SetActive(!has);
            emptyText.text = emptyMessage;
        }
        if (!has || saveSlot == null) return;

        BuildSlots(saves.Count);
        for (int i = 0; i < slots.Count; i++)
        {
            var s = saves[i];
            slots[i].day.text = string.Format(dayFormat, s.nextDay);
            slots[i].date.text = showSavedAt ? s.savedAt : "";
        }
        UpdateVisuals();
    }

    private void BuildSlots(int count)
    {
        foreach (var s in slots) if (s.root != null) Destroy(s.root.gameObject);
        slots.Clear();

        var root = (RectTransform)saveSlot.transform;
        TMP_FontAsset font = emptyText != null ? emptyText.font : null;
        float step = slotSize.y + slotSpacing;
        float top = (count - 1) * step / 2f;

        for (int i = 0; i < count; i++)
        {
            var go = new GameObject($"Slot-{i + 1}", typeof(RectTransform));
            go.layer = root.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(root, false);
            rt.sizeDelta = slotSize;
            rt.anchoredPosition = new Vector2(0f, top - i * step);

            var img = go.AddComponent<Image>();
            img.sprite = slotSprite;
            var btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            int index = i;
            btn.onClick.AddListener(() => OnClickSlot(index));

            var slot = new Slot { root = rt, image = img };
            slot.day = MakeText(rt, font, slotFontSize, TextAlignmentOptions.MidlineLeft);
            slot.date = MakeText(rt, font, slotFontSize * 0.6f, TextAlignmentOptions.MidlineRight);
            slots.Add(slot);
        }
    }

    private static TextMeshProUGUI MakeText(RectTransform parent, TMP_FontAsset font, float size, TextAlignmentOptions align)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(18f, 0f); rt.offsetMax = new Vector2(-22f, 0f);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    private void OnClickSlot(int index)
    {
        if (isLoading) return;
        if (SoundManager.Instance != null) SoundManager.Instance.PlayButtonClick();

        if (selected != index)
        {
            selected = index; // 첫 클릭: 선택만
            UpdateVisuals();
            return;
        }

        // 선택된 칸을 다시 누름: 이어하기
        isLoading = true;
        if (!SaveSystem.Continue(vnSceneName, saves[index]))
        {
            isLoading = false;
            Refresh(); // 파일이 깨졌거나 사라진 경우
            return;
        }
        Destroy(gameObject); // 다음 씬에 팝업이 남지 않게 닫기

    }

    private void UpdateVisuals()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            bool on = i == selected;
            var s = slots[i];
            s.image.sprite = on && slotSelectedSprite != null ? slotSelectedSprite : slotSprite;
            s.root.sizeDelta = new Vector2(slotSize.x, slotSize.y * (on ? selectedHeightScale : 1f));
            s.day.color = on ? slotSelectedTextColor : slotTextColor;
            s.date.color = on ? slotSelectedTextColor : slotTextColor;
        }
    }
}
