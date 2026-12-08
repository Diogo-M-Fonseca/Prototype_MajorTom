using System;
using UnityEngine;

public abstract class Objective : MonoBehaviour
{
    [Tooltip("Texto mostrado no HUD. {0} = progresso, {1} = objetivo.")]
    [SerializeField] private string _format = "{0}/{1}";

    /// <summary>
    /// Progresso atual.
    /// </summary>
    public int Progress { get; private set; }

    /// <summary>
    /// Valor a atingir. Zero enquanto ainda não for conhecido.
    /// </summary>
    public int Target { get; private set; }

    public bool IsActive { get; private set; }
    public bool IsComplete { get; private set; }

    /// <summary>
    /// Alvo a marcar no radar como objetivo, ou null se não houver.
    /// </summary>
    public virtual Transform RadarTarget => null;

    /// <summary>
    /// Texto do HUD já formatado.
    /// </summary>
    public string Label => string.Format(_format, Progress, TargetText);

    protected virtual string TargetText => Target.ToString();

    /// <summary>
    /// Disparado quando o progresso, o alvo ou o estado mudam.
    /// </summary>
    public event Action OnChanged;

    public void Activate()
    {
        if (IsActive || IsComplete)
            return;

        IsActive = true;
        OnActivated();
        OnChanged?.Invoke();
    }

    protected abstract void OnActivated();

    protected virtual void OnDeactivated() { }

    protected void SetTarget(int target)
    {
        Target = Mathf.Max(0, target);

        if (Target > 0 && Progress >= Target)
            Finish();
        else
            OnChanged?.Invoke();
    }

    protected void AddProgress(int amount)
    {
        if (!IsActive || amount <= 0)
            return;

        Progress += amount;

        if (Target > 0)
            Progress = Mathf.Min(Progress, Target);

        if (Target > 0 && Progress >= Target)
            Finish();
        else
            OnChanged?.Invoke();
    }

    /// <summary>
    /// Conclui o objetivo já, mesmo sem o alvo ter sido atingido.
    /// </summary>
    protected void Complete()
    {
        if (IsComplete)
            return;

        if (Target > 0)
            Progress = Target;

        Finish();
    }

    private void Finish()
    {
        if (IsComplete)
            return;

        IsComplete = true;
        IsActive = false;
        OnDeactivated();
        OnChanged?.Invoke();
    }
}