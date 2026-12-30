using UnityEngine;

public class MusicPlayer : MonoBehaviour
{
    [Tooltip("Música desta cena. Vazio = silêncio.")]
    [SerializeField] private AudioClip _music;

    [Tooltip("Duração da transição, em segundos.")]
    [SerializeField, Min(0f)] private float _fadeSeconds = 1f;

    /// <summary>
    /// Pede a música.
    /// </summary>
    private void Start()
    {
        GameAudio.PlayMusic(_music, _fadeSeconds);
    }
}
