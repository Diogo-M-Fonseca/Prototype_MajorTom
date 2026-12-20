using UnityEngine;

[CreateAssetMenu(fileName = "NewMissionReward", menuName = "Game/Levels/Mission Reward")]
public class MissionRewardData : ScriptableObject
{
    [Tooltip("Dinheiro recebido ao ganhar a missão.")]
    [SerializeField, Min(0)] private int _money = 100;

    [Tooltip("Recursos recebidos ao ganhar a missão.")]
    [SerializeField, Min(0)] private int _resources = 50;

    [Tooltip("Parte da recompensa recebida ao perder (0 = nada, 1 = tudo).")]
    [SerializeField, Range(0f, 1f)] private float _defeatFraction;

    public int Money => _money;
    public int Resources => _resources;
    public float DefeatFraction => _defeatFraction;
}