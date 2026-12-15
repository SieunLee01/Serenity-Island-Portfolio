using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class AffectionUI : MonoBehaviour
{
    public CharacterData character;
    public List<Image> affectionSegments;

    void Update()
    {
        if (character == null) return;

        // 점수만큼만 네모를 켜고, 나머지는 끕니다
        for (int i = 0; i < affectionSegments.Count; i++)
        {
            // i가 점수보다 작으면 활성화(true), 아니면 비활성화(false)
            bool isVisible = (i < character.AffectionScore);

            // 네모의 게임 오브젝트를 켜거나 끕니다
            affectionSegments[i].gameObject.SetActive(isVisible);
        }
    }
}