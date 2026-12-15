using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AffectionResultRowUI : MonoBehaviour
{
    public Image heartIcon;
    public TextMeshProUGUI resultText;

    public Sprite upSprite;
    public Sprite idleSprite;
    public Sprite downSprite;

    public void Setup(CharacterData charData, int changeAmount)
    {
        // 1. 디버깅 로그 강화: 어떤 오브젝트가 어떤 텍스트를 업데이트하는지 확인
        string textName = (resultText != null) ? resultText.name : "NULL (연결안됨)";
        Debug.Log($"[{gameObject.name}] Setup 호출. 대상 텍스트: {textName}, 전달받은 값: {changeAmount}");

        // 2. 텍스트 업데이트
        if (resultText != null)
        {
            resultText.text = changeAmount >= 0 ? $"+{changeAmount}" : $"{changeAmount}";
        }
        else
        {
            Debug.LogError($"[{gameObject.name}]에 resultText가 연결되어 있지 않습니다!");
        }

        // 3. 하트 이미지 변경
        if (heartIcon != null)
        {
            if (changeAmount > 0) heartIcon.sprite = upSprite;
            else if (changeAmount < 0) heartIcon.sprite = downSprite;
            else heartIcon.sprite = idleSprite;
        }
    }
}