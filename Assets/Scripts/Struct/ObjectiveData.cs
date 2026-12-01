using UnityEngine;

[System.Serializable]
public struct ObjectiveData
{
    [SerializeField] private LevelObjectiveType _type;
    [SerializeField, Min(1)] private int _targetCount;

    public LevelObjectiveType Type => _type;
    public int TargetCount => _targetCount;
}