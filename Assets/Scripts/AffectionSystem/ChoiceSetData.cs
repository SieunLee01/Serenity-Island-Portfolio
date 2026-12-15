using UnityEngine;

// 대사 하나와 점수 하나를 커플로 묶어주는 임시 구조체입니다.
[System.Serializable]
public struct ChoiceContent
{
    [TextArea(2, 3)]
    public string choiceText;     // 버튼에 적힐 대사 내용
    public int scoreReward;       // 이 대사를 골랐을 때 줄 점수 (-1, 0, +1 등)
}

[CreateAssetMenu(fileName = "New Choice Set", menuName = "Affection/Choice Set Data")]
public class ChoiceSetData : ScriptableObject
{
    [Header("이 선택지로 호감도가 변할 캐릭터 지정")]
    public CharacterData targetCharacter;

    [Header("버튼 3개에 들어갈 대사와 점수 세트를 채워주세요 (정확히 3개 필요)")]
    public ChoiceContent[] choices = new ChoiceContent[3];
}