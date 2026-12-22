using UnityEngine;

public class CameraBind : MonoBehaviour
{
    private Camera _camera;

    private void Start()
    {
        _camera = FindAnyObjectByType<Camera>();
    }

    private void Update()
    {
        transform.position = _camera.transform.position;
    }
}
