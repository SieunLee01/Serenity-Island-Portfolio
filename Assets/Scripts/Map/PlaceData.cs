using UnityEngine;

[CreateAssetMenu(fileName = "New Place", menuName = "Map/Place Data")]
public class PlaceData : ScriptableObject
{
    public string placeName;         
    [TextArea(3, 5)]
    public string placeDescription;  
    public Sprite placeThumbnail;  

    // 이동할 씬 이름 !!
    public string targetSceneName;   
}