using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    private const float QuitSoundDelay = 0.2f;

    public void OnClickPlay()
    {
        // GameScene이라는 이름의 씬으로 이동
        SceneManager.LoadScene("Dungeon");
    }

    public void OnClickExit()
    {
        StartCoroutine(QuitAfterSound());
    }

    private IEnumerator QuitAfterSound()
    {
        yield return new WaitForSecondsRealtime(QuitSoundDelay);

        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
