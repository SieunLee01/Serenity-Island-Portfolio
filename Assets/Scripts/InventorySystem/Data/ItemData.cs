using UnityEngine;

[CreateAssetMenu(fileName = "New Item", menuName = "Inventory/Item")]
public class ItemData : ScriptableObject
{
    public string itemName;
    public Sprite itemIcon;
    public string itemId;

    [TextArea(3, 5)] // 인스펙터 창에서 줄바꿈이 편하도록 설정
    public string itemDescription;

    [Tooltip("주웠을 때 대화창(TextBox)에 잠깐 띄울 혼잣말. 비워두면 아무것도 안 뜸")]
    [TextArea(1, 3)]
    public string pickupMessage;
}
   

