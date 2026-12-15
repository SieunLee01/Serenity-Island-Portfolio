using UnityEngine;
using System.Collections.Generic;
using DG.Tweening;

public class TabletAnimator : MonoBehaviour
{
    // 수첩 전체 열기/닫기 연출은 UIAnimationManager가 담당

    [Header("2. MEMBER 탭 - 좌측 멤버 버튼들 (4개)")]
    [Tooltip("순서: [0:좌상, 1:우상, 2:좌하, 3:우하]")]
    [SerializeField] private RectTransform[] memberButtons = new RectTransform[4];
    [SerializeField] private float memberCol1OffsetX = -70f;
    [SerializeField] private float memberCol2OffsetX = -30f;
    [SerializeField] private float memberCol1Delay = 0.05f;
    [SerializeField] private float memberCol2Delay = 0.00f;

    [Header("3. MEMBER 탭 - 우측 상세 패널 및 캐릭터 갱신 연출")]
    [SerializeField] private RectTransform memberRightPanel;
    [SerializeField] private float memberRightOffsetX = 60f;
    [SerializeField] private float memberRightDuration = 0.3f;
    [SerializeField] private Ease memberRightEase = Ease.OutCubic;
    [Tooltip("체크 시 우측 패널의 시작 위치 이동 방향을 반대로 바꿉니다.")]
    [SerializeField] private bool invertMemberRightDirection = false; // 방향 반전 옵션 추가

    [Header("4. MEMO 탭 - 좌측 3x3 아이템 설정")]
    [SerializeField] private RectTransform[] memoItems = new RectTransform[9];
    [SerializeField] private float memoCol1OffsetX = -80f;
    [SerializeField] private float memoCol2OffsetX = -50f;
    [SerializeField] private float memoCol3OffsetX = -20f;
    [SerializeField] private float memoCol1Delay = 0.08f;
    [SerializeField] private float memoCol2Delay = 0.04f;
    [SerializeField] private float memoCol3Delay = 0.00f;

    [Header("5. MEMO 탭 - 우측 상세 패널")]
    [SerializeField] private RectTransform memoRightPanel;
    [SerializeField] private float memoRightOffsetX = 60f;
    [SerializeField] private float memoRightDelay = 0.02f;

    [Header("공통 MEMO 애니메이션 옵션")]
    [SerializeField] private float memoDuration = 0.35f;
    [SerializeField] private Ease memoEase = Ease.OutBack;

    [Header("6. MAP 탭 지도 설정")]
    [SerializeField] private RectTransform mapRect;
    [SerializeField] private float mapStartOffsetY = -150f;
    [SerializeField] private float mapOpenDuration = 0.3f;
    [SerializeField] private Ease mapEase = Ease.OutCubic;

    // 위치 저장용 내부 변수
    private Vector2[] memberButtonsOriginalPos = new Vector2[4];
    private Vector2 memberRightOriginalPos;
    private Vector2[] memoItemsOriginalPos = new Vector2[9];
    private Vector2 memoRightOriginalPos;
    private Vector2 mapOriginalPos;

    private Dictionary<RectTransform, Vector2> dynamicPanelOriginalPos = new Dictionary<RectTransform, Vector2>();
    private bool isPositionsSaved = false;

    private void Awake()
    {
        SaveOriginalPositions();
    }

    private void SaveOriginalPositions()
    {
        if (isPositionsSaved) return;

        if (memberButtons != null && memberButtons.Length == 4)
        {
            for (int i = 0; i < 4; i++)
            {
                if (memberButtons[i] != null)
                    memberButtonsOriginalPos[i] = memberButtons[i].anchoredPosition;
            }
        }

        if (memberRightPanel != null)
        {
            memberRightOriginalPos = memberRightPanel.anchoredPosition;
            RegisterDynamicPanelPos(memberRightPanel);
        }

        if (memoItems != null && memoItems.Length == 9)
        {
            for (int i = 0; i < 9; i++)
            {
                if (memoItems[i] != null)
                    memoItemsOriginalPos[i] = memoItems[i].anchoredPosition;
            }
        }
        if (memoRightPanel != null) memoRightOriginalPos = memoRightPanel.anchoredPosition;

        if (mapRect != null) mapOriginalPos = mapRect.anchoredPosition;

        isPositionsSaved = true;
    }

