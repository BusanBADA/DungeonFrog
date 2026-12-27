using System.Collections;
using UnityEngine;

public class MainMenu : MonoBehaviour
{
    private const float QuitSoundDelay = 0.2f;

    public void OnClickPlay()
    {
        // Play는 세이브 파일 없이 처음부터 시작한다.
        SaveSystem.StartWithoutSave();
        LoadingScreen.Load("Dungeon");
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
