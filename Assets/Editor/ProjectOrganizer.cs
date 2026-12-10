using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Tools > Project Organizer
// Verifica os scripts do projeto contra o mapa de sistemas (Layout, mais abaixo) e mostra:
//   - scripts fora da pasta do seu sistema (com botao para mover; o GUID mantem-se, por isso as referencias nao se perdem)
//   - scripts que nao estao no mapa
//   - scripts obsoletos que ainda existem (e que assets ainda os usam)
//   - scripts com "using UnityEditor" fora de uma pasta Editor
//   - nomes duplicados, scripts esperados que nao existem e pastas vazias
// Este ficheiro tem de ficar numa pasta Editor (ex.: Assets/Scripts/Editor/Tools).
public class ProjectOrganizer : EditorWindow
{
    private enum EntryStatus
    {
        Ok,
        Misplaced,
        Unmapped,
        Obsolete
    }

    private class Entry
    {
        public string Name;
        public string Path;
        public string ExpectedFolder;
        public EntryStatus Status;
        public bool UsesEditorApi;
        public bool InEditorFolder;
        public bool GuardedByDefine;
        public List<string> Usages;
    }

    private const string DefaultRoot = "Assets/Scripts";

    // Scripts que o novo sistema substitui. Devem ser apagados depois de migrares prefabs e cenas.
    private static readonly string[] ObsoleteScripts =
    {
        "GunController", "GunData", "WeaponContext", "WeaponManager", "WeaponController", "WeaponSlotInput",
        "ObjectiveData", "LevelObjectiveType", "LevelConfig"
    };

    // Mapa script -> pasta (relativa a pasta de scripts). Para mudar a organizacao, edita so esta tabela.
    private static readonly Dictionary<string, string> Layout = BuildLayout();

    private string _root = DefaultRoot;
    private List<Entry> _entries;
    private List<string> _missing = new List<string>();
    private List<string> _duplicates = new List<string>();
    private List<string> _emptyFolders = new List<string>();
    private Vector2 _scroll;

    private bool _showMisplaced = true;
    private bool _showUnmapped = true;
    private bool _showObsolete = true;
    private bool _showEditor = true;
    private bool _showDuplicates = true;
    private bool _showMissing;
    private bool _showEmpty = true;

    [MenuItem("Tools/Project Organizer")]
    public static void Open()
    {
        ProjectOrganizer window = GetWindow<ProjectOrganizer>("Project Organizer");
        window.minSize = new Vector2(520f, 400f);
    }

    private static Dictionary<string, string> BuildLayout()
    {
        Dictionary<string, string> map = new Dictionary<string, string>();

        void Add(string folder, params string[] scripts)
        {
            foreach (string script in scripts)
                map[script] = folder;
        }

        Add("Core", "GameSettings", "CheatManager", "ProjectInput", "IDamageable", "ArtScene");

        Add("Ship", "SpaceshipController", "ShipInputAdapter", "ShipStats", "ShipBoost", "ShipEngineAudioSource",
            "ShipMovementVelocity", "FlightMode", "PlayerHealth", "PlayerShield", "HitFlash", "HealthUI",
            "CameraFollow", "CameraBoostEffect");

        Add("Weapons", "WeaponSystem", "WeaponMount", "Weapon", "WeaponData", "PlayerWeaponInput", "GunAimer",
            "WeaponStats", "WeaponStatKey", "WeaponModifier", "ModifierOperation", "WeaponUpgrade",
            "Projectile", "ProjectilePool", "LaserBeam", "AmmoUI", "WeaponHeatUI");
        Add("Weapons/Behaviours", "WeaponBehaviour", "ProjectileWeaponBehaviour", "LaserWeaponBehaviour");
        Add("Weapons/Limiters", "WeaponLimiter", "HeatLimiter", "AmmoLimiter");

        Add("Aiming", "AimAssist", "AimLockTarget", "AimPositioner", "LeadSolver", "TargetAim", "TargetInfo",
            "TargetLockSystem", "TargetLockUI", "TargetTracker", "IAimLockable");

        Add("AI/FSM", "AIFSM", "AIState", "AIGunTrigger", "StateCondition", "StateContext", "StateTransition",
            "ComparisonMode", "HealthCondition", "RandomChanceCondition", "RecentlyDamagedCondition",
            "StateTimeUpCondition", "AimedAtCondition", "TargetAngleCondition", "TargetDistanceCondition");
        Add("AI/Steering", "SteeringAgent", "SteeringBehaviour", "SteeringContext", "BehaviourProfile",
            "MovementProfile", "Neighbourhood", "Flock", "AimLeadBehaviour", "AlignmentBehaviour",
            "AvoidObstaclesBehaviour", "CohesionBehaviour", "EvadeBehaviour", "FleeTargetBehaviour",
            "OrbitTargetBehaviour", "PursueTargetBehaviour", "SeparationBehaviour", "WanderBehaviour");

        Add("Enemies", "EnemyHealth", "EnemySpawner");

        Add("Resources", "ResourceCollector", "ResourceDelivery", "ResourcePickup", "ResourcePlanet",
            "ResourcePlanetPrompt", "PlanetPromptView", "SatelliteRing", "SatelliteRingTrigger",
            "Asteroid", "AsteroidField", "AsteroidPool");

        Add("Level", "LevelManager", "LevelObjectiveManager", "Objective", "ObjectiveStage", "KillCountMode",
            "CollectResourcesObjective", "KillEnemiesObjective", "ObjectiveUI", "ScoreManager", "ScoreUI");

        Add("UI", "MainMenu", "SettingsUI", "RadarUI", "RadarBlip", "RadarBlipStyle", "RadarTarget");

        Add("Editor/GameTools", "GameTools", "GameToolsShared");
        Add("Editor/Tools", "ProjectOrganizer");

        return map;
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(4f);
        _root = EditorGUILayout.TextField("Pasta de scripts", _root);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Verificar", GUILayout.Height(26f)))
                Scan();

            using (new EditorGUI.DisabledScope(_entries == null))
            {
                if (GUILayout.Button("Copiar relatorio", GUILayout.Height(26f)))
                    EditorGUIUtility.systemCopyBuffer = BuildReport();
            }
        }

