using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public class HangarSetupWindow : EditorWindow
{
    // Painéis
    private Canvas _canvas;
    private GameObject _hubPanel;
    private GameObject _weaponsPanel;
    private GameObject _upgradesPanel;
    // Armas
    private TMP_Text _gunName;
    private TMP_Text _gunDescription;
    private Button _equip;
    private Button _buy;
    private Button _weaponsReturn;
    // Upgrades
    private RectTransform _shopPanel;
    private RectTransform _gridArea;
    private Button _upgradesReturn;
    // 3D
    private Animator _cameraAnimator;
    private GameObject _zoneUpgrades;
    private GameObject _zoneLeft;
    private GameObject _zoneRight;
    // Armas 3D
    private GameObject _rack;
    private Transform _anchorLeft;
    private Transform _anchorRight;

    // Modo e missão
    private bool _fillOnly = true;
    private static bool s_fillOnly;
    private Button _startButton;
    private SceneAsset _missionScene;

    private Vector2 _scroll;
    private readonly List<string> _warnings = new List<string>();

    [MenuItem("Tools/Hangar Setup")]
    private static void Open()
    {
        GetWindow<HangarSetupWindow>("Hangar Setup").AutoDetect();
    }

    private void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        _fillOnly = EditorGUILayout.ToggleLeft("Só preencher o que falta (não sobrescreve o que já está ligado)", _fillOnly);

        if (GUILayout.Button("Detetar automaticamente"))
            AutoDetect();

        Header("Painéis");
        _canvas = Field("Canvas", _canvas);
        _hubPanel = Field("Menu antigo com botões (vai ficar escondido)", _hubPanel);
        _weaponsPanel = Field("Painel das armas", _weaponsPanel);
        _upgradesPanel = Field("Painel dos upgrades", _upgradesPanel);

        Header("Dentro do painel das armas");
        _gunName = Field("Texto do nome", _gunName);
        _gunDescription = Field("Texto da descrição", _gunDescription);
        _equip = Field("Botão Equip", _equip);
        _buy = Field("Botão Buy", _buy);
        _weaponsReturn = Field("Botão Voltar", _weaponsReturn);

        Header("Dentro do painel dos upgrades");
        _shopPanel = Field("Zona da loja / storage", _shopPanel);
        _gridArea = Field("Zona da grelha", _gridArea);
        _upgradesReturn = Field("Botão Voltar", _upgradesReturn);

        Header("Câmara");
        _cameraAnimator = Field("Animator da câmara", _cameraAnimator);

        Header("Onde se clica na nave");
        EditorGUILayout.HelpBox("Arrasta a parte da nave ou carrega em Criar para teres uma caixa que depois moves e escalas por cima dessa parte.", MessageType.Info);
        _zoneUpgrades = ZoneField("Abre os upgrades", _zoneUpgrades, "ClickZone_Upgrades");
        _zoneLeft = ZoneField("Abre a arma esquerda", _zoneLeft, "ClickZone_WeaponLeft");
        _zoneRight = ZoneField("Abre a arma direita", _zoneRight, "ClickZone_WeaponRight");

        Header("Armas em 3D");
        _rack = Field("Rack (a coluna de armas na parede)", _rack);
        _anchorLeft = Field("Ponto da arma esquerda na nave (slot 0)", _anchorLeft);
        _anchorRight = Field("Ponto da arma direita na nave (slot 1)", _anchorRight);

        Header("Botão Start Mission (no Hub, centro inferior)");
        _startButton = Field("Botão (vazio = o tool cria)", _startButton);
        _missionScene = Field("Cena da missão", _missionScene);

        GUILayout.Space(12);
        string problem = Validate();
        if (problem != null)
            EditorGUILayout.HelpBox(problem, MessageType.Error);

        using (new EditorGUI.DisabledScope(problem != null))
        {
            if (GUILayout.Button("Fazer setup", GUILayout.Height(34)))
                Run();
        }

        GUILayout.Space(12);
        Header("Na cena da missão");
        EditorGUILayout.HelpBox("Abre a cena da missão e carrega aqui. Liga o loadout do hangar (armas e upgrades gravados) à nave do jogador.", MessageType.Info);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
        {
            if (GUILayout.Button("Ligar loadout na cena da missão", GUILayout.Height(30)))
                SetupMission();
        }

        foreach (string warning in _warnings)
            EditorGUILayout.HelpBox(warning, MessageType.Warning);

        EditorGUILayout.EndScrollView();
    }

    private static void Header(string text)
    {
        GUILayout.Space(10);
        GUILayout.Label(text, EditorStyles.boldLabel);
    }

    private static T Field<T>(string label, T value) where T : Object
    {
        return (T)EditorGUILayout.ObjectField(label, value, typeof(T), true);
    }

    private static GameObject ZoneField(string label, GameObject value, string name)
    {
        EditorGUILayout.BeginHorizontal();
        value = Field(label, value);
        if (value == null && GUILayout.Button("Criar", GUILayout.Width(55)))
        {
            value = new GameObject(name);
            value.AddComponent<BoxCollider>().isTrigger = true;
            Undo.RegisterCreatedObjectUndo(value, "Criar zona");
            Selection.activeGameObject = value;
        }
        EditorGUILayout.EndHorizontal();
        return value;
    }

    private string Validate()
    {
        if (EditorApplication.isPlaying) return "Sai do Play Mode primeiro.";
        if (!_canvas) return "Falta o Canvas.";
        if (!_weaponsPanel) return "Falta o painel das armas.";
        if (!_upgradesPanel) return "Falta o painel dos upgrades.";
        if (_weaponsPanel == _upgradesPanel) return "O painel das armas e o dos upgrades são o mesmo.";
        if (!_gunName) return "Falta o texto do nome da arma.";
        if (!_equip || !_buy) return "Faltam os botões Equip e Buy.";
        if (_equip == _buy) return "O Equip e o Buy são o mesmo botão.";
        if (!_weaponsReturn || !_upgradesReturn) return "Faltam os botões Voltar.";
        if (!_shopPanel || !_gridArea) return "Falta a zona da loja ou a da grelha.";
        if (!_cameraAnimator) return "Falta o Animator da câmara.";
        if (!_zoneUpgrades || !_zoneLeft || !_zoneRight) return "Faltam as 3 zonas de clique na nave (usa o Criar).";
        if (_zoneUpgrades == _zoneLeft || _zoneUpgrades == _zoneRight || _zoneLeft == _zoneRight) return "Cada zona de clique tem de ser um objeto diferente.";
        if (!_rack) return "Falta o Rack (o objeto onde ficam as armas na parede).";
        if (!_missionScene) return "Falta a cena da missão (Concept_Mission).";
        if (!_anchorLeft || !_anchorRight) return "Faltam os pontos das armas na nave (Gun_Left e Gun_Right).";
        if (_anchorLeft == _anchorRight) return "O ponto esquerdo e o direito são o mesmo objeto.";
        return null;
    }

    private void AutoDetect()
    {
        if (!_canvas) _canvas = InScene<Canvas>().FirstOrDefault();
        if (_canvas)
        {
            Transform root = _canvas.transform;
            if (!_hubPanel) _hubPanel = Child(root, "UpgradeSelectionUI")?.gameObject;
            if (!_weaponsPanel) _weaponsPanel = Child(root, "WeaponSelectUI")?.gameObject;
            if (!_upgradesPanel) _upgradesPanel = Child(root, "UpgradeInventoryUI")?.gameObject;
        }
        if (_weaponsPanel)
        {
            Transform w = _weaponsPanel.transform;
            if (!_gunName) _gunName = Get<TMP_Text>(w, "GunName");
            if (!_gunDescription) _gunDescription = Get<TMP_Text>(w, "GunDescription");
            if (!_equip) _equip = Get<Button>(w, "Equip");
            if (!_buy) _buy = Get<Button>(w, "Buy") ?? Get<Button>(w, "Equip (1)");
            if (!_weaponsReturn) _weaponsReturn = Get<Button>(w, "Return");
        }
        if (_upgradesPanel)
        {
            Transform u = _upgradesPanel.transform;
            if (!_shopPanel) _shopPanel = Get<RectTransform>(u, "Shop");
            if (!_gridArea) _gridArea = Get<RectTransform>(u, "Upgrades");
            if (!_upgradesReturn) _upgradesReturn = Get<Button>(u, "Return");
        }
        if (!_cameraAnimator && Camera.main) _cameraAnimator = Camera.main.GetComponent<Animator>();

        if (!_startButton && _canvas) _startButton = Get<Button>(_canvas.transform, "StartMissionButton");
        if (!_missionScene)
        {
            foreach (string guid in AssetDatabase.FindAssets("Concept_Mission t:SceneAsset"))
            {
                _missionScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(AssetDatabase.GUIDToAssetPath(guid));
                break;
            }
        }
        if (!_rack) _rack = FindByName("Rack")?.gameObject;
        if (!_anchorLeft) _anchorLeft = FindByName("Gun_Left");
        if (!_anchorRight) _anchorRight = FindByName("Gun_Right");

        foreach (HangarClickZone zone in InScene<HangarClickZone>())
        {
            var so = new SerializedObject(zone);
            if (so.FindProperty("_type").intValue == (int)HangarZoneType.Upgrades)
            {
                if (!_zoneUpgrades) _zoneUpgrades = zone.gameObject;
            }
            else if (so.FindProperty("_weaponSlot").intValue == 0)
            {
                if (!_zoneLeft) _zoneLeft = zone.gameObject;
            }
            else if (!_zoneRight) _zoneRight = zone.gameObject;
        }
    }

    private static IEnumerable<T> InScene<T>() where T : Component
    {
        return UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(go => go.GetComponentsInChildren<T>(true));
    }

    private static Transform FindByName(string name)
    {
        return InScene<Transform>().FirstOrDefault(t => t.name == name);
    }

    private static Transform Child(Transform root, string name)
    {
        return root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
    }

    private static T Get<T>(Transform root, string name) where T : Component
    {
        Transform t = Child(root, name);
        T found = t != null ? t.GetComponent<T>() : null;
        return found != null ? found : null;
    }

    private void Run()
    {
        _warnings.Clear();
        s_fillOnly = _fillOnly;
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Hangar Setup");
        int group = Undo.GetCurrentGroup();

        // Assets
        var weaponCatalog = FindOrCreate<WeaponCatalog>("WeaponCatalog");
        var upgradeCatalog = FindOrCreate<UpgradeCatalog>("UpgradeCatalog");
        var grid = FindOrCreate<UpgradeGridData>("ShipUpgradeGrid");
        FillIfEmpty<WeaponData>(weaponCatalog, "_weapons");
        FillIfEmpty<UpgradeData>(upgradeCatalog, "_upgrades");

        // Objeto Hangar. O UpgradeStorage tem de vir antes do ShipLoadout.
        HangarController hangar = InScene<HangarController>().FirstOrDefault();
        if (hangar == null)
        {
            var created = new GameObject("Hangar");
            Undo.RegisterCreatedObjectUndo(created, "Hangar");
            hangar = Undo.AddComponent<HangarController>(created);
        }
        GameObject h = hangar.gameObject;
        var camAnim = Ensure<HangarCameraAnimator>(h);
        var wallet = Ensure<PlayerWallet>(h);
        var upStorage = Ensure<UpgradeStorage>(h);
        var loadout = Ensure<ShipLoadout>(h);
        var wStorage = Ensure<WeaponStorage>(h);
        var wLoadout = Ensure<WeaponLoadout>(h);
        var upShop = Ensure<UpgradeShop>(h);
        var wShop = Ensure<WeaponShop>(h);
        var wall = Ensure<WeaponWall>(h);
        Ensure<ProgressSaver>(h);
        var picker = Ensure<HangarClickPicker>(h);
        var escape = Ensure<HangarEscape>(h);

        var order = h.GetComponents<MonoBehaviour>().ToList();
        if (order.IndexOf(upStorage) > order.IndexOf(loadout))
            _warnings.Add("No objeto " + h.name + ", sobe o UpgradeStorage para cima do ShipLoadout.");

        Set(camAnim, ("_hangar", hangar), ("_cameraAnimator", _cameraAnimator));
        if (!s_fillOnly)
        {
            Undo.RecordObject(camAnim, "Ativar");
            camAnim.enabled = true;
        }
        Set(upStorage, ("_catalog", upgradeCatalog));
        Set(loadout, ("_storage", upStorage), ("_catalog", upgradeCatalog));
        SetIfEmpty(loadout, "_gridLayout", grid);
        Set(wStorage, ("_catalog", weaponCatalog));
        Set(wLoadout, ("_storage", wStorage), ("_catalog", weaponCatalog));
        Set(upShop, ("_wallet", wallet), ("_storage", upStorage), ("_loadout", loadout));
        FillIfEmpty<UpgradeData>(upShop, "_catalog");
        Set(wShop, ("_wallet", wallet), ("_storage", wStorage));
        Set(wall, ("_catalog", weaponCatalog), ("_hangar", hangar), ("_shop", wShop), ("_storage", wStorage), ("_loadout", wLoadout));
        Set(picker, ("_hangar", hangar));

        // Armas em 3D: coluna na parede e modelo na nave
        var rack = Ensure<WeaponRack>(_rack);
        Set(rack, ("_wall", wall), ("_catalog", weaponCatalog));
        var weaponDisplay = Ensure<HangarWeaponDisplay>(h);
        Set(weaponDisplay, ("_loadout", wLoadout));
        var displaySO = new SerializedObject(weaponDisplay);
        SerializedProperty anchors = displaySO.FindProperty("_slotAnchors");
        if (anchors.arraySize != 2)
            anchors.arraySize = 2;
        if (!s_fillOnly || anchors.GetArrayElementAtIndex(0).objectReferenceValue == null)
            anchors.GetArrayElementAtIndex(0).objectReferenceValue = _anchorLeft;
        if (!s_fillOnly || anchors.GetArrayElementAtIndex(1).objectReferenceValue == null)
            anchors.GetArrayElementAtIndex(1).objectReferenceValue = _anchorRight;
        displaySO.ApplyModifiedProperties();
        if (_rack.transform.childCount > 0)
            _warnings.Add("O Rack tem " + _rack.transform.childCount + " filhos feitos à mão. O WeaponRack apaga-os ao arrancar e cria um modelo por arma do catálogo.");

        // Painel das armas
        var weaponUI = Ensure<WeaponSelectPanel>(_weaponsPanel);
        Set(weaponUI,
            ("_hangar", hangar), ("_wall", wall), ("_wallet", wallet), ("_storage", wStorage), ("_loadout", wLoadout),
            ("_nameText", _gunName), ("_descriptionText", _gunDescription),
            ("_equipButton", _equip), ("_equipLabel", _equip.GetComponentInChildren<TMP_Text>(true)),
            ("_buyButton", _buy), ("_buyLabel", _buy.GetComponentInChildren<TMP_Text>(true)));
        if (!s_fillOnly)
        {
            ClearClicks(_equip);
            ClearClicks(_buy);
        }

        // Painel dos upgrades
        Button shopTab = Get<Button>(_shopPanel, "ShopTab") ?? CreateTab("ShopTab", "Shop", 0f);
        Button storageTab = Get<Button>(_shopPanel, "StorageTab") ?? CreateTab("StorageTab", "Storage", 0.5f);
        ScrollRect list = Get<ScrollRect>(_shopPanel, "UpgradeList") ?? CreateList();
        Transform oldBar = _shopPanel.Find("Scrollbar");
        if (oldBar != null && !s_fillOnly)
        {
            Undo.RecordObject(oldBar.gameObject, "Esconder scrollbar antiga");
            oldBar.gameObject.SetActive(false);
        }
        var upgradeUI = Ensure<UpgradeMenuUI>(_upgradesPanel);
        Set(upgradeUI,
            ("_wallet", wallet), ("_shop", upShop), ("_storage", upStorage), ("_loadout", loadout),
            ("_shopTab", shopTab), ("_storageTab", storageTab),
            ("_listContent", list.content), ("_gridArea", _gridArea));

        // Voltar + Esc
        SetBack(_weaponsReturn, hangar);
        SetBack(_upgradesReturn, hangar);
        var escSO = new SerializedObject(escape);
        SerializedProperty buttons = escSO.FindProperty("_returnButtons");
        if (!s_fillOnly || buttons.arraySize == 0)
        {
            buttons.arraySize = 2;
            buttons.GetArrayElementAtIndex(0).objectReferenceValue = _weaponsReturn;
            buttons.GetArrayElementAtIndex(1).objectReferenceValue = _upgradesReturn;
        }
        escSO.ApplyModifiedProperties();

        // Dinheiro e recursos
        var display = Ensure<WalletDisplay>(_canvas.gameObject);
        Set(display, ("_wallet", wallet));
        SetIfEmpty(display, "_moneyText", FindOrCreateLabel("MoneyText", -20f));
        SetIfEmpty(display, "_resourcesText", FindOrCreateLabel("ResourcesText", -70f));

        // Animation events na câmara
        var events = Ensure<ShipUpgradeAnimationEvents>(_cameraAnimator.gameObject);
        Set(events, ("_hangar", hangar), ("_upgradesPanel", _upgradesPanel), ("_weaponsPanel", _weaponsPanel));

        // Botão Start Mission e ligação à cena da missão
        Button startButton = _startButton != null ? _startButton : (Get<Button>(_canvas.transform, "StartMissionButton") ?? CreateStartButton());
        var startPanel = Ensure<HangarStartPanel>(h);
        Set(startPanel, ("_hangar", hangar), ("_panel", startButton.gameObject), ("_button", startButton), ("_saver", h.GetComponent<ProgressSaver>()));
        var startSO = new SerializedObject(startPanel);
        SerializedProperty sceneName = startSO.FindProperty("_sceneName");
        if (!s_fillOnly || string.IsNullOrEmpty(sceneName.stringValue))
        {
            sceneName.stringValue = _missionScene.name;
            startSO.ApplyModifiedProperties();
        }
        EnsureInBuildSettings(h.scene.path);
        EnsureInBuildSettings(AssetDatabase.GetAssetPath(_missionScene));

        // O sistema antigo deixa de mandar na câmara (só no modo completo).
        if (!s_fillOnly)
        foreach (ShipUpgradeUI old in InScene<ShipUpgradeUI>())
        {
            Undo.RecordObject(old, "Desativar ShipUpgradeUI");
            old.enabled = false;
        }
        if (!s_fillOnly)
        foreach (Button b in InScene<Button>())
        {
            Undo.RecordObject(b, "Tirar ligações antigas");
            for (int i = b.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                if (b.onClick.GetPersistentTarget(i) is ShipUpgradeUI)
                    UnityEventTools.RemovePersistentListener(b.onClick, i);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(b);
        }

        // Zonas de clique
        SetupZone(_zoneUpgrades, HangarZoneType.Upgrades, 0);
        SetupZone(_zoneLeft, HangarZoneType.Weapon, 0);
        SetupZone(_zoneRight, HangarZoneType.Weapon, 1);

        // Tudo começa fechado; quem abre os painéis é a animação.
        if (!s_fillOnly)
        {
            Hide(_hubPanel);
            Hide(_weaponsPanel);
            Hide(_upgradesPanel);
        }

        EnsureActions();
        CheckData(weaponCatalog, wStorage, wLoadout, wShop, upShop);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(h.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[Hangar Setup] Feito. Grava a cena com Ctrl+S.");
        EditorUtility.DisplayDialog("Hangar Setup",
            _warnings.Count == 0 ? "Feito! Grava a cena com Ctrl+S." : "Feito! Grava a cena com Ctrl+S.\n\nVê os avisos no fundo da janela.", "Ok");
    }

    private static T Ensure<T>(GameObject go) where T : Component
    {
        T c = go.GetComponent<T>();
        return c != null ? c : Undo.AddComponent<T>(go);
    }

    private static void EnsureInBuildSettings(string scenePath)
    {
        if (string.IsNullOrEmpty(scenePath))
            return;

        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(sc => sc.path == scenePath))
            return;

        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        Debug.Log("[Hangar Setup] Cena adicionada aos Build Settings: " + scenePath);
    }

    private Button CreateStartButton()
    {
        RectTransform rect = NewUI("StartMissionButton", _canvas.transform, typeof(Image), typeof(Button));
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(380f, 90f);
        rect.anchoredPosition = new Vector2(0f, 48f);

        RectTransform textRect = NewUI("Text (TMP)", rect, typeof(TextMeshProUGUI));
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        var text = textRect.GetComponent<TextMeshProUGUI>();
        text.text = "Start Mission";
        text.color = Color.black;
        text.fontSize = 36f;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return rect.GetComponent<Button>();
    }

    private void SetupMission()
    {
        _warnings.Clear();
        s_fillOnly = _fillOnly;

        WeaponSystem system = InScene<WeaponSystem>().FirstOrDefault(w => w.GetComponentInParent<PlayerHealth>() != null);
        if (system == null)
        {
            _warnings.Add("Não encontrei a nave do jogador (um WeaponSystem dentro de um PlayerHealth) nesta cena. Abre a cena da missão.");
            return;
        }

        var weaponCatalog = FindOrCreate<WeaponCatalog>("WeaponCatalog");
        var upgradeCatalog = FindOrCreate<UpgradeCatalog>("UpgradeCatalog");

        var applier = InScene<MissionLoadoutApplier>().FirstOrDefault();
        if (applier == null)
        {
            var go = new GameObject("MissionLoadout");
            Undo.RegisterCreatedObjectUndo(go, "MissionLoadout");
            applier = Undo.AddComponent<MissionLoadoutApplier>(go);
        }

        Set(applier, ("_weaponCatalog", weaponCatalog), ("_upgradeCatalog", upgradeCatalog), ("_ship", system.GetComponentInParent<PlayerHealth>().gameObject));

        var so = new SerializedObject(applier);
        SerializedProperty mounts = so.FindProperty("_slotMounts");
        if (!s_fillOnly || mounts.arraySize == 0)
        {
            SerializedProperty source = new SerializedObject(system).FindProperty("_mounts");
            if (source == null)
            {
                _warnings.Add("O WeaponSystem não tem o campo _mounts. Liga os mounts à mão no MissionLoadout.");
            }
            else
            {
                mounts.arraySize = source.arraySize;
                for (int i = 0; i < source.arraySize; i++)
                    mounts.GetArrayElementAtIndex(i).objectReferenceValue = source.GetArrayElementAtIndex(i).objectReferenceValue;
            }
        }
        so.ApplyModifiedProperties();

        for (int i = 0; i < mounts.arraySize; i++)
        {
            Object mount = mounts.GetArrayElementAtIndex(i).objectReferenceValue;
            _warnings.Add("Slot " + i + " (" + (i == 0 ? "esquerdo" : "direito") + " no hangar) = " + (mount != null ? mount.name : "vazio") + ". Confirma que é a arma certa.");
        }

        EditorSceneManager.MarkSceneDirty(applier.gameObject.scene);
        Debug.Log("[Hangar Setup] Loadout ligado na cena da missão. Grava a cena com Ctrl+S.");
    }

    private static void Set(Object target, params (string name, Object value)[] fields)
    {
        var so = new SerializedObject(target);
        foreach (var f in fields)
        {
            SerializedProperty p = so.FindProperty(f.name);
            if (p == null)
                Debug.LogError("[Hangar Setup] " + target.GetType().Name + " não tem o campo " + f.name + ". Tens a versão nova do script?");
            else if (!s_fillOnly || p.objectReferenceValue == null)
                p.objectReferenceValue = f.value;
        }
        so.ApplyModifiedProperties();
    }

    private static void SetIfEmpty(Object target, string name, Object value)
    {
        SerializedProperty p = new SerializedObject(target).FindProperty(name);
        if (p != null && p.objectReferenceValue == null)
            Set(target, (name, value));
    }

    private static T FindOrCreate<T>(string name) where T : ScriptableObject
    {
        foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
        {
            T found = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
            if (found != null)
                return found;
        }
        if (!AssetDatabase.IsValidFolder("Assets/HangarData"))
            AssetDatabase.CreateFolder("Assets", "HangarData");
        T asset = CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, "Assets/HangarData/" + name + ".asset");
        return asset;
    }

    private static void FillIfEmpty<T>(Object target, string arrayName) where T : ScriptableObject
    {
        var so = new SerializedObject(target);
        SerializedProperty array = so.FindProperty(arrayName);
        if (array == null || array.arraySize > 0)
            return;

        string[] paths = AssetDatabase.FindAssets("t:" + typeof(T).Name)
            .Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p).ToArray();
        foreach (string path in paths)
        {
            T item = AssetDatabase.LoadAssetAtPath<T>(path);
            if (item == null)
                continue;
            array.arraySize++;
            array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = item;
        }
        so.ApplyModifiedProperties();
    }

    private static void ClearClicks(Button button)
    {
        Undo.RecordObject(button, "Limpar On Click");
        for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(button.onClick, i);
        PrefabUtility.RecordPrefabInstancePropertyModifications(button);
    }

    private static void SetBack(Button button, HangarController hangar)
    {
        if (s_fillOnly)
        {
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentTarget(i) == hangar && button.onClick.GetPersistentMethodName(i) == "Back")
                    return;
            }
        }
        else
        {
            ClearClicks(button);
        }
        UnityEventTools.AddVoidPersistentListener(button.onClick, new UnityAction(hangar.Back));
        EditorUtility.SetDirty(button);
    }

    private static void Hide(GameObject go)
    {
        if (go == null)
            return;
        Undo.RecordObject(go, "Esconder painel");
        go.SetActive(false);
    }

    private static void SetupZone(GameObject go, HangarZoneType type, int slot)
    {
        if (go.GetComponent<Collider>() == null)
            Undo.AddComponent<BoxCollider>(go);
        bool existed = go.GetComponent<HangarClickZone>() != null;
        var zone = Ensure<HangarClickZone>(go);
        if (existed && s_fillOnly)
            return;
        var so = new SerializedObject(zone);
        so.FindProperty("_type").intValue = (int)type;
        so.FindProperty("_weaponSlot").intValue = slot;
        so.ApplyModifiedProperties();
    }

    private static RectTransform NewUI(string name, Transform parent, params Type[] components)
    {
        var go = new GameObject(name, new[] { typeof(RectTransform) }.Concat(components).ToArray());
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(go, name);
        return (RectTransform)go.transform;
    }

    private Button CreateTab(string name, string label, float left)
    {
        RectTransform rect = NewUI(name, _shopPanel, typeof(Image), typeof(Button));
        rect.anchorMin = new Vector2(left, 1f);
        rect.anchorMax = new Vector2(left + 0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(4f, -64f);
        rect.offsetMax = new Vector2(-4f, -4f);

        RectTransform textRect = NewUI("Text (TMP)", rect, typeof(TextMeshProUGUI));
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = textRect.offsetMax = Vector2.zero;
        var text = textRect.GetComponent<TextMeshProUGUI>();
        text.text = label;
        text.color = Color.black;
        text.fontSize = 28f;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return rect.GetComponent<Button>();
    }

    private ScrollRect CreateList()
    {
        GameObject go = DefaultControls.CreateScrollView(new DefaultControls.Resources());
        go.name = "UpgradeList";
        go.transform.SetParent(_shopPanel, false);
        Undo.RegisterCreatedObjectUndo(go, "UpgradeList");
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(4f, 4f);
        rect.offsetMax = new Vector2(-4f, -72f);

        var scroll = go.GetComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.scrollSensitivity = 30f;
        if (scroll.horizontalScrollbar != null)
        {
            scroll.horizontalScrollbar.gameObject.SetActive(false);
            scroll.horizontalScrollbar = null;
        }
        return scroll;
    }

    private TMP_Text FindOrCreateLabel(string name, float y)
    {
        TMP_Text existing = Get<TMP_Text>(_canvas.transform, name);
        if (existing != null)
            return existing;

        RectTransform rect = NewUI(name, _canvas.transform, typeof(TextMeshProUGUI));
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(300f, 50f);
        rect.anchoredPosition = new Vector2(-24f, y);
        var text = rect.GetComponent<TextMeshProUGUI>();
        text.text = "0";
        text.fontSize = 36f;
        text.alignment = TextAlignmentOptions.MidlineRight;
        text.raycastTarget = false;
        return text;
    }

    private void EnsureActions()
    {
        InputActionAsset actions = InputSystem.actions;
        bool needScroll = actions == null || actions.FindAction("WeaponWallScroll") == null;
        bool needRotate = actions == null || actions.FindAction("RotateUpgrade") == null;
        bool needUninstall = actions == null || actions.FindAction("UninstallUpgrade") == null;
        if (!needScroll && !needRotate && !needUninstall)
            return;

        string path = actions != null ? AssetDatabase.GetAssetPath(actions) : null;
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".inputactions"))
        {
            if (needScroll)
                _warnings.Add("Não consegui criar o input do scroll. Cria à mão a action WeaponWallScroll (Value, Axis, Mouse > Scroll > Y).");
            if (needRotate)
                _warnings.Add("Não consegui criar o input de rodar. Cria à mão a action RotateUpgrade (Button, tecla R).");
            if (needUninstall)
                _warnings.Add("Não consegui criar o input de devolver. Cria à mão a action UninstallUpgrade (Button, botão direito do rato).");
            return;
        }

        InputActionAsset copy = InputActionAsset.FromJson(File.ReadAllText(path));
        InputActionMap map = copy.FindActionMap("Hangar") ?? copy.AddActionMap("Hangar");
        if (needScroll)
            map.AddAction("WeaponWallScroll", InputActionType.Value, expectedControlLayout: "Axis").AddBinding("<Mouse>/scroll/y");
        if (needRotate)
            map.AddAction("RotateUpgrade", InputActionType.Button).AddBinding("<Keyboard>/r");
        if (needUninstall)
            map.AddAction("UninstallUpgrade", InputActionType.Button).AddBinding("<Mouse>/rightButton");
        File.WriteAllText(path, copy.ToJson());
        DestroyImmediate(copy);
        AssetDatabase.ImportAsset(path);
    }

    private void CheckData(WeaponCatalog catalog, WeaponStorage storage, WeaponLoadout loadout, WeaponShop shop, UpgradeShop upShop)
    {
        if (catalog.Weapons == null || catalog.Weapons.Length == 0)
            _warnings.Add("O WeaponCatalog está vazio. Cria as tuas armas (Create > Game > Weapons > Weapon Data) e mete-as lá.");
        else
            foreach (WeaponData w in catalog.Weapons)
                if (w != null && shop.GetCost(w) == null)
                    _warnings.Add("A arma '" + w.name + "' não tem preço no WeaponShop, por isso está grátis.");

        if (upShop.Catalog == null || upShop.Catalog.Length == 0)
            _warnings.Add("Não há upgrades à venda. Cria upgrades (Create > Game > Upgrades > Upgrade) e mete-os no UpgradeShop e no UpgradeCatalog.");
        else
            foreach (UpgradeData u in upShop.Catalog)
                if (u != null && u.Shape == null)
                    _warnings.Add("O upgrade '" + u.name + "' não tem Shape, não vai dar para o meter na grelha.");

        if (new SerializedObject(storage).FindProperty("_startWeapons").arraySize == 0)
            _warnings.Add("Não tens armas iniciais. Se queres começar com alguma, mete-a no Start Weapons do WeaponStorage e do WeaponLoadout.");
    }
}
