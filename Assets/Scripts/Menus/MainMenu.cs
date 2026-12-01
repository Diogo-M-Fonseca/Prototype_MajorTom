using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [SerializeField]
    private string _sceneToLoad;
    [SerializeField]
    private string artScene;

    private void Start()
    {
        Time.timeScale = 1f;
    }

    public void PlayGame()
    {
        SceneManager.LoadScene(_sceneToLoad);
    }

    public void ArtScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(artScene);
    }

    public void Exit()
    {
        Application.Quit();
    }
}