        if (_entries == null)
        {
            EditorGUILayout.HelpBox(
                "Carrega em Verificar. Antes de mover scripts faz commit: as pastas mudam, os GUIDs nao.",
                MessageType.Info);
            return;
        }

        List<Entry> misplaced = _entries.Where(e => e.Status == EntryStatus.Misplaced).ToList();
        List<Entry> unmapped = _entries.Where(e => e.Status == EntryStatus.Unmapped).ToList();
        List<Entry> obsolete = _entries.Where(e => e.Status == EntryStatus.Obsolete).ToList();
        List<Entry> editorOutside = _entries.Where(e => e.UsesEditorApi && !e.InEditorFolder && !e.GuardedByDefine).ToList();

        int ok = _entries.Count(e => e.Status == EntryStatus.Ok);
        EditorGUILayout.HelpBox(
            $"{_entries.Count} scripts: {ok} no sitio, {misplaced.Count} fora do sitio, {unmapped.Count} sem regra, " +
            $"{obsolete.Count} obsoletos, {editorOutside.Count} com UnityEditor fora de Editor.",
            misplaced.Count + unmapped.Count + obsolete.Count + editorOutside.Count == 0
                ? MessageType.Info
                : MessageType.Warning);

        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        if (Section(ref _showMisplaced, "Fora do sitio", misplaced.Count))
        {
            if (misplaced.Count > 0 && GUILayout.Button("Mover todos para o sitio certo"))
                MoveEntries(misplaced);

            foreach (Entry entry in misplaced)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(entry.Name, GUILayout.Width(220f));
                    EditorGUILayout.LabelField($"{FolderOf(entry.Path)}  ->  {entry.ExpectedFolder}", EditorStyles.miniLabel);

                    if (GUILayout.Button("Ver", GUILayout.Width(40f)))
                        Ping(entry.Path);

                    if (GUILayout.Button("Mover", GUILayout.Width(60f)))
                        MoveEntries(new List<Entry> { entry });
                }
            }
        }

        if (Section(ref _showUnmapped, "Sem regra no mapa (Layout)", unmapped.Count))
        {
            if (unmapped.Count > 0)
                EditorGUILayout.HelpBox("Estes scripts nao estao na tabela. Acrescenta-os em BuildLayout() deste ficheiro.", MessageType.None);

            foreach (Entry entry in unmapped)
                DrawSimpleRow(entry, FolderOf(entry.Path));
        }

        if (Section(ref _showObsolete, "Obsoletos (substituidos pelos sistemas novos)", obsolete.Count))
        {
            if (obsolete.Count > 0 && GUILayout.Button("Procurar prefabs, cenas e assets que ainda os usam"))
                FindUsages(obsolete);

            foreach (Entry entry in obsolete)
            {
                DrawSimpleRow(entry, entry.Usages == null ? "usos: por verificar"
                    : entry.Usages.Count == 0 ? "sem usos, pode apagar" : $"usado em {entry.Usages.Count} asset(s)");

                if (entry.Usages != null)
                {
                    foreach (string usage in entry.Usages)
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            GUILayout.Space(24f);
                            EditorGUILayout.LabelField(usage, EditorStyles.miniLabel);

                            if (GUILayout.Button("Ver", GUILayout.Width(40f)))
                                Ping(usage);
                        }
                    }
                }
            }
        }

        if (Section(ref _showEditor, "UnityEditor fora de uma pasta Editor (parte o build)", editorOutside.Count))
        {
            foreach (Entry entry in editorOutside)
                DrawSimpleRow(entry, FolderOf(entry.Path));
        }

        if (Section(ref _showDuplicates, "Nomes duplicados", _duplicates.Count))
        {
            foreach (string duplicate in _duplicates)
                EditorGUILayout.LabelField(duplicate, EditorStyles.miniLabel);
        }

        if (Section(ref _showMissing, "Esperados e nao encontrados", _missing.Count))
        {
            foreach (string name in _missing)
                EditorGUILayout.LabelField($"{name}   (esperado em {_root}/{Layout[name]})", EditorStyles.miniLabel);
        }

        if (Section(ref _showEmpty, "Pastas vazias", _emptyFolders.Count))
        {
            if (_emptyFolders.Count > 0 && GUILayout.Button("Apagar pastas vazias"))
                DeleteEmptyFolders();

            foreach (string folder in _emptyFolders)
                EditorGUILayout.LabelField(folder, EditorStyles.miniLabel);
        }

        EditorGUILayout.EndScrollView();
    }

    private static bool Section(ref bool open, string title, int count)
    {
        open = EditorGUILayout.BeginFoldoutHeaderGroup(open, $"{title} ({count})");
        EditorGUILayout.EndFoldoutHeaderGroup();
        return open && count > 0;
    }

    private static void DrawSimpleRow(Entry entry, string detail)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField(entry.Name, GUILayout.Width(220f));
            EditorGUILayout.LabelField(detail, EditorStyles.miniLabel);

            if (GUILayout.Button("Ver", GUILayout.Width(40f)))
                Ping(entry.Path);
        }
    }

    private void Scan()
    {
        _root = _root.Replace('\\', '/').TrimEnd('/');

        if (!AssetDatabase.IsValidFolder(_root))
        {
            EditorUtility.DisplayDialog("Project Organizer", $"A pasta '{_root}' nao existe.", "OK");
            _entries = null;
            return;
        }

        _entries = new List<Entry>();
        HashSet<string> obsolete = new HashSet<string>(ObsoleteScripts);

        foreach (string guid in AssetDatabase.FindAssets("t:MonoScript", new[] { _root }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (!path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
                continue;

            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            string text = SafeRead(path);

            Entry entry = new Entry
            {
                Name = name,
                Path = path,
                UsesEditorApi = text.Contains("using UnityEditor"),
                InEditorFolder = path.Contains("/Editor/"),
                GuardedByDefine = text.Contains("#if UNITY_EDITOR")
            };

            if (obsolete.Contains(name))
            {
                entry.Status = EntryStatus.Obsolete;
            }
            else if (Layout.TryGetValue(name, out string folder))
            {
                entry.ExpectedFolder = $"{_root}/{folder}";
                entry.Status = FolderOf(path) == entry.ExpectedFolder ? EntryStatus.Ok : EntryStatus.Misplaced;
            }
            else
            {
                entry.Status = EntryStatus.Unmapped;
            }

            _entries.Add(entry);
        }

        _entries = _entries.OrderBy(e => e.Name).ToList();

        _duplicates = _entries
            .GroupBy(e => e.Name)
            .Where(g => g.Count() > 1)
            .Select(g => $"{g.Key}: {string.Join(", ", g.Select(e => e.Path))}")
            .ToList();

        HashSet<string> found = new HashSet<string>(_entries.Select(e => e.Name));
        _missing = Layout.Keys.Where(k => !found.Contains(k)).OrderBy(k => k).ToList();

        FindEmptyFolders();
        Repaint();
    }

    private void MoveEntries(List<Entry> entries)
    {
        if (entries.Count > 1 && !EditorUtility.DisplayDialog("Project Organizer",
                $"Mover {entries.Count} scripts? Os GUIDs mantem-se, por isso prefabs e cenas continuam a funcionar.",
                "Mover", "Cancelar"))
            return;

        // As pastas tem de ser criadas antes do StartAssetEditing: dentro do bloco ainda nao entram na base de dados.
        foreach (Entry entry in entries)
            EnsureFolder(entry.ExpectedFolder);

        AssetDatabase.StartAssetEditing();

        try
        {
            foreach (Entry entry in entries)
            {
                string target = $"{entry.ExpectedFolder}/{System.IO.Path.GetFileName(entry.Path)}";
                string error = AssetDatabase.MoveAsset(entry.Path, target);

                if (!string.IsNullOrEmpty(error))
                    Debug.LogError($"Project Organizer: nao consegui mover '{entry.Path}': {error}");
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Scan();
    }

    private void FindUsages(List<Entry> obsolete)
    {
        foreach (Entry entry in obsolete)
            entry.Usages = new List<string>();

        Dictionary<string, Entry> byGuid = obsolete.ToDictionary(e => AssetDatabase.AssetPathToGUID(e.Path));
        string[] extensions = { ".prefab", ".unity", ".asset", ".controller", ".anim", ".mat" };

        string[] files = Directory.GetFiles("Assets", "*.*", SearchOption.AllDirectories)
            .Where(f => extensions.Contains(System.IO.Path.GetExtension(f).ToLowerInvariant()))
            .ToArray();

        try
        {
            for (int i = 0; i < files.Length; i++)
            {
                if (i % 50 == 0 && EditorUtility.DisplayCancelableProgressBar("Project Organizer", files[i], (float)i / files.Length))
                    break;

                FileInfo info = new FileInfo(files[i]);

                if (info.Length > 50 * 1024 * 1024)
                    continue;

                string text = SafeRead(files[i]);

                if (!text.StartsWith("%YAML"))
                    continue;

                foreach (KeyValuePair<string, Entry> pair in byGuid)
                {
                    if (text.Contains(pair.Key))
                        pair.Value.Usages.Add(files[i].Replace('\\', '/'));
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        Repaint();
    }

    private void FindEmptyFolders()
    {
        _emptyFolders = new List<string>();

        foreach (string directory in Directory.GetDirectories(_root, "*", SearchOption.AllDirectories))
        {
            bool hasContent = Directory.GetFiles(directory, "*", SearchOption.AllDirectories)
                .Any(f => !f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase));

            if (!hasContent)
                _emptyFolders.Add(directory.Replace('\\', '/'));
        }

        // Pastas mais fundas primeiro, para apagar de dentro para fora.
        _emptyFolders = _emptyFolders.OrderByDescending(f => f.Length).ToList();
    }

    private void DeleteEmptyFolders()
    {
        foreach (string folder in _emptyFolders)
            AssetDatabase.DeleteAsset(folder);

        AssetDatabase.Refresh();
        Scan();
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;

        string parent = FolderOf(folder);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
    }

    private static string FolderOf(string path)
    {
        return System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/') ?? string.Empty;
    }

    private static string SafeRead(string path)
    {
        try
        {
            return File.ReadAllText(path);
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    private static void Ping(string path)
    {
        UnityEngine.Object asset = AssetDatabase.LoadMainAssetAtPath(path);

        if (asset != null)
        {
            EditorGUIUtility.PingObject(asset);
            Selection.activeObject = asset;
        }
    }

    private string BuildReport()
    {
        StringBuilder report = new StringBuilder();
        report.AppendLine($"Project Organizer: {_entries.Count} scripts em {_root}");

        foreach (Entry entry in _entries.Where(e => e.Status == EntryStatus.Misplaced))
            report.AppendLine($"FORA DO SITIO  {entry.Path} -> {entry.ExpectedFolder}");

        foreach (Entry entry in _entries.Where(e => e.Status == EntryStatus.Unmapped))
            report.AppendLine($"SEM REGRA      {entry.Path}");

        foreach (Entry entry in _entries.Where(e => e.Status == EntryStatus.Obsolete))
            report.AppendLine($"OBSOLETO       {entry.Path}");

        foreach (Entry entry in _entries.Where(e => e.UsesEditorApi && !e.InEditorFolder && !e.GuardedByDefine))
            report.AppendLine($"UNITYEDITOR    {entry.Path}");

        foreach (string duplicate in _duplicates)
            report.AppendLine($"DUPLICADO      {duplicate}");

        foreach (string name in _missing)
            report.AppendLine($"EM FALTA       {name}");

        return report.ToString();
    }
}
