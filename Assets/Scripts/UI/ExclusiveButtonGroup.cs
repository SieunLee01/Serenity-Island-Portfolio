using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 예/아니오처럼 둘 중 하나를 고르는 팝업용.
/// Unity 버튼은 클릭 후에도 "선택됨(Selected)" 상태가 남아서, 팝업을 다시 열거나 다른 버튼을 누르면
/// 이전 버튼까지 선택 이미지로 보이는 문제가 있었다.
/// - 팝업이 열릴 때: 선택 상태를 지우고 모든 버튼을 기본 이미지로
/// - 버튼을 누를 때: 누른 버튼만 선택 이미지, 나머지는 기본 이미지로
/// 팝업 루트에 붙이면 자식의 모든 Button에 자동 적용된다 (코드에서 Attach로 붙여도 됨).
/// </summary>
public class ExclusiveButtonGroup : MonoBehaviour
{
    private Button[] buttons;

    /// <summary>panel에 없으면 붙여서 돌려준다.</summary>
    public static ExclusiveButtonGroup Attach(GameObject panel)
    {
        if (panel == null) return null;
        if (!panel.TryGetComponent(out ExclusiveButtonGroup group)) group = panel.AddComponent<ExclusiveButtonGroup>();
        return group;
    }

    private void Awake()
    {
        buttons = GetComponentsInChildren<Button>(true);
        foreach (var b in buttons)
        {
            var clicked = b;
            b.onClick.AddListener(() => Choose(clicked));
        }
    }

    private void OnEnable() => ResetAll();

    /// <summary>모든 버튼을 기본 이미지로 (선택 상태 해제)</summary>
    public void ResetAll()
    {
        if (buttons == null) return;
        var es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject != null && IsMine(es.currentSelectedGameObject))
            es.SetSelectedGameObject(null);
        foreach (var b in buttons) ClearVisual(b);
    }

    private void Choose(Button chosen)
    {
        foreach (var b in buttons)
        {
            if (b == chosen) continue;
            ClearVisual(b);
        }
        // 누른 버튼은 선택 이미지 유지 (팝업이 닫히는 동안)
        if (chosen.transition == Selectable.Transition.SpriteSwap && chosen.image != null && chosen.spriteState.selectedSprite != null)
            chosen.image.overrideSprite = chosen.spriteState.selectedSprite;
    }

    private static void ClearVisual(Button b)
    {
        if (b == null) return;
        if (b.image != null) b.image.overrideSprite = null;
        // 다른 상태(눌림/선택)가 남아 있지 않게 전환 상태를 즉시 다시 계산
        b.OnDeselect(null);
    }

    private bool IsMine(GameObject go)
    {
        foreach (var b in buttons) if (b != null && b.gameObject == go) return true;
        return false;
    }
}
