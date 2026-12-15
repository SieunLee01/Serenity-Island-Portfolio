using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour
{
    [SerializeField] private AudioClip customClip; // 비워두면 기본 buttonClickClip 재생

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(() =>
        {
            if (SoundManager.Instance == null) return;
            if (customClip != null) SoundManager.Instance.PlaySFX(customClip);
            else SoundManager.Instance.PlayButtonClick();
        });
    }
}