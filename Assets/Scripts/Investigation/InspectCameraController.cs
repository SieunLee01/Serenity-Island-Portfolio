using UnityEngine;
using UnityEngine.EventSystems;

public class InspectCameraController : MonoBehaviour
{
    [Header(" 각도 설정 (원점 기준) ")]
    public float rotateSpeed = 80f;
    public float maxLookUpAngle = 70f;
    public float maxLookDownAngle = 70f;
    public float maxLookLeftAngle = 60f;
    public float maxLookRightAngle = 60f;

    [Header(" 확대 상태 각도 미세조정 제한 ")]
    public float zoomLookLimit = 20f;   // 가구를 확대했을 때 고개를 돌릴 수 있는 최대 범위 (상하좌우)

    [Header(" 이동 및 줌 속도 ")]
    public float moveSpeed = 5f;

    [Header(" 레이어 설정 ")]
    public float clickRange = 15f;
    public LayerMask furnitureLayer;    // 가구(오브젝트) 레이어
    public LayerMask itemLayer;         // 아이템 레이어 

    private float rotationX = 0f;
    private float rotationY = 0f;

    private float startRotationY = 0f;
    private Vector3 targetPosition;
    public bool isZoomedIn = false;     // 현재 가구를 확대해서 보고 있는 상태인가?

    // 최초 원점 상태 백업 및 확대 진입 시점 백업
    private Vector3 originalBasePosition;
    private Quaternion originalBaseRotation;
    private float originalBaseRotationY;
    private float originalBaseRotationX;

    private float zoomEnterRotationX = 0f;
    private float zoomEnterRotationY = 0f;

    private float currentLerpX = 0f;
    private float currentLerpY = 0f;

    void Start()
    {
        targetPosition = transform.position;
        originalBasePosition = transform.position;
        originalBaseRotation = transform.rotation;

        Vector3 currentRotation = transform.eulerAngles;
        rotationX = ClampAngle(currentRotation.x);
        rotationY = ClampAngle(currentRotation.y);

        currentLerpX = rotationX;
        currentLerpY = rotationY;

        startRotationY = rotationY;
        originalBaseRotationY = rotationY;
        originalBaseRotationX = rotationX;

        isZoomedIn = false;
    }

    private float ClampAngle(float angle)
    {
        if (angle > 180f) angle -= 360f;
        return angle;
    }

    void Update()
    {
        // 아이템을 화면 중앙에 띄워 둔 동안에는 카메라 조작·클릭을 막습니다.
        if (ItemShowcase.IsBusy)
        {
            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * moveSpeed);
            return;
        }

        // 1. 좌클릭 입력 (가구 선택 또는 아이템 클릭)
        if (Input.GetMouseButtonDown(0))
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            HandleLeftClick();
        }

        // 2. 우클릭 입력 (원점으로 복귀)
        if (Input.GetMouseButtonDown(1))
        {
            if (isZoomedIn)
            {
                ReturnToOrigin();
            }
        }

        // 3. 키보드 회전 제어
        HandleKeyboardRotation();

        // 4. 카메라 위치와 회전 부드럽게 보간
        transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * moveSpeed);

        currentLerpX = Mathf.LerpAngle(currentLerpX, rotationX, Time.deltaTime * moveSpeed);
        currentLerpY = Mathf.LerpAngle(currentLerpY, rotationY, Time.deltaTime * moveSpeed);

        transform.rotation = Quaternion.Euler(currentLerpX, currentLerpY, 0f);
    }

    void HandleKeyboardRotation()
    {
        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");

        if (!isZoomedIn && Mathf.Abs(currentLerpY - rotationY) > 5f) return;

        rotationY += h * rotateSpeed * Time.deltaTime;
        rotationX -= v * rotateSpeed * Time.deltaTime;

        if (!isZoomedIn)
        {
            rotationX = Mathf.Clamp(rotationX, -maxLookDownAngle, maxLookUpAngle);

            float minLeft = startRotationY - maxLookLeftAngle;
            float maxRight = startRotationY + maxLookRightAngle;
            rotationY = Mathf.Clamp(rotationY, minLeft, maxRight);
        }
        else
        {
            rotationX = Mathf.Clamp(rotationX, zoomEnterRotationX - zoomLookLimit, zoomEnterRotationX + zoomLookLimit);
            rotationY = Mathf.Clamp(rotationY, zoomEnterRotationY - zoomLookLimit, zoomEnterRotationY + zoomLookLimit);
        }
    }

    void HandleLeftClick()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (!isZoomedIn)
        {
            bool isHittingFurniture = Physics.Raycast(ray, out hit, clickRange, furnitureLayer);

            if (isHittingFurniture)
            {
                FurnitureTarget target = hit.transform.GetComponentInParent<FurnitureTarget>();

                if (target != null)
                {
                    targetPosition = target.targetPosition;
                    rotationX = target.targetRotation.x;
                    rotationY = target.targetRotation.y;

                    zoomEnterRotationX = target.targetRotation.x;
                    zoomEnterRotationY = target.targetRotation.y;

                    isZoomedIn = true;
                    zoomedTarget = target;
                    Debug.Log($"[추리 카메라] '{hit.transform.name}' 확대 완료. WASD로 시야 미세조정이 가능합니다.");

                    // 가구 클릭 시 InspectDatabase 대사 연동 호출
                    target.OnClickFurniture();
                }
                else
                {
                    Debug.LogWarning($"[추리 카메라] '{hit.transform.name}'에 FurnitureTarget 스크립트가 붙어있지 않습니다!");
                }
            }
        }
        else
        {
            bool isHittingItem = Physics.Raycast(ray, out hit, clickRange, itemLayer);

            if (isHittingItem)
            {
                ItemObject itemObj = hit.transform.GetComponent<ItemObject>();
                if (itemObj != null && ItemPickupPopup.Instance != null)
                {
                    ItemPickupPopup.Instance.ShowPopup(itemObj.itemData, hit.transform.gameObject);
                    Debug.Log($"[추리 카메라] 확대 상태에서 아이템 클릭 성공: {hit.transform.name}");
                }
            }
            // 확대해 둔 가구를 다시 클릭 → 알림만 보냄 (조사 대사는 다시 나오지 않음. 예: 배 → 수리 질문 다시 띄우기)
            else if (zoomedTarget != null && Physics.Raycast(ray, out hit, clickRange, furnitureLayer)
                     && hit.transform.GetComponentInParent<FurnitureTarget>() == zoomedTarget)
            {
                zoomedTarget.OnClickWhileZoomed();
            }
        }
    }

    // 지금 확대해서 보고 있는 가구
    private FurnitureTarget zoomedTarget;

    public void ReturnToOrigin()
    {
        targetPosition = originalBasePosition;

        rotationX = originalBaseRotationX;
        rotationY = originalBaseRotationY;
        startRotationY = originalBaseRotationY;

        isZoomedIn = false;
        zoomedTarget = null;
        Debug.Log("[추리 카메라] 우클릭 입력: 최초 원점 위치로 복귀합니다.");

        // 줌아웃 시 조사 대사창 닫기
        if (DialogueManager.Instance != null)
        {
            DialogueManager.Instance.HideInspectText();
        }
    }
}