using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 타이틀 Gallery 패널: 엔딩 카드 모음. 본 엔딩은 카드, 못 본 엔딩은 "?"로 보인다.
/// 본 카드를 누르면 크게 보기 (아무 곳이나 누르면 닫힘).
/// 카드 UI는 실행 시 코드로 만든다 (entries 순서 = 엔딩 번호).
/// </summary>
public class GalleryPanelUI : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public EndingType ending;
        public Sprite card;
        [Tooltip("카드 그림에 글자가 없는 엔딩만 채움 (엔딩 씬의 Label/Title/Body와 같은 내용)")]
        public string label, title;
        [TextArea(2, 6)] public string body;
    }

    [Header("엔딩 목록 (엔딩 번호 순서)")]
    public List<Entry> entries = new List<Entry>();

    [Header("UI 연결")]
    [Tooltip("카드들이 놓일 영역")]
    public RectTransform gridRoot;
    public TextMeshProUGUI countText;
    [Tooltip("크게 보기 화면이 덮을 영역 (보통 패널 자신)")]
    public RectTransform viewerParent;
    public TMP_FontAsset font;
    [Tooltip("못 본 엔딩 카드 바탕")]
    public Sprite lockedCard;

    [Header("배치")]
    public int columns = 6;
    public Vector2 cardSize = new Vector2(112f, 140f);
    public Vector2 spacing = new Vector2(18f, 20f);
    public Color lockedColor = new Color(0.55f, 0.5f, 0.46f, 1f);
    [TextArea(1, 2)] public string countFormat = "발견한 엔딩  {0} / {1}";

    // 엔딩 씬 카드 원본 크기 (글자 위치 기준)
    private static readonly Vector2 CardNative = new Vector2(535f, 665f);
    private static readonly Color LabelColor = new Color32(0xC0, 0x30, 0x1C, 0xFF);
    private static readonly Color TitleColor = new Color32(0x4A, 0x33, 0x22, 0xFF);
    private static readonly Color BodyColor = new Color32(0x5A, 0x44, 0x30, 0xFF);

    private readonly List<GameObject> slots = new List<GameObject>();
    private GameObject viewer;
    private CanvasGroup viewerGroup;
    private RectTransform viewerCardHolder;

    private void OnEnable() => Build();

    public void Build()
    {
        foreach (var s in slots) if (s != null) Destroy(s);
        slots.Clear();
        if (gridRoot == null) return;

        var seen = EndingRecords.Seen;
        int found = 0;
        int rows = Mathf.CeilToInt(entries.Count / (float)columns);
        float totalW = columns * cardSize.x + (columns - 1) * spacing.x;
        float totalH = rows * cardSize.y + (rows - 1) * spacing.y;

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            bool isSeen = seen.Contains(e.ending);
            if (isSeen) found++;

            int col = i % columns, row = i / columns;
            var pos = new Vector2(-totalW / 2f + cardSize.x / 2f + col * (cardSize.x + spacing.x),
                                   totalH / 2f - cardSize.y / 2f - row * (cardSize.y + spacing.y));

            var slot = NewRect($"Card-{i + 1}", gridRoot);
            slot.anchoredPosition = pos;
            slot.sizeDelta = cardSize;
            var btn = slot.gameObject.AddComponent<Button>();
            var hit = slot.gameObject.AddComponent<Image>();
            hit.color = new Color(0, 0, 0, 0);
            btn.targetGraphic = hit;

            if (isSeen)
            {
                MakeCard(slot, e, cardSize.x / CardNative.x);
                int index = i;
                btn.onClick.AddListener(() => OpenViewer(index));
            }
            else
            {
                var img = NewRect("Locked", slot).gameObject.AddComponent<Image>();
                Stretch((RectTransform)img.transform);
                img.sprite = lockedCard;
                img.color = lockedColor;
                img.raycastTarget = false;
                Text(slot, "?", 54, TitleColor, Vector2.zero, cardSize, FontStyles.Bold);
                btn.interactable = false;
            }
            slots.Add(slot.gameObject);
        }

        if (countText != null) countText.text = string.Format(countFormat, found, entries.Count);
        CloseViewerImmediate();
    }

    // 엔딩 씬 카드와 같은 모양 (그림 + 글자가 없는 카드는 글자 덧씌움)을 scale 크기로
    private void MakeCard(RectTransform parent, Entry e, float scale)
    {
        var card = NewRect("Card", parent);
        card.sizeDelta = CardNative;
        card.localScale = Vector3.one * scale;
        var img = card.gameObject.AddComponent<Image>();
        img.sprite = e.card;
        img.raycastTarget = false;

        if (!string.IsNullOrEmpty(e.label)) Text(card, e.label, 24, LabelColor, new Vector2(0, 58), new Vector2(400, 40), FontStyles.Italic);
        if (!string.IsNullOrEmpty(e.title)) Text(card, e.title, 36, TitleColor, new Vector2(0, 16), new Vector2(470, 56));
        if (!string.IsNullOrEmpty(e.body))
        {
            var b = Text(card, e.body, 19, BodyColor, new Vector2(0, -150), new Vector2(440, 230));
            b.alignment = TextAlignmentOptions.Top;
            b.lineSpacing = 8f;
        }
    }

    // ---------------------------------------------------------------- 크게 보기
    private void OpenViewer(int index)
    {
        if (viewer == null) CreateViewer();
        foreach (Transform c in viewerCardHolder) Destroy(c.gameObject);
        float maxH = ((RectTransform)viewer.transform).rect.height * 0.86f;
        MakeCard(viewerCardHolder, entries[index], Mathf.Min(1f, maxH / CardNative.y));

        viewer.SetActive(true);
        viewer.transform.SetAsLastSibling();
        viewerGroup.DOKill();
        viewerGroup.alpha = 0f;
        viewerGroup.DOFade(1f, 0.2f).SetUpdate(true);
        viewerCardHolder.DOKill();
        viewerCardHolder.localScale = Vector3.one * 0.9f;
        viewerCardHolder.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetUpdate(true);
    }

    private void CreateViewer()
    {
        var parent = viewerParent != null ? viewerParent : (RectTransform)transform;
        var rt = NewRect("Card-Viewer", parent);
        Stretch(rt);
        viewer = rt.gameObject;
        var dim = viewer.AddComponent<Image>();
        dim.color = new Color(0, 0, 0, 0.75f);
        var btn = viewer.AddComponent<Button>();
        btn.targetGraphic = dim;
        btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(CloseViewer);
        viewerGroup = viewer.AddComponent<CanvasGroup>();
        viewerCardHolder = NewRect("Holder", rt);
        viewer.SetActive(false);
    }

    private void CloseViewer()
    {
        if (viewer == null) return;
        viewerGroup.DOKill();
        viewerGroup.DOFade(0f, 0.15f).SetUpdate(true).OnComplete(() => viewer.SetActive(false));
    }

    private void CloseViewerImmediate()
    {
        if (viewer != null) viewer.SetActive(false);
    }

    private void OnDestroy()
    {
        if (viewerGroup != null) viewerGroup.DOKill();
        if (viewerCardHolder != null) viewerCardHolder.DOKill();
    }

    // ---------------------------------------------------------------- 도우미
    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private TextMeshProUGUI Text(Transform parent, string s, float size, Color color, Vector2 pos, Vector2 sd, FontStyles style = FontStyles.Normal)
    {
        var rt = NewRect("Text", parent);
        rt.anchoredPosition = pos; rt.sizeDelta = sd;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = s; t.fontSize = size; t.color = color; t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
        return t;
    }
}
