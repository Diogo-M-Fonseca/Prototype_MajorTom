using System.Collections.Generic;
using UnityEngine;

public class ProgressSaver : MonoBehaviour
{
    private readonly List<ISaveParticipant> _participants = new List<ISaveParticipant>();
    private bool _dirty;
    private bool _ready;

    private void Awake()
    {
        GetComponentsInChildren(true, _participants);
    }

    private void Start()
    {
        Debug.Log("[ProgressSaver] A arrancar com " + _participants.Count + " sistemas. Save em: " + SaveStore.FilePath);

        // Start (e não Awake) para garantir que todos os sistemas já se inicializaram.
        if (SaveStore.TryLoad(out SaveData data))
        {
            foreach (ISaveParticipant p in _participants)
            {
                try
                {
                    p.Restore(data);
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[ProgressSaver] Falha a repor " + p.GetType().Name + ": " + e);
                }
            }
        }

        _ready = true;
        foreach (ISaveParticipant p in _participants)
            p.OnChanged += MarkDirty;

        if (!SaveStore.Exists)
            WriteNow();
    }

    private void OnDestroy()
    {
        foreach (ISaveParticipant p in _participants)
            p.OnChanged -= MarkDirty;
    }

    private void LateUpdate()
    {
        if (_dirty)
            WriteNow();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && _ready)
            WriteNow();
    }

    private void OnApplicationQuit()
    {
        if (_ready)
            WriteNow();
    }

    /// <summary>
    /// Grava já, sem esperar pelo fim do frame (usado antes de mudar de cena).
    /// </summary>
    public void SaveNow()
    {
        WriteNow();
    }

    private void MarkDirty()
    {
        _dirty = true;
    }

    private void WriteNow()
    {
        SaveData data = new SaveData();
        foreach (ISaveParticipant p in _participants)
        {
            // Um sistema com erro não pode impedir os outros de gravarem.
            try
            {
                p.Capture(data);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[ProgressSaver] Falha a gravar " + p.GetType().Name + ": " + e);
            }
        }

        SaveStore.Save(data);
        _dirty = false;
    }
}