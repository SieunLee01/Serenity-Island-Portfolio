using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 캐릭터 설정 데이터 (에셋).
/// 에셋에는 "시작 호감도"만 저장하고, 플레이 중 바뀌는 현재 호감도는 메모리에만 둔다.
/// (ScriptableObject 값을 직접 바꾸면 에디터에서 플레이를 멈춰도 값이 남고, 저장 시 파일까지 바뀌기 때문)
/// </summary>
[CreateAssetMenu(fileName = "New Character", menuName = "Affection/Character Data")]
public class CharacterData : ScriptableObject
{
    /// <summary>캐릭터 데이터 에셋이 들어 있는 Resources 하위 폴더</summary>
    public const string ResourcesFolder = "C-DataFiles";

    public string characterName;

    [Tooltip("새 게임 시작 시 호감도")]
    [FormerlySerializedAs("affectionScore")]
    [SerializeField] private int startingAffection = 4;

    [Tooltip("최대 호감도")]
    public int maxAffection = 10;

    // 플레이 중 현재 호감도 (저장되지 않음)
    [System.NonSerialized] private int currentAffection;

    public int AffectionScore => currentAffection;

    private void OnEnable() => ResetAffection();

    // 도메인 리로드를 끈 설정(Enter Play Mode Options)에서도 플레이 시작마다 초기화되도록
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAllOnPlay()
    {
        foreach (CharacterData data in Resources.FindObjectsOfTypeAll<CharacterData>())
            data.ResetAffection();
    }

    public void AddAffection(int amount)
    {
        currentAffection = Mathf.Clamp(currentAffection + amount, 0, maxAffection);
    }

    /// <summary>이어하기: 저장된 호감도로 설정</summary>
    public void SetAffection(int value)
    {
        currentAffection = Mathf.Clamp(value, 0, maxAffection);
    }

    /// <summary>현재 호감도를 시작값으로 되돌린다 (새 회차 시작 시 GameSession.ResetAll에서 호출)</summary>
    public void ResetAffection()
    {
        currentAffection = Mathf.Clamp(startingAffection, 0, maxAffection);
    }
}
