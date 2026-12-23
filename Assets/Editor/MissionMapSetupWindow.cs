using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Tools/Mission Map Setup: prepara a cena do mapa de missões (EventSystem, janela de confirmação,
/// controlador, zonas nas secções do mapa e Build Settings). Só preenche o que falta:
/// nunca apaga nem substitui o que já tens. Põe este ficheiro numa pasta Editor.
/// </summary>
public class MissionMapSetupWindow : EditorWindow
{
    private const string MissionsFolder = "Assets/Data/Missions";

    private string _hangarScene = "Ship_Upgrades";
    private string _missionScene = string.Empty;
    private bool _createMissionAssets = true;
    private bool _updateBuildSettings = true;
    private bool _createEventSystem = true;
    private Vector2 _scroll;
    private readonly List<string> _log = new List<string>();

    [MenuItem("Tools/Mission Map Setup")]
    private static void Open()
    {
        GetWindow<MissionMapSetupWindow>("Mission Map Setup");
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "Abre a cena do mapa (Mission_Map). Só preenche o que falta: nada que já exista é apagado ou substituído.",
            MessageType.Info);

        EditorGUILayout.Space();
        _hangarScene = EditorGUILayout.TextField(new GUIContent("Cena do hangar", "Cena aberta depois de confirmar a missão."), _hangarScene);
        _missionScene = EditorGUILayout.TextField(new GUIContent("Cena da missão (por defeito)", "Usada nos MissionData novos. Vazio = a missão fica indisponível (realce vermelho) até lhe pores uma cena."), _missionScene);
        _updateBuildSettings = EditorGUILayout.ToggleLeft("Acrescentar as cenas aos Build Settings (só acrescenta)", _updateBuildSettings);
        _createEventSystem = EditorGUILayout.ToggleLeft("Criar EventSystem se esta cena não tiver (desliga se já tens um persistente)", _createEventSystem);

        EditorGUILayout.Space();

        if (GUILayout.Button("1. Preparar a cena (EventSystem, janela, controlador)", GUILayout.Height(28)))
        {
            Run(SetupScene);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("2. Secções do mapa", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Seleciona na Hierarchy os objetos que são secções do mapa e carrega no botão.", EditorStyles.wordWrappedMiniLabel);
        _createMissionAssets = EditorGUILayout.ToggleLeft("Criar um MissionData para cada secção sem missão", _createMissionAssets);

        using (new EditorGUI.DisabledScope(Selection.gameObjects.Length == 0))
        {
            if (GUILayout.Button("Adicionar MissionZone aos " + Selection.gameObjects.Length + " objetos selecionados", GUILayout.Height(28)))
                Run(SetupZones);
        }

        EditorGUILayout.Space();
        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        foreach (string line in _log)
            EditorGUILayout.LabelField(line, EditorStyles.wordWrappedLabel);

        EditorGUILayout.EndScrollView();
    }

    private void Run(System.Action action)
    {
        _log.Clear();
        action();

        foreach (string line in _log)
            Debug.Log("[Mission Map Setup] " + line);

        Repaint();
    }

    private void Ok(string text) { _log.Add("✔ " + text); }
    private void Skip(string text) { _log.Add("• " + text); }
    private void Warn(string text) { _log.Add("! " + text); }

    // ----------------------------------------------------------- cena

    private void SetupScene()
    {
        bool changed = false;

        if (_createEventSystem)
            changed |= EnsureEventSystem();
        else
            Skip("EventSystem: não toquei (opção desligada).");
        Canvas canvas = EnsureCanvas(ref changed);
        MissionConfirmPanel panel = EnsureConfirmPanel(canvas, ref changed);
        changed |= EnsureController(panel);

        if (_updateBuildSettings)
            EnsureBuildSettings();

        if (changed)
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Warn("Falta uma edição manual no HangarStartPanel (método Launch): usar MissionSelection.Current.SceneName. Está no passo a passo.");
        Ok("Agora seleciona as secções do mapa e usa o passo 2.");
    }

    private bool EnsureEventSystem()
    {
        EventSystem existing = FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);

        if (existing != null)
        {
            Skip("EventSystem já existe.");

            if (existing.GetComponent<InputSystemUIInputModule>() == null)
                Warn("O EventSystem não tem InputSystemUIInputModule: os botões podem não responder. Não mexi.");

            return false;
        }

        GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        Undo.RegisterCreatedObjectUndo(go, "Criar EventSystem");
        Ok("EventSystem criado (com InputSystemUIInputModule).");
        return true;
    }

    private Canvas EnsureCanvas(ref bool changed)
    {
        Canvas existing = FindFirstObjectByType<Canvas>(FindObjectsInactive.Include);

        if (existing != null)
        {
            Skip("Canvas já existe ('" + existing.name + "'): vou usá-lo.");
            return existing.rootCanvas;
        }

        GameObject go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(go, "Criar Canvas");

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        Ok("Canvas criado.");
        changed = true;
        return canvas;
    }

    private MissionConfirmPanel EnsureConfirmPanel(Canvas canvas, ref bool changed)
    {
        MissionConfirmPanel existing = FindFirstObjectByType<MissionConfirmPanel>(FindObjectsInactive.Include);

        if (existing != null)
        {
            Skip("MissionConfirmPanel já existe em '" + existing.name + "': não mexi na janela.");
            return existing;
        }

        // Janela (aparece e desaparece).
        GameObject window = new GameObject("ConfirmWindow", typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(window, "Criar ConfirmWindow");
        window.transform.SetParent(canvas.transform, false);

        RectTransform windowRt = (RectTransform)window.transform;
        windowRt.anchorMin = windowRt.anchorMax = new Vector2(0.5f, 0.5f);
        windowRt.pivot = new Vector2(0.5f, 0.5f);
        windowRt.sizeDelta = new Vector2(760f, 400f);
        windowRt.anchoredPosition = Vector2.zero;
        window.GetComponent<Image>().color = new Color(0.05f, 0.07f, 0.1f, 0.92f);

        TMP_Text title = CreateText(window.transform, "Title", "Iniciar a missão?", 38f, FontStyles.Bold,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(-60f, 70f));

        TMP_Text description = CreateText(window.transform, "Description", string.Empty, 26f, FontStyles.Normal,
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(-80f, 150f));
        description.alignment = TextAlignmentOptions.Top;

        Button confirm = CreateButton(window.transform, "ConfirmButton", "Confirmar", new Vector2(-140f, 50f), new Color(0.2f, 0.6f, 0.9f, 1f));
        Button cancel = CreateButton(window.transform, "CancelButton", "Cancelar", new Vector2(140f, 50f), new Color(0.35f, 0.35f, 0.4f, 1f));

        // Objeto sempre ativo com o script (a janela é que se esconde).
        GameObject holder = new GameObject("MissionConfirm");
        Undo.RegisterCreatedObjectUndo(holder, "Criar MissionConfirm");
        holder.transform.SetParent(canvas.transform, false);

        MissionConfirmPanel panel = holder.AddComponent<MissionConfirmPanel>();
        SerializedObject so = new SerializedObject(panel);
        so.FindProperty("_root").objectReferenceValue = window;
        so.FindProperty("_titleText").objectReferenceValue = title;
        so.FindProperty("_descriptionText").objectReferenceValue = description;
        so.FindProperty("_confirmButton").objectReferenceValue = confirm;
        so.FindProperty("_cancelButton").objectReferenceValue = cancel;
        so.ApplyModifiedProperties();

        Ok("Janela de confirmação criada (ConfirmWindow + MissionConfirm). Muda o aspeto à vontade.");
        changed = true;
        return panel;
    }

    private bool EnsureController(MissionConfirmPanel panel)
    {
        MissionMapController existing = FindFirstObjectByType<MissionMapController>(FindObjectsInactive.Include);

        if (existing == null)
        {
            GameObject go = new GameObject("MissionMap");
            Undo.RegisterCreatedObjectUndo(go, "Criar MissionMap");
            existing = go.AddComponent<MissionMapController>();

            SerializedObject created = new SerializedObject(existing);
            created.FindProperty("_confirmPanel").objectReferenceValue = panel;
            created.FindProperty("_hangarSceneName").stringValue = _hangarScene;
            created.ApplyModifiedProperties();

            Ok("Objeto 'MissionMap' criado com o MissionMapController.");
            return true;
        }

        SerializedObject so = new SerializedObject(existing);
        SerializedProperty panelProp = so.FindProperty("_confirmPanel");

        if (panelProp.objectReferenceValue == null && panel != null)
        {
            Undo.RecordObject(existing, "Preencher MissionMapController");
            panelProp.objectReferenceValue = panel;
            so.ApplyModifiedProperties();
            Ok("MissionMapController: janela de confirmação ligada.");
            return true;
        }

        Skip("MissionMapController já existe e está preenchido.");
        return false;
    }

    private void EnsureBuildSettings()
    {
        List<string> wanted = new List<string>();
        string current = SceneManager.GetActiveScene().path;

        if (!string.IsNullOrEmpty(current))
            wanted.Add(current);
        else
            Warn("A cena aberta ainda não foi gravada: grava-a e corre outra vez para a pôr nos Build Settings.");

        AddIfSceneExists(wanted, _hangarScene);
        AddIfSceneExists(wanted, _missionScene);

        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bool changed = false;

        foreach (string path in wanted)
        {
            if (scenes.Exists(s => s.path == path))
            {
                Skip("Build Settings já tem " + path + ".");
                continue;
            }

            scenes.Add(new EditorBuildSettingsScene(path, true));
            Ok("Build Settings: acrescentei " + path + " (no fim, sem mexer na ordem).");
            changed = true;
        }

        if (changed)
            EditorBuildSettings.scenes = scenes.ToArray();
    }

    private void AddIfSceneExists(List<string> list, string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
            return;

        foreach (string guid in AssetDatabase.FindAssets("t:Scene " + sceneName))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            if (Path.GetFileNameWithoutExtension(path) == sceneName)
            {
                list.Add(path);
                return;
            }
        }

        Warn("Não encontrei a cena '" + sceneName + "' no projeto: confirma o nome.");
    }

    // ----------------------------------------------------------- zonas

    private void SetupZones()
    {
        bool changed = false;

        foreach (GameObject go in Selection.gameObjects)
        {
            if (!go.scene.IsValid())
            {
                Warn("'" + go.name + "' não é um objeto da cena: ignorei.");
                continue;
            }

            changed |= SetupZone(go);
        }

        if (changed)
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    private bool SetupZone(GameObject go)
    {
        bool changed = false;

        if (go.GetComponent<Collider>() == null)
        {
            AddCollider(go);
            Ok("'" + go.name + "': collider adicionado.");
            changed = true;
        }

        MissionZone zone = go.GetComponent<MissionZone>();

        if (zone == null)
        {
            zone = Undo.AddComponent<MissionZone>(go);
            Ok("'" + go.name + "': MissionZone adicionado.");
            changed = true;
        }
        else
        {
            Skip("'" + go.name + "' já tem MissionZone.");
        }

        SerializedObject so = new SerializedObject(zone);
        Undo.RecordObject(zone, "Preencher MissionZone");

        SerializedProperty tint = so.FindProperty("_tintRenderers");

        if (tint.arraySize == 0)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            tint.arraySize = renderers.Length;

            for (int k = 0; k < renderers.Length; k++)
                tint.GetArrayElementAtIndex(k).objectReferenceValue = renderers[k];

            if (renderers.Length > 0)
                Ok("'" + go.name + "': " + renderers.Length + " renderer(s) ligados ao realce.");
        }

        SerializedProperty missionProp = so.FindProperty("_mission");

        if (missionProp.objectReferenceValue == null && _createMissionAssets)
        {
            missionProp.objectReferenceValue = FindOrCreateMission(go.name);
            changed = true;
        }
        else if (missionProp.objectReferenceValue == null)
        {
            Warn("'" + go.name + "' ainda não tem missão: arrasta um MissionData para a zona.");
        }

        so.ApplyModifiedProperties();
        return changed;
    }

    private MissionData FindOrCreateMission(string objectName)
    {
        string safeName = SanitizeName(objectName);
        string path = MissionsFolder + "/" + safeName + "_Mission.asset";

        MissionData existing = AssetDatabase.LoadAssetAtPath<MissionData>(path);
        if (existing != null)
        {
            Skip("Já existia " + path + ": reutilizado.");
            return existing;
        }

        EnsureFolder(MissionsFolder);

        MissionData mission = CreateInstance<MissionData>();
        AssetDatabase.CreateAsset(mission, path);

        SerializedObject so = new SerializedObject(mission);
        so.FindProperty("_id").stringValue = safeName;
        so.FindProperty("_displayName").stringValue = objectName;
        so.FindProperty("_description").stringValue = "Descrição da missão.";
        so.FindProperty("_sceneName").stringValue = _missionScene;
        so.ApplyModifiedProperties();

        AssetDatabase.SaveAssets();
        Ok("Missão criada: " + path + (string.IsNullOrEmpty(_missionScene)
            ? " (sem cena: a secção fica a vermelho até lhe pores uma cena)."
            : " (cena '" + _missionScene + "')."));
        return mission;
    }

    private static void AddCollider(GameObject go)
    {
        if (go.GetComponent<MeshFilter>() != null)
        {
            Undo.AddComponent<MeshCollider>(go);
            return;
        }

        BoxCollider box = Undo.AddComponent<BoxCollider>(go);
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        Vector3 scale = go.transform.lossyScale;
        box.center = go.transform.InverseTransformPoint(bounds.center);
        box.size = new Vector3(
            bounds.size.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)),
            bounds.size.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)),
            bounds.size.z / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));
    }

    // ----------------------------------------------------------- UI helpers

    private static TMP_Text CreateText(Transform parent, string name, string text, float size, FontStyles style,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 sizeDelta)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = sizeDelta;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = position;
        rt.sizeDelta = new Vector2(240f, 64f);

        Image image = go.GetComponent<Image>();
        image.color = color;

        CreateText(go.transform, "Label", label, 28f, FontStyles.Bold,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        return button;
    }

    private static string SanitizeName(string value)
    {
        char[] chars = value.ToCharArray();

        for (int i = 0; i < chars.Length; i++)
        {
            if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '_' && chars[i] != '-')
                chars[i] = '_';
        }

        return new string(chars);
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder))
            return;

        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }
}
