using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ItemSlotUI : MonoBehaviour
{
    public Image iconImage;
    public TextMeshProUGUI nameText;
   

    // 아이템 정보를 받아 UI를 세팅하는 함수
    public void Setup(ItemData item, int count = 1)
    {
        if (item == null)
        {
            if (iconImage != null) iconImage.gameObject.SetActive(false);
            if (nameText != null) nameText.text = "";

            // 빈 슬롯일 경우 초기화
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);
        if (iconImage != null) iconImage.sprite = item.itemIcon;
        if (nameText != null) nameText.text = item.itemName;

    }
}