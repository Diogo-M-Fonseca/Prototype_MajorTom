using UnityEngine;
using UnityEngine.Serialization;
using TMPro;

public class ScoreUI : MonoBehaviour
{
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private ScoreManager _scoreManager;

    private void OnEnable()
    {
        if (_scoreManager != null)
        {
            _scoreManager.OnScoreChanged += UpdateScore;
            UpdateScore(_scoreManager.CurrentScore);
        }
    }

    private void OnDisable()
    {
        if (_scoreManager != null)
        {
            _scoreManager.OnScoreChanged -= UpdateScore;
        }
    }

    private void UpdateScore(int score)
    {
        if (_scoreText != null)
        {
            _scoreText.text = $"Score: {score}";
        }
    }
}

