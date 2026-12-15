using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UISoundAutoBinder : MonoBehaviour
{
    [Header("기본 클릭음을 제외할 버튼 (특수 효과음 버튼 등)")]
    [SerializeField] private List<Button> excludeButtons = new List<Button>();

    private readonly HashSet<Button> boundButtons = new HashSet<Button>();

    private void Awake()
    {
        BindAllButtons();
    }

    private void OnEnable()
    {
        BindAllButtons();
    }

    // Load, Gallery, Settings 등 런타임에 Canvas 하위로 새 패널이 생성될 때도 자동 감지
    private void OnTransformChildrenChanged()
    {
        BindAllButtons();
    }

    public void BindAllButtons()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);

        foreach (Button btn in buttons)
        {
            if (btn == null || boundButtons.Contains(btn)) continue;
            if (excludeButtons.Contains(btn)) continue;

            // 개별 효과음 스크립트가 이미 붙어 있는 버튼은 중복 재생 방지
            if (btn.GetComponent<UIButtonSound>() != null) continue;

            btn.onClick.AddListener(PlayClickSound);
            boundButtons.Add(btn);
        }
    }

    private void PlayClickSound()
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlayButtonClick();
        }
    }
}