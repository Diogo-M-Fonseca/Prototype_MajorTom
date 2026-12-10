using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class ArtScene : MonoBehaviour
{
    [SerializeField]
    private string _sceneToLoad;
    Keyboard _keyboard;

    private void Start()
    {
        _keyboard = Keyboard.current;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (_keyboard != null && _keyboard.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(_sceneToLoad);
        }
    }
}
