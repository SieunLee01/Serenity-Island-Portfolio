using UnityEngine;

public class TabletTabReset : MonoBehaviour
{
    [Header("UI-Tablet 서브씬 내부 오브젝트 연결")]
    [SerializeField] private GameObject mlSel;
    [SerializeField] private GameObject momoSel;
    [SerializeField] private GameObject mapSel;

    private void OnEnable()
    {
        if (mlSel != null) mlSel.SetActive(true);
        if (momoSel != null) momoSel.SetActive(false);
        if (mapSel != null) mapSel.SetActive(false);
    }
}