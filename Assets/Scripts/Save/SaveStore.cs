using System;
using System.IO;
using UnityEngine;

public static class SaveStore
{
    private const string FileName = "progress.json";

    private static string Path => System.IO.Path.Combine(Application.persistentDataPath, FileName);

    /// <summary>
    /// Caminho completo do ficheiro de save.
    /// </summary>
    public static string FilePath => Path;

    public static bool Exists => File.Exists(Path) || File.Exists(Path + ".bak");

    public static bool TryLoad(out SaveData data)
    {
        data = null;
        if (TryRead(Path, out data))
            return true;

        // Save principal em falta ou corrompido: tenta a cópia de segurança.
        if (TryRead(Path + ".bak", out data))
        {
            Debug.LogWarning("[SaveStore] Save principal inválido, a usar a cópia .bak.");
            return true;
        }
        return false;
    }

    public static void Save(SaveData data)
    {
        try
        {
            string tmp = Path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(data, true));

            if (File.Exists(Path))
                File.Replace(tmp, Path, Path + ".bak");
            else
                File.Move(tmp, Path);

            Debug.Log("[SaveStore] Gravado: " + Path);
        }
        catch (Exception e)
        {
            Debug.LogError("[SaveStore] Falha a gravar: " + e.Message);
        }
    }

    /// <summary>
    /// Apaga o progresso (novo jogo).
    /// </summary>
    public static void Delete()
    {
        foreach (string p in new[] { Path, Path + ".bak", Path + ".tmp" })
        {
            if (File.Exists(p))
                File.Delete(p);
        }
    }

    private static bool TryRead(string path, out SaveData data)
    {
        data = null;
        try
        {
            if (!File.Exists(path))
                return false;

            data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            return data != null;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SaveStore] Não consegui ler " + path + ": " + e.Message);
            return false;
        }
    }
}