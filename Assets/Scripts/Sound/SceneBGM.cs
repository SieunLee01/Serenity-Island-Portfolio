using UnityEngine;

public class SceneBGM : MonoBehaviour
{
    [SerializeField] private AudioClip sceneBgmClip;
    [SerializeField] private bool fadeTransition = true;

    private void Start()
    {
        if (SoundManager.Instance != null && sceneBgmClip != null)
        {
            SoundManager.Instance.PlayBGM(sceneBgmClip, fadeTransition);
        }
    }
}