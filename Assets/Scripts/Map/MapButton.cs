using UnityEngine;

public class MapButton : MonoBehaviour
{
    [Header("이 버튼이 담당할 장소 데이터를 넣어주세요")]
    public PlaceData placeData;

    
    public void OnClickPlaceButton()
    {
        if (placeData == null)
        {
            Debug.LogWarning($"{gameObject.name}에 PlaceData가 연결되지 않았습니다!");
            return;
        }

        // 맵 매니저 에게 명령
        if (MapManager.Instance != null)
        {
            MapManager.Instance.OpenPlacePopup(placeData);
        }
    }
}