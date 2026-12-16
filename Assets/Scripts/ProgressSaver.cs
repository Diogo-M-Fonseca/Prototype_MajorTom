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
        // Start (e não Awake) para garantir que todos os sistemas já se inicializaram.
        if (SaveStore.TryLoad(out SaveData data))
        {
            foreach (ISaveParticipant p in _participants)
                p.Restore(data);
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

    private void MarkDirty()
    {
        _dirty = true;
    }

    private void WriteNow()
    {
        SaveData data = new SaveData();
        foreach (ISaveParticipant p in _participants)
            p.Capture(data);

        SaveStore.Save(data);
        _dirty = false;
    }
}