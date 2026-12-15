using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ChoicePanelUI : MonoBehaviour
{
    [Header("선택지 그룹 오브젝트")]
    public GameObject choiceButtonGroup;

    [Header("버튼 3개")]
    public Button[] uiButtons = new Button[3];

    [Header("버튼 텍스트 3개")]
    public TextMeshProUGUI[] buttonTexts = new TextMeshProUGUI[3];

}