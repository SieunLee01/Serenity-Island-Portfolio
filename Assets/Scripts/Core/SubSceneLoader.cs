using UnityEngine;
using UnityEngine.SceneManagement;

public class SubSceneLoader : MonoBehaviour
{
    public string subScene;

    // 씬 시작 시 UI-Tablet 등 공용 서브 씬을 Additive로 함께 로드
    void Start()
    {
        SceneManager.LoadScene(subScene, LoadSceneMode.Additive);
    }
}