    private Vector2 RegisterDynamicPanelPos(RectTransform targetPanel)
    {
        if (!dynamicPanelOriginalPos.ContainsKey(targetPanel))
        {
            dynamicPanelOriginalPos.Add(targetPanel, targetPanel.anchoredPosition);
        }
        return dynamicPanelOriginalPos[targetPanel];
    }

    public void PlayMemberSpreadEffect()
    {
        SaveOriginalPositions();

        if (memberButtons != null && memberButtons.Length == 4)
        {
            for (int i = 0; i < 4; i++)
            {
                if (memberButtons[i] == null) continue;

                memberButtons[i].DOKill();
                Vector2 orig = memberButtonsOriginalPos[i];
                int col = i % 2;

                float offsetX = (col == 0) ? memberCol1OffsetX : memberCol2OffsetX;
                float delay = (col == 0) ? memberCol1Delay : memberCol2Delay;

                memberButtons[i].anchoredPosition = new Vector2(orig.x - offsetX, orig.y);
                memberButtons[i].DOAnchorPos(orig, memoDuration)
                    .SetDelay(delay)
                    .SetEase(memoEase)
                    .SetUpdate(true);
            }
        }

        if (memberRightPanel != null)
        {
            PlayMemberDetailRefreshEffect(memberRightPanel);
        }
    }

    public void PlayMemberDetailRefreshEffect(RectTransform targetPanel)
    {
        SaveOriginalPositions();

        if (targetPanel == null) return;

        Vector2 origPos = RegisterDynamicPanelPos(targetPanel);

        targetPanel.DOKill();

        // 방향 반전(Invert) 설정에 따라 + / - 방향 전환
        float directionMultiplier = invertMemberRightDirection ? 1f : -1f;
        float startX = origPos.x + (memberRightOffsetX * directionMultiplier);

        // 안쪽(왼쪽)으로 밀어둔 상태에서 오른쪽 원위치로 이동
        targetPanel.anchoredPosition = new Vector2(startX, origPos.y);
        targetPanel.DOAnchorPos(origPos, memberRightDuration)
            .SetEase(memberRightEase)
            .SetUpdate(true);
    }

    public void PlayMemberDetailRefreshEffect()
    {
        if (memberRightPanel != null)
        {
            PlayMemberDetailRefreshEffect(memberRightPanel);
        }
    }

    public void PlayMemoSpreadEffect()
    {
        SaveOriginalPositions();

        if (memoItems != null && memoItems.Length == 9)
        {
            for (int i = 0; i < 9; i++)
            {
                if (memoItems[i] == null) continue;

                memoItems[i].DOKill();
                Vector2 orig = memoItemsOriginalPos[i];
                int col = i % 3;

                float offsetX = (col == 0) ? memoCol1OffsetX : (col == 1) ? memoCol2OffsetX : memoCol3OffsetX;
                float delay = (col == 0) ? memoCol1Delay : (col == 1) ? memoCol2Delay : memoCol3Delay;

                memoItems[i].anchoredPosition = new Vector2(orig.x - offsetX, orig.y);
                memoItems[i].DOAnchorPos(orig, memoDuration)
                    .SetDelay(delay)
                    .SetEase(memoEase)
                    .SetUpdate(true);
            }
        }

        if (memoRightPanel != null)
        {
            memoRightPanel.DOKill();
            memoRightPanel.anchoredPosition = new Vector2(memoRightOriginalPos.x - memoRightOffsetX, memoRightOriginalPos.y);
            memoRightPanel.DOAnchorPos(memoRightOriginalPos, memoDuration)
                .SetDelay(memoRightDelay)
                .SetEase(memoEase)
                .SetUpdate(true);
        }
    }

    public void PlayMapOpenEffect()
    {
        SaveOriginalPositions();

        if (mapRect == null) return;

        mapRect.DOKill();
        mapRect.anchoredPosition = new Vector2(mapOriginalPos.x, mapOriginalPos.y + mapStartOffsetY);
        mapRect.DOAnchorPos(mapOriginalPos, mapOpenDuration)
            .SetEase(mapEase)
            .SetUpdate(true);
    }
}