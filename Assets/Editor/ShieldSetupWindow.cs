using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Tools/Shield Setup: configura o escudo, o screen shake, o dano de colisão, a barra de escudo e o
/// upgrade de escudo. Só preenche o que falta: nunca apaga nem substitui nada que já exista.
/// Põe este ficheiro numa pasta Editor.
/// </summary>
public class ShieldSetupWindow : EditorWindow
{
    private const string DefaultFolder = "Assets/Upgrades";

    private UpgradeShape _shape;
    private int _money = 250;
    private int _resources;
    private bool _addToShop;
    private Vector2 _scroll;
    private readonly List<string> _log = new List<string>();

    [MenuItem("Tools/Shield Setup")]
    private static void Open()
    {
        GetWindow<ShieldSetupWindow>("Shield Setup");
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "Só preenche o que falta. Nunca apaga nem substitui o que já tens feito.\n\n" +
            "Cena aberta: câmara (ScreenShake, ExplosionShake), Player (PlayerHitShake, PlayerCollisionDamage), " +
            "barra de escudo no HUD da missão e o campo Ship do MissionLoadout. Não cria nem mexe em UI do hangar.\n\n" +
            "Assets: ShieldEffect, Shield Upgrade e os catálogos.",
            MessageType.Info);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Upgrade de escudo (só se ainda não existir)", EditorStyles.boldLabel);
        _shape = (UpgradeShape)EditorGUILayout.ObjectField(
            new GUIContent("Forma na grelha", "Vazio = usa a primeira forma que existir, ou cria uma 2x2."),
            _shape, typeof(UpgradeShape), false);
        _money = EditorGUILayout.IntField("Preço (dinheiro)", _money);
        _resources = EditorGUILayout.IntField("Preço (recursos)", _resources);
        _addToShop = EditorGUILayout.ToggleLeft(
            "Acrescentar o upgrade ao catálogo da UpgradeShop da cena aberta (desligado = não toca no hangar)", _addToShop);

        EditorGUILayout.Space();

        if (GUILayout.Button("Fazer tudo (assets + cena aberta)", GUILayout.Height(30)))
        {
            _log.Clear();
            SetupAssets();
            SetupOpenScene();
            Flush();
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Só assets e catálogos"))
            {
                _log.Clear();
                SetupAssets();
                Flush();
            }

            if (GUILayout.Button("Só cena aberta"))
            {
                _log.Clear();
                SetupOpenScene();
                Flush();
            }
        }

        EditorGUILayout.Space();
        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        foreach (string line in _log)
            EditorGUILayout.LabelField(line, EditorStyles.wordWrappedLabel);

        EditorGUILayout.EndScrollView();
    }

    private void Flush()
    {
        foreach (string line in _log)
            Debug.Log("[Shield Setup] " + line);

        Repaint();
    }

    private void Ok(string text) { _log.Add("✔ " + text); }
    private void Skip(string text) { _log.Add("• " + text); }
    private void Warn(string text) { _log.Add("! " + text); }

    // ---------------------------------------------------------------- cena

    private void SetupOpenScene()
    {
        PlayerHealth health = FindFirstObjectByType<PlayerHealth>(FindObjectsInactive.Include);
        bool changed = false;

        if (health != null)
        {
            changed |= SetupCamera();
            changed |= AddIfMissing<PlayerHitShake>(health.gameObject, "PlayerHitShake");
            changed |= SetupCollisionDamage(health);
            changed |= SetupShieldBar();
            changed |= SetupLoadout(health);

            if (health.GetComponentInChildren<PlayerShield>(true) != null)
                Warn("O Player já tem um PlayerShield. O escudo deve existir só com o upgrade: remove-o à mão se não for intencional (não apago nada).");
        }
        else
        {
            Skip("Esta cena não tem PlayerHealth: saltei a parte da missão (câmara, Player, barra).");
        }

        if (_addToShop)
            changed |= SetupShop();

        if (changed)
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    private bool SetupCamera()
    {
        CameraFollow follow = FindFirstObjectByType<CameraFollow>(FindObjectsInactive.Include);
        GameObject cam = follow != null ? follow.gameObject : (Camera.main != null ? Camera.main.gameObject : null);

        if (cam == null)
        {
            Warn("Não encontrei a câmara do jogo (CameraFollow ou Main Camera): adiciona ScreenShake e ExplosionShake à mão.");
            return false;
        }

        bool changed = AddIfMissing<ScreenShake>(cam, "ScreenShake");
        changed |= AddIfMissing<ExplosionShake>(cam, "ExplosionShake");
        return changed;
    }

    private bool SetupCollisionDamage(PlayerHealth health)
    {
        PlayerCollisionDamage existing = FindFirstObjectByType<PlayerCollisionDamage>(FindObjectsInactive.Include);

        if (existing != null)
        {
            Skip("PlayerCollisionDamage já existe em '" + existing.name + "'.");
            return false;
        }

        Rigidbody body = health.GetComponentInParent<Rigidbody>();
        if (body == null)
            body = health.GetComponentInChildren<Rigidbody>(true);

        GameObject target = body != null ? body.gameObject : health.gameObject;

        if (body == null)
            Warn("Não encontrei Rigidbody no Player: pus o PlayerCollisionDamage no objeto do PlayerHealth. Pelo menos um dos lados da colisão precisa de Rigidbody.");

        Undo.AddComponent<PlayerCollisionDamage>(target);
        Ok("PlayerCollisionDamage adicionado a '" + target.name + "'.");
        return true;
    }

    private bool SetupShieldBar()
    {
        ShieldBarUI existing = FindFirstObjectByType<ShieldBarUI>(FindObjectsInactive.Include);

        if (existing != null)
        {
            Skip("ShieldBarUI já existe em '" + existing.name + "'.");
            return false;
        }

        Canvas canvas = null;
        RectTransform healthFrame = null;
        HealthUI healthUI = FindFirstObjectByType<HealthUI>(FindObjectsInactive.Include);

        if (healthUI != null)
        {
            Canvas parentCanvas = healthUI.GetComponentInParent<Canvas>(true);
            if (parentCanvas != null)
                canvas = parentCanvas.rootCanvas;

            SerializedProperty barProp = new SerializedObject(healthUI).FindProperty("_healthBar");
            Image bar = barProp != null ? barProp.objectReferenceValue as Image : null;

            if (bar != null && canvas != null)
            {
                Transform t = bar.transform;
                while (t.parent != null && t.parent != canvas.transform)
                    t = t.parent;

                if (t.parent == canvas.transform)
                    healthFrame = t as RectTransform;
            }
        }

        if (canvas == null)
        {
            Canvas any = FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);
            if (any != null)
                canvas = any.rootCanvas;
        }

        if (canvas == null)
        {
            GameObject canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Criar Canvas");
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Ok("Não havia Canvas: criei um.");
        }

        Sprite sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        GameObject root = new GameObject("ShieldBar", typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(root, "Criar ShieldBar");
        root.transform.SetParent(canvas.transform, false);

        RectTransform rt = (RectTransform)root.transform;

        if (healthFrame != null)
        {
            rt.anchorMin = healthFrame.anchorMin;
            rt.anchorMax = healthFrame.anchorMax;
            rt.pivot = healthFrame.pivot;
            rt.sizeDelta = healthFrame.sizeDelta;
            rt.anchoredPosition = healthFrame.anchoredPosition + new Vector2(0f, -(healthFrame.rect.height + 10f));
        }
        else
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(300f, 22f);
            rt.anchoredPosition = new Vector2(20f, -70f);
        }

        Image background = root.GetComponent<Image>();
        background.sprite = sprite;
        background.type = Image.Type.Sliced;
        background.color = new Color(0f, 0f, 0f, 0.5f);
        background.raycastTarget = false;

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGo.transform.SetParent(root.transform, false);

        RectTransform fillRt = (RectTransform)fillGo.transform;
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(2f, 2f);
        fillRt.offsetMax = new Vector2(-2f, -2f);

        Image fill = fillGo.GetComponent<Image>();
        fill.sprite = sprite;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = 0;
        fill.fillAmount = 1f;
        fill.color = new Color(0.25f, 0.65f, 1f, 1f);
        fill.raycastTarget = false;

        ShieldBarUI ui = Undo.AddComponent<ShieldBarUI>(canvas.gameObject);
        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("_root").objectReferenceValue = root;
        so.FindProperty("_fill").objectReferenceValue = fill;
        so.ApplyModifiedProperties();

        Ok("Barra de escudo criada em '" + canvas.name + "' (ShieldBarUI no Canvas)" +
           (healthFrame != null ? ", por baixo da barra de vida." : ". Ajusta a posição à vontade."));
        return true;
    }

    private bool SetupLoadout(PlayerHealth health)
    {
        MissionLoadoutApplier applier = FindFirstObjectByType<MissionLoadoutApplier>(FindObjectsInactive.Include);

        if (applier == null)
        {
            Skip("Não há MissionLoadoutApplier nesta cena.");
            return false;
        }

        SerializedObject so = new SerializedObject(applier);
        SerializedProperty ship = so.FindProperty("_ship");

        if (ship == null)
            return false;

        if (ship.objectReferenceValue == null)
        {
            Undo.RecordObject(applier, "Ship do MissionLoadout");
            ship.objectReferenceValue = health.gameObject;
            so.ApplyModifiedProperties();
            Ok("MissionLoadoutApplier: Ship = '" + health.name + "'.");
            return true;
        }

        GameObject current = ship.objectReferenceValue as GameObject;
        if (current != null && current.GetComponentInChildren<PlayerHealth>(true) == null)
            Warn("MissionLoadoutApplier: o Ship '" + current.name + "' não contém PlayerHealth, por isso o escudo não se vai aplicar. Não mexi.");
        else
            Skip("MissionLoadoutApplier: Ship já está preenchido.");

        return false;
    }

    private bool SetupShop()
    {
        UpgradeData upgrade = FindShieldUpgrade();
        UpgradeShop[] shops = FindObjectsByType<UpgradeShop>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        bool changed = false;

        foreach (UpgradeShop shop in shops)
        {
            if (upgrade == null)
            {
                Warn("Há uma UpgradeShop, mas o Shield Upgrade ainda não existe: corre também 'Só assets e catálogos' e depois outra vez a cena.");
                break;
            }

            Undo.RecordObject(shop, "Catálogo da loja");

            if (AddToArrayIfMissing(shop, "_catalog", upgrade))
            {
                Ok("UpgradeShop '" + shop.name + "': Shield Upgrade acrescentado ao catálogo.");
                changed = true;
            }
            else
            {
                Skip("UpgradeShop '" + shop.name + "' já tem o Shield Upgrade.");
            }
        }

        return changed;
    }

    private bool AddIfMissing<T>(GameObject target, string label) where T : Component
    {
        if (target.GetComponent<T>() != null)
        {
            Skip(label + " já existe em '" + target.name + "'.");
            return false;
        }

        Undo.AddComponent<T>(target);
        Ok(label + " adicionado a '" + target.name + "'.");
        return true;
    }

    // -------------------------------------------------------------- assets

    private void SetupAssets()
    {
        ShieldUpgradeEffect effect = FindFirst<ShieldUpgradeEffect>();
        string folder = ResolveFolder();

        if (effect == null)
        {
            effect = CreateInstance<ShieldUpgradeEffect>();
            AssetDatabase.CreateAsset(effect, AssetDatabase.GenerateUniqueAssetPath(folder + "/ShieldEffect.asset"));
            Ok("ShieldEffect criado em " + folder + ".");
        }
        else
        {
            Skip("ShieldEffect já existe (" + AssetDatabase.GetAssetPath(effect) + ").");
        }

        UpgradeData upgrade = FindShieldUpgrade();

        if (upgrade == null)
        {
            UpgradeShape shape = _shape != null ? _shape : FindFirst<UpgradeShape>();
            if (shape == null)
                shape = CreateDefaultShape(folder);

            upgrade = CreateInstance<UpgradeData>();
            AssetDatabase.CreateAsset(upgrade, AssetDatabase.GenerateUniqueAssetPath(folder + "/ShieldUpgrade.asset"));

            SerializedObject so = new SerializedObject(upgrade);
            so.FindProperty("_id").stringValue = "shield";
            so.FindProperty("_displayName").stringValue = "Escudo";
            so.FindProperty("_description").stringValue =
                "Cria uma barra de escudo que absorve tiros e colisões e recarrega depois de uns segundos sem levar dano.";
            so.FindProperty("_color").colorValue = new Color(0.25f, 0.65f, 1f, 1f);
            so.FindProperty("_cost._money").intValue = Mathf.Max(0, _money);
            so.FindProperty("_cost._resources").intValue = Mathf.Max(0, _resources);
            so.FindProperty("_shape").objectReferenceValue = shape;

            SerializedProperty effects = so.FindProperty("_effects");
            effects.arraySize = 1;
            effects.GetArrayElementAtIndex(0).objectReferenceValue = effect;
            so.ApplyModifiedProperties();

            Ok("Shield Upgrade criado (id 'shield'). Falta só o ícone, se quiseres.");
        }
        else
        {
            Skip("Shield Upgrade já existe (" + AssetDatabase.GetAssetPath(upgrade) + ").");
        }

        string[] guids = AssetDatabase.FindAssets("t:UpgradeCatalog");

        if (guids.Length == 0)
            Warn("Não encontrei nenhum UpgradeCatalog: o upgrade não vai gravar nem carregar do save até estar num catálogo.");

        foreach (string guid in guids)
        {
            UpgradeCatalog catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(AssetDatabase.GUIDToAssetPath(guid));

            if (catalog != null && AddToArrayIfMissing(catalog, "_upgrades", upgrade))
                Ok("Catálogo '" + catalog.name + "': Shield Upgrade acrescentado.");
            else
                Skip("Catálogo '" + (catalog != null ? catalog.name : guid) + "' já o tinha.");
        }

        AssetDatabase.SaveAssets();
        EditorGUIUtility.PingObject(upgrade);
    }

    private UpgradeData FindShieldUpgrade()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:UpgradeData"))
        {
            UpgradeData data = AssetDatabase.LoadAssetAtPath<UpgradeData>(AssetDatabase.GUIDToAssetPath(guid));
            if (data == null)
                continue;

            if (data.Effects != null)
            {
                foreach (UpgradeEffect e in data.Effects)
                {
                    if (e is ShieldUpgradeEffect)
                        return data;
                }
            }
        }

        return null;
    }

    private static UpgradeShape CreateDefaultShape(string folder)
    {
        UpgradeShape shape = CreateInstance<UpgradeShape>();
        AssetDatabase.CreateAsset(shape, AssetDatabase.GenerateUniqueAssetPath(folder + "/Shape_2x2.asset"));

        SerializedObject so = new SerializedObject(shape);
        SerializedProperty cells = so.FindProperty("_cells");
        Vector2Int[] values = { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) };
        cells.arraySize = values.Length;

        for (int i = 0; i < values.Length; i++)
            cells.GetArrayElementAtIndex(i).vector2IntValue = values[i];

        so.ApplyModifiedProperties();
        return shape;
    }

    private static string ResolveFolder()
    {
        string folder = DefaultFolder;
        string[] guids = AssetDatabase.FindAssets("t:UpgradeData");

        if (guids.Length > 0)
            folder = Path.GetDirectoryName(AssetDatabase.GUIDToAssetPath(guids[0])).Replace('\\', '/');

        EnsureFolder(folder);
        return folder;
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;

        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    private static T FindFirst<T>() where T : Object
    {
        string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
        return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
    }

    private static bool AddToArrayIfMissing(Object owner, string field, Object item)
    {
        SerializedObject so = new SerializedObject(owner);
        SerializedProperty array = so.FindProperty(field);

        if (array == null || !array.isArray || item == null)
            return false;

        for (int i = 0; i < array.arraySize; i++)
        {
            if (array.GetArrayElementAtIndex(i).objectReferenceValue == item)
                return false;
        }

        int index = array.arraySize;
        array.arraySize = index + 1;
        array.GetArrayElementAtIndex(index).objectReferenceValue = item;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(owner);
        return true;
    }
}
