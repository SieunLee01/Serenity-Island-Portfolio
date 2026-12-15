using UnityEngine;

public class QuitGameButton : MonoBehaviour
{
    // 버튼의 On Click() 이벤트에 연결할 함수입니다.
    public void QuitGame()
    {
        Debug.Log("게임 종료 버튼이 클릭되었습니다.");

#if UNITY_EDITOR
        // 1. 유니티 에디터에서 플레이 중일 때 종료 처리
        UnityEditor.EditorApplication.isPlaying = false;
#else
        // 2. 실제 빌드된 게임(PC, 모바일 등)에서 완전 종료 처리
        Application.Quit();
#endif
    }
}