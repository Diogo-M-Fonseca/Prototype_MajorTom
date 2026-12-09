using System;
using System.Collections.Generic;

public class WeaponStats
{
    private readonly float[] _values = new float[Enum.GetValues(typeof(WeaponStatKey)).Length];

    public float Get(WeaponStatKey key)
    {
        return _values[(int)key];
    }

    public void Set(WeaponStatKey key, float value)
    {
        _values[(int)key] = value;
    }

    public void Apply(IReadOnlyList<WeaponModifier> modifiers)
    {
        if (modifiers == null)
            return;

        int count = _values.Length;
        float[] added = new float[count];
        float[] multiplied = new float[count];

        for (int i = 0; i < count; i++)
            multiplied[i] = 1f;

        foreach (WeaponModifier modifier in modifiers)
        {
            int index = (int)modifier.Stat;

            if (modifier.Operation == ModifierOperation.Add)
                added[index] += modifier.Value;
            else
                multiplied[index] *= modifier.Value;
        }

        for (int i = 0; i < count; i++)
            _values[i] = (_values[i] + added[i]) * multiplied[i];
    }
}