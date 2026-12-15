using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class ItemPickupPopup : MonoBehaviour
{
    public static ItemPickupPopup Instance;

    public GameObject popupPanel;     // 팝업창 UI 오브젝트
    public Image itemImageDisplay;    // 팝업창 안의 아이템 이미지 컴포넌트

    private ItemData currentItemData; // 현재 클릭된 아이템의 데이터 저장
    private GameObject currentItemObject; // 현재 클릭된 3D 아이템 오브젝트 저장

    // 같은 오브젝트에 ItemShowcase가 있으면 "화면 중앙으로 띄우기" 연출을 사용합니다.
    private ItemShowcase showcase;

    // 이번 팝업에서 예/아니오를 이미 골랐는지 (중복 처리 방지)
    private bool choiceMade = true;

    private void Awake()
    {
        Instance = this;
        ExclusiveButtonGroup.Attach(popupPanel); // 예/아니오 중 누른 버튼만 선택 이미지로
        popupPanel.SetActive(false);
        showcase = GetComponent<ItemShowcase>();

        // 팝업 안의 모든 버튼에 "선택 확인"을 붙입니다.
        // 프리팹의 아니오 버튼은 팝업 닫기 애니메이션에만 연결돼 있어서 OnClickNo가 불리지 않았습니다.
        // 버튼 연결과 상관없이, 예가 아닌 버튼으로 팝업을 닫으면 아니오로 처리합니다.
        // (인스펙터에 연결된 OnClick이 먼저 실행되고, 이 리스너는 그 다음에 실행됩니다.)
        foreach (var button in popupPanel.GetComponentsInChildren<Button>(true))
        {
            button.onClick.AddListener(OnAnyPopupButton);
        }
    }

    private void OnAnyPopupButton()
    {
        if (choiceMade) return; // 예(또는 OnClickNo)가 이미 처리함
        choiceMade = true;
        if (showcase != null) showcase.Return();
    }

    // 3D 아이템을 클릭했을 때 호출될 함수
    public void ShowPopup(ItemData data, GameObject itemObj)
    {
        if (data == null)
        {
            Debug.LogWarning($"[ItemPickupPopup] '{(itemObj != null ? itemObj.name : "?")}'에 ItemData가 연결되지 않았습니다.");
            return;
        }

        currentItemData = data;
        currentItemObject = itemObj;
        choiceMade = false;

        // 팝업창 안의 이미지 컴포넌트에 아이템 아이콘을 넣어줍니다.
        itemImageDisplay.sprite = data.itemIcon;

        if (showcase != null) showcase.Show(itemObj);

        popupPanel.SetActive(true);
    }

    public void OnClickYes()
    {
        if (choiceMade) return;
        choiceMade = true;

        // 1. 인벤토리에 데이터 추가
        InventorySystem.Instance.AddItemData(currentItemData);
        if (SoundManager.Instance != null) SoundManager.Instance.PlayItemGet(); // 획득음 (스륵)

        // 2. [추가] 먹은 아이템 기록!
        InventorySystem.Instance.AddCollectedItem(currentItemData.itemId);

        // 3. 씬의 아이템 오브젝트 연출 후 삭제 → 끝나면 혼잣말(pickupMessage) 출력
        string message = currentItemData.pickupMessage;
        // 마지막 쪽지를 주웠으면 "더 있다" 대신 합치기 힌트
        if (currentItemData.itemId.StartsWith("Note-") && InventorySystem.Instance.GetNoteCount() >= 4)
            message = allNotesMessage;
        if (showcase != null)
        {
            // 화면 중앙에서 살짝 떠올랐다가 사라짐 (삭제는 ItemShowcase가 처리)
            showcase.Collect(() => ShowPickupMessage(message));
        }
        else if (currentItemObject != null)
        {
            if (currentItemObject.TryGetComponent<ItemChecker>(out var checker))
            {
                checker.CollectAndDestroy();
            }
            else
            {
                Destroy(currentItemObject);
            }
        }
        if (showcase == null) ShowPickupMessage(message);

        ClosePopup();
    }

    [Tooltip("주웠을 때 혼잣말이 떠 있는 시간 (초)")]
    public float pickupMessageDuration = 3f;
    [Tooltip("쪽지 4개를 다 모았을 때 띄울 혼잣말")]
    [TextArea(1, 3)] public string allNotesMessage = "'쪽지를 전부 모았어. 메모에서 하나로 합쳐볼까?'";

    private void ShowPickupMessage(string message)
    {
        if (string.IsNullOrEmpty(message) || DialogueManager.Instance == null) return;
        DialogueManager.Instance.ShowTimedText(message, pickupMessageDuration, "{PLAYER}");
    }

    public void OnClickNo()
    {
        // 아이템을 원래 자리로 돌려보내고, 팝업도 애니메이션과 함께 닫기
        if (!choiceMade)
        {
            choiceMade = true;
            if (showcase != null) showcase.Return();
        }
        ClosePopup();
    }

    private void ClosePopup()
    {
        // popupPanel에 붙어있는 UIAnimationManager를 찾습니다.
        UIAnimationManager anim = popupPanel.GetComponent<UIAnimationManager>();

        if (anim != null)
        {
            anim.ClosePopup();
        }
        else
        {
            // 애니메이션 스크립트가 없다면 그냥 즉시 끄기
            popupPanel.SetActive(false);
        }
    }
}