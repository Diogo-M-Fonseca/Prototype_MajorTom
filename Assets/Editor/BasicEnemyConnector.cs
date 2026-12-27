using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Ferramenta de editor que verifica as ligações do BasicEnemy (dados, prefab e inimigos das cenas abertas)
/// e volta a ligar, pelo nome do asset, o que estiver vazio ou em Missing. Não altera ligações já preenchidas.
/// </summary>
public static class BasicEnemyConnector
{
    private const string Enemy = "BasicEnemy";
    private const int DefaultMaxAttackers = 2;

    private static bool _fix;
    private static int _missing;
    private static int _fixed;
    private static int _warnings;

    /// <summary>Só lista o que está por ligar.</summary>
    [MenuItem("Tools/Basic Enemy/Verificar ligações")]
    private static void Check() => Run(false);

    /// <summary>Lista e liga o que falta.</summary>
    [MenuItem("Tools/Basic Enemy/Verificar e ligar")]
    private static void CheckAndFix() => Run(true);

    /// <summary>
    /// Apaga cópias (mesmo nome e tipo) dos assets que o BasicEnemy usa. Só apaga as que nada no projeto usa,
    /// pede confirmação e envia para a reciclagem.
    /// </summary>
    [MenuItem("Tools/Basic Enemy/Apagar duplicados")]
    private static void DeleteDuplicates()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[BasicEnemy] Sai do Play Mode antes de usar a ferramenta.");
            return;
        }

        // As dependências são lidas do disco, por isso tem de estar tudo gravado.
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        AssetDatabase.SaveAssets();

        string prefab = PrefabPath();
        if (prefab == null)
        {
            Debug.LogWarning($"[BasicEnemy] Não encontrei o prefab '{Enemy}'.");
            return;
        }

        HashSet<string> used = new HashSet<string>(AssetDatabase.GetDependencies(prefab, true));
        List<string> candidates = new List<string>();

        foreach (string path in used)
        {
            ScriptableObject asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (asset == null)
                continue;

            string name = Path.GetFileNameWithoutExtension(path);
            candidates.AddRange(AssetDatabase.FindAssets($"{name} t:ScriptableObject")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p != path && !used.Contains(p) && Path.GetFileNameWithoutExtension(p) == name)
                .Where(p => Matches(AssetDatabase.LoadAssetAtPath<ScriptableObject>(p), asset.GetType().Name)));
        }

        candidates = candidates.Distinct().OrderBy(p => p).ToList();

        // Retira da lista as cópias que outra coisa (cena, prefab ou asset) ainda usa.
        string[] all = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/")).ToArray();
        bool removed = true;
        while (removed)
        {
            removed = false;
            foreach (string owner in all.Where(p => !candidates.Contains(p)))
            {
                foreach (string dependency in AssetDatabase.GetDependencies(owner, false))
                {
                    if (dependency == owner || !candidates.Remove(dependency))
                        continue;

                    removed = true;
                    Debug.LogWarning($"[BasicEnemy] Não apago '{dependency}' porque '{owner}' ainda a usa.",
                        AssetDatabase.LoadMainAssetAtPath(owner));
                }
            }
        }

        if (candidates.Count == 0)
        {
            Debug.Log("[BasicEnemy] Não há duplicados sem uso para apagar.");
            return;
        }

        string list = string.Join("\n", candidates);
        if (!EditorUtility.DisplayDialog("Apagar duplicados", "Vão para a reciclagem:\n\n" + list, "Apagar", "Cancelar"))
            return;

        foreach (string path in candidates)
        {
            if (AssetDatabase.MoveAssetToTrash(path))
                Debug.Log($"[BasicEnemy] Apagado: {path}");
            else
                Debug.LogWarning($"[BasicEnemy] Não consegui apagar: {path}");
        }
    }

    /// <summary>Percorre os dados, o prefab e as cenas abertas e escreve o resumo na consola.</summary>
    private static void Run(bool fix)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[BasicEnemy] Sai do Play Mode antes de usar a ferramenta.");
            return;
        }

        _fix = fix;
        _missing = 0;
        _fixed = 0;
        _warnings = 0;

        CheckConditions();
        CheckProfiles();
        CheckStates();
        CheckWeapon();
        CheckPrefab();
        CheckOpenScenes();

        AssetDatabase.SaveAssets();
        Debug.Log($"[BasicEnemy] Fim. Em falta: {_missing}. Ligados agora: {_fixed}. Avisos: {_warnings}." +
                  (_fixed > 0 ? " Guarda as cenas abertas (Ctrl+S)." : string.Empty));
    }

    /// <summary>Condições compostas (AllOf) e a condição negada (Not).</summary>
    private static void CheckConditions()
    {
        AllOf("DetectAndSlot", Condition("Detect"), SlotFree());
        AllOf("DamagedAndSlot", Condition("Damaged"), SlotFree());
        AllOf("TimeUpAndSlot", TimeUp(), SlotFree());
        AllOf("OrbitBreakAndSlot", Condition("OrbitBreak"), SlotFree());
        AllOf("FlankReady", Condition("BehindTarget"), Condition("FlankNear"), SlotFree());
        AllOf("JoustPass", Condition("BreakAwayFar"), Condition("RollJoust"), SlotFree());
        AllOf("FlankPass", Condition("BreakAwayFar"), Condition("RollFlank"));
        AllOf("OrbitPass", Condition("BreakAwayFar"), Condition("RollOrbit"), Condition("TargetSlow"));
        AllOf("WaitForSlot", Condition("BreakAwayFar"), Find("AttackSlotTaken", "NotCondition"));
        AllOf("PlayerOnTail", Condition("PlayerBehindMe"), Condition("TailNear"), Condition("AimedAt"));
        AllOf("HitReact", Condition("Damaged"), Condition("HitReactChance"));

        Object slotTaken = Find("AttackSlotTaken", "NotCondition");
        if (slotTaken != null)
            Link(slotTaken, "_condition", SlotFree());
    }

    /// <summary>Comportamentos de cada perfil de movimento da IA.</summary>
    private static void CheckProfiles()
    {
        Profile("PatrolProfile", Behaviour("Wander", "WanderBehaviour"));
        Profile("AttackProfile", Behaviour("Pursue", "PursueTargetBehaviour"), AimLead());
        Profile("OrbitProfile", Behaviour("Orbit", "OrbitTargetBehaviour"));
        Profile("EvadeProfile", Behaviour("Evade", "EvadeBehaviour"), AimLead());
        Profile("FleeProfile", Flee());
        Profile("BreakAwayProfile", Flee(), Behaviour("Wander", "WanderBehaviour"));
        Profile("FlankProfile", Behaviour("Flank", "FlankTargetBehaviour"));
        Profile("TelegraphProfile", AimLead());
    }

    /// <summary>Perfil e transições de cada estado. A ordem das transições é a ordem de prioridade.</summary>
    private static void CheckStates()
    {
        Object patrol = State("Patrol");
        Object telegraph = State("Telegraph");
        Object attack = State("Attack");
        Object breakAway = State("BreakAway");
        Object flank = State("Flank");
        Object orbit = State("OrbitState");
        Object evade = State("EvadeState");
        Object flee = State("Flee");

        Object lowHealth = Condition("LowHealth");
        Object timeUp = TimeUp();

        SetupState(patrol, "PatrolProfile",
            (Condition("DamagedAndSlot"), telegraph), (Condition("DetectAndSlot"), telegraph),
            (Condition("Damaged"), orbit), (Condition("Detect"), orbit));
        SetupState(telegraph, "TelegraphProfile", (lowHealth, flee), (timeUp, attack));
        SetupState(attack, "AttackProfile",
            (lowHealth, flee), (Condition("PlayerOnTail"), evade), (Condition("HitReact"), evade),
            (Condition("AimedAt"), evade), (Condition("Close"), breakAway), (timeUp, breakAway),
            (Condition("Lose"), patrol));
        SetupState(breakAway, "BreakAwayProfile",
            (lowHealth, flee), (Condition("OrbitPass"), orbit), (Condition("JoustPass"), telegraph),
            (Condition("FlankPass"), flank), (Condition("WaitForSlot"), orbit),
            (Condition("BreakAwayFar"), flank), (timeUp, flank));
        SetupState(flank, "FlankProfile",
            (lowHealth, flee), (Condition("PlayerOnTail"), evade), (Condition("FlankReady"), telegraph),
            (Condition("TimeUpAndSlot"), telegraph), (timeUp, orbit));
        SetupState(orbit, "OrbitProfile",
            (lowHealth, flee), (Condition("PlayerOnTail"), evade), (Condition("AimedAt"), evade),
            (Condition("OrbitBreakAndSlot"), telegraph), (Condition("TimeUpAndSlot"), telegraph));
        SetupState(evade, "EvadeProfile", (lowHealth, flee), (Condition("TimeUpAndSlot"), attack), (timeUp, orbit));
        SetupState(flee, "FleeProfile", (timeUp, patrol));
    }

    /// <summary>Comportamento e limitador da arma do inimigo.</summary>
    private static void CheckWeapon()
    {
        Object weapon = Find($"{Enemy}_Weapon", "WeaponData");
        if (weapon == null)
            return;

        Link(weapon, "_weaponBehaviour", Find($"{Enemy}_Projectile", "ProjectileWeaponBehaviour"));
        Link(weapon, "_limiter", Find($"{Enemy}_Ammo", "AmmoLimiter"));
    }

    /// <summary>Abre o prefab, verifica os componentes e grava se algo mudou.</summary>
    private static void CheckPrefab()
    {
        string path = PrefabPath();
        if (path == null)
        {
            Warn($"Não encontrei o prefab '{Enemy}'.");
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            int before = _fixed;
            CheckEnemy(root);
            if (_fixed > before)
                PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    /// <summary>Verifica os inimigos das cenas abertas (podem ter valores próprios por cima do prefab) e o jogador.</summary>
    private static void CheckOpenScenes()
    {
        string path = PrefabPath();

        foreach (AIFSM fsm in Object.FindObjectsByType<AIFSM>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(fsm.gameObject) != path)
                continue;

            int before = _fixed;
            CheckEnemy(fsm.gameObject);
            if (_fixed > before)
                EditorSceneManager.MarkSceneDirty(fsm.gameObject.scene);
        }

        // Sem AttackSlots no jogador, todos os inimigos atacam ao mesmo tempo.
        foreach (PlayerHealth player in Object.FindObjectsByType<PlayerHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (player.GetComponentInParent<AttackSlots>(true) != null)
                continue;

            _missing++;
            Debug.Log($"[BasicEnemy] '{player.name}' não tem Attack Slots.", player);
            if (!_fix)
                continue;

            AttackSlots slots = Undo.AddComponent<AttackSlots>(player.gameObject);
            SerializedObject serialized = new SerializedObject(slots);
            serialized.FindProperty("_maxAttackers").intValue = DefaultMaxAttackers;
            serialized.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
            _fixed++;
        }
    }

    /// <summary>Verifica as ligações dos componentes de um inimigo (prefab ou instância na cena).</summary>
    private static void CheckEnemy(GameObject root)
    {
        LinkComponent<AIFSM>(root, "_initialState", State("Patrol"));
        LinkComponent<AIFSM>(root, "_health", root.GetComponentInChildren<EnemyHealth>(true));
        LinkComponent<SteeringAgent>(root, "_behaviour", ProfileAsset("PatrolProfile"));
        LinkComponent<ShipMovementVelocity>(root, "_profile", Find($"{Enemy}_Movement", "MovementProfile"));
        LinkComponent<EnemyHealth>(root, "_stats", Find($"{Enemy}_Stats", "ShipStats"));
        LinkComponent<AIGunTrigger>(root, "_weapons", root.GetComponentInChildren<WeaponSystem>(true));
        LinkComponent<AIGunTrigger>(root, "_agent", root.GetComponentInChildren<SteeringAgent>(true));
        LinkComponent<WeaponMount>(root, "_weapon", Find($"{Enemy}_Weapon", "WeaponData"));
    }

    /// <summary>Liga um campo de um componente do inimigo, avisando se o componente não existir.</summary>
    private static void LinkComponent<T>(GameObject root, string field, Object value) where T : Component
    {
        T component = root.GetComponentInChildren<T>(true);
        if (component == null)
        {
            Warn($"'{root.name}' não tem o componente {typeof(T).Name}.");
            return;
        }

        Link(component, field, value);
    }

    /// <summary>Preenche um campo de referência se estiver vazio.</summary>
    private static void Link(Object owner, string field, Object value)
    {
        SerializedObject serialized = new SerializedObject(owner);
        LinkProperty(serialized.FindProperty(field), value, $"{owner.name}.{field}", owner);
        serialized.ApplyModifiedProperties();
    }

    /// <summary>Regra comum: vazio é preenchido; preenchido com outra coisa só gera um aviso.</summary>
    private static void LinkProperty(SerializedProperty property, Object value, string label, Object context)
    {
        if (property == null)
        {
            Warn($"O campo {label} não existe no script.", context);
            return;
        }

        Object current = property.objectReferenceValue;
        if (current != null)
        {
            if (value != null && current != value)
                Warn($"{label} está ligado a '{Describe(current)}' e esperava '{Describe(value)}'. Não alterei.", context);
            return;
        }

        _missing++;
        if (value == null)
        {
            Warn($"{label} está vazio e não encontrei o que ligar.", context);
            return;
        }

        Debug.Log($"[BasicEnemy] {label} está vazio (devia ser '{value.name}').", context);
        if (!_fix)
            return;

        property.objectReferenceValue = value;
        _fixed++;
    }

    /// <summary>Nome do objeto e, se for um asset, o caminho (distingue assets com o mesmo nome).</summary>
    private static string Describe(Object target)
    {
        string path = AssetDatabase.GetAssetPath(target);
        return string.IsNullOrEmpty(path) ? target.name : path;
    }

    /// <summary>Verifica a lista de condições de um AllOf.</summary>
    private static void AllOf(string shortName, params Object[] conditions)
    {
        Object asset = Find($"{Enemy}_{shortName}", "AllOfCondition");
        if (asset == null)
            return;

        SerializedObject serialized = new SerializedObject(asset);
        SerializedProperty list = serialized.FindProperty("_conditions");

        if (list.arraySize < conditions.Length)
        {
            _missing++;
            Debug.Log($"[BasicEnemy] {asset.name} tem condições a menos.", asset);
            if (!_fix)
                return;

            // O Unity copia o último elemento ao aumentar a lista, por isso os novos são limpos.
            int oldSize = list.arraySize;
            list.arraySize = conditions.Length;
            for (int i = oldSize; i < list.arraySize; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = null;
        }

        for (int i = 0; i < conditions.Length; i++)
            LinkProperty(list.GetArrayElementAtIndex(i), conditions[i], $"{asset.name}._conditions[{i}]", asset);

        serialized.ApplyModifiedProperties();
    }

    /// <summary>Verifica os comportamentos de um perfil. Não mexe nos pesos.</summary>
    private static void Profile(string shortName, Object main, Object extra = null)
    {
        Object asset = ProfileAsset(shortName);
        if (asset == null)
            return;

        List<Object> behaviours = new List<Object>
        {
            main,
            Find("Separation", "SeparationBehaviour"),
            Find("Alignment", "AlignmentBehaviour"),
            Find("Cohesion", "CohesionBehaviour"),
            Behaviour("Avoid", "AvoidObstaclesBehaviour")
        };
        if (extra != null)
            behaviours.Add(extra);

        SerializedObject serialized = new SerializedObject(asset);
        SerializedProperty entries = serialized.FindProperty("_entries");

        if (entries.arraySize < behaviours.Count)
            Warn($"{asset.name} tem {entries.arraySize} comportamentos e esperava {behaviours.Count}. " +
                 "Substitui o ficheiro pelo corrigido, porque os pesos não se adivinham.", asset);

        for (int i = 0; i < Mathf.Min(entries.arraySize, behaviours.Count); i++)
        {
            SerializedProperty behaviour = entries.GetArrayElementAtIndex(i).FindPropertyRelative("_behaviour");
            LinkProperty(behaviour, behaviours[i], $"{asset.name}._entries[{i}]", asset);
        }

        serialized.ApplyModifiedProperties();
    }

    /// <summary>Verifica o perfil e as transições de um estado.</summary>
    private static void SetupState(Object state, string profile, params (Object condition, Object next)[] transitions)
    {
        if (state == null)
            return;

        Link(state, "_profile", ProfileAsset(profile));

        SerializedObject serialized = new SerializedObject(state);
        SerializedProperty list = serialized.FindProperty("_transitions");

        if (list.arraySize < transitions.Length)
        {
            _missing++;
            Debug.Log($"[BasicEnemy] {state.name} tem transições a menos.", state);
            if (!_fix)
                return;

            // O Unity copia o último elemento ao aumentar a lista, por isso os novos são limpos.
            int oldSize = list.arraySize;
            list.arraySize = transitions.Length;
            for (int i = oldSize; i < list.arraySize; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("_condition").objectReferenceValue = null;
                list.GetArrayElementAtIndex(i).FindPropertyRelative("_next").objectReferenceValue = null;
            }
        }

        for (int i = 0; i < transitions.Length; i++)
        {
            SerializedProperty element = list.GetArrayElementAtIndex(i);
            LinkProperty(element.FindPropertyRelative("_condition"), transitions[i].condition,
                $"{state.name}._transitions[{i}].condition", state);
            LinkProperty(element.FindPropertyRelative("_next"), transitions[i].next,
                $"{state.name}._transitions[{i}].next", state);
        }

        serialized.ApplyModifiedProperties();
    }

    private static Object State(string shortName) => Find($"{Enemy}_{shortName}", "AIState");
    private static Object ProfileAsset(string shortName) => Find($"{Enemy}_{shortName}", "BehaviourProfile");
    private static Object Behaviour(string shortName, string type) => Find($"{Enemy}_{shortName}", type);
    private static Object SlotFree() => Find("AttackSlotFree", "AttackSlotCondition");
    private static Object TimeUp() => Find("StateTimeUp", "StateTimeUpCondition");
    private static Object AimLead() => Find("AimLead", "AimLeadBehaviour");
    private static Object Flee() => Find("Flee", "FleeTargetBehaviour");

    /// <summary>Encontra uma condição simples ou composta pelo nome.</summary>
    private static Object Condition(string shortName) => Find($"{Enemy}_{shortName}", null);

    /// <summary>
    /// Procura um asset pelo nome exato e tipo (null aceita qualquer StateCondition).
    /// Com nomes repetidos, prefere o que está numa pasta do BasicEnemy.
    /// </summary>
    private static Object Find(string assetName, string type)
    {
        List<string> paths = AssetDatabase.FindAssets($"{assetName} t:ScriptableObject")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => Path.GetFileNameWithoutExtension(p) == assetName)
            .Where(p => Matches(AssetDatabase.LoadAssetAtPath<ScriptableObject>(p), type))
            .OrderByDescending(p => p.Contains($"/{Enemy}/"))
            .ThenBy(p => p)
            .ToList();

        if (paths.Count == 0)
        {
            Warn($"Não encontrei o asset '{assetName}' ({type ?? "condição"}).");
            return null;
        }

        return AssetDatabase.LoadAssetAtPath<ScriptableObject>(paths[0]);
    }

    /// <summary>Confirma o tipo do asset.</summary>
    private static bool Matches(ScriptableObject asset, string type)
    {
        if (asset == null)
            return false;

        return type == null ? asset is StateCondition : asset.GetType().Name == type;
    }

    /// <summary>Caminho do prefab do inimigo, ou null se não existir.</summary>
    private static string PrefabPath()
    {
        return AssetDatabase.FindAssets($"{Enemy} t:Prefab")
            .Select(AssetDatabase.GUIDToAssetPath)
            .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == Enemy);
    }

    /// <summary>Aviso na consola, contado no resumo.</summary>
    private static void Warn(string message, Object context = null)
    {
        _warnings++;
        Debug.LogWarning($"[BasicEnemy] {message}", context);
    }
}
