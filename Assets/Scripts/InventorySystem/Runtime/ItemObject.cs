using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 씬에 배치된 획득 가능한 아이템의 데이터.
/// 클릭 처리는 InspectCameraController가 전담한다 (가구를 확대한 상태에서 Item 레이어 레이캐스트로 클릭).
/// 아래 "화면 중앙 연출" 값은 ItemShowcase(PopupManager)의 기본값에 곱해지는 아이템별 조절값이다.
/// </summary>
public class ItemObject : MonoBehaviour
{
    public ItemData itemData; // 이 아이템이 가질 데이터 연결

    [Header("화면 중앙 연출 (아이템별 조절, 1 = 기본값 그대로)")]
    [Tooltip("중앙에 떠 있을 때 이 아이템만 크기 배율 (2 = 두 배 크게). 이펙트 크기는 바뀌지 않습니다.")]
    [Min(0.01f)] public float showcaseSize = 1f;

    [Tooltip("위아래 바운스 높이 배율 (0 = 움직임 없음)")]
    [FormerlySerializedAs("showcaseBob")]
    [Min(0f)] public float showcaseBounce = 1f;

    [Tooltip("뒤 강조 이펙트 크기 배율")]
    [Min(0f)] public float showcaseEffectSize = 1f;

    [Header("클릭 시 숨길 오브젝트")]
    [Tooltip("자식의 파티클 이펙트는 자동으로 숨깁니다. 그 외에 숨기고 싶은 오브젝트(빛, 스프라이트 등)가 있으면 여기에 넣으세요. 아니오를 누르면 다시 켜집니다.")]
    public List<GameObject> hideWhileShowcasing = new List<GameObject>();
}
