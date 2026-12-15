using UnityEngine;

public class FurnitureTarget : MonoBehaviour
{
    /// <summary>가구를 클릭해 확대했을 때 (예: 해변의 배 → ShipRepairPrompt)</summary>
    public static event System.Action<FurnitureTarget> Clicked;
    /// <summary>이미 확대한 가구를 한 번 더 클릭했을 때 (대사는 다시 안 나옴. 듣는 쪽이 있는 가구만 반응, 예: 배)</summary>
    public static event System.Action<FurnitureTarget> ClickedWhileZoomed;

    public void OnClickWhileZoomed() => ClickedWhileZoomed?.Invoke(this);

    [Header("이 가구를 클릭했을 때 카메라가 이동할 목표 설정")]
    public Vector3 targetPosition;
    public Vector3 targetRotation;

    [Header("InspectDatabase에 등록한 키 이름 (예: Desk-1, Bookshelf-1)")]
    public string inspectKey;

    // 가구 클릭 (줌인 시 실행)
    public void OnClickFurniture()
    {
        Debug.Log($"[FurnitureTarget] 가구 클릭됨! inspectKey: {inspectKey}");
        Clicked?.Invoke(this);

        if (DialogueManager.Instance == null)
        {
            Debug.LogError("[FurnitureTarget] DialogueManager.Instance가 null입니다! DG 씬에 DialogueManager가 있는지 확인하세요.");
            return;
        }

        if (string.IsNullOrEmpty(inspectKey))
        {
            Debug.LogWarning("[FurnitureTarget] inspectKey가 비어 있습니다! Inspector에서 키를 입력해 주세요.");
            return;
        }

        var inspectScript = InspectDatabase.GetInspectScript(inspectKey);
        Debug.Log($"[FurnitureTarget] 가져온 대사 개수: {inspectScript.Count}개");

        DialogueManager.Instance.StartCustomDialogue(inspectScript, isInspect: true);
    }

    // 줌아웃 (뒤로가기 버튼이나 화면 빈 곳 클릭 시 실행)
    public void OnZoomOutFurniture()
    {
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.HideInspectText();
        }
    }
}