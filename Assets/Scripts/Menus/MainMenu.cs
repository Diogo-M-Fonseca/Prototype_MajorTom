using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField]
    private string _sceneToLoad;

    private void Start()
    {
        Time.timeScale = 1f;
    }

    public void PlayGame()
    {
        SceneManager.LoadScene(_sceneToLoad);
    }

    public void Exit()
    {
        Application.Quit();
    }
}
