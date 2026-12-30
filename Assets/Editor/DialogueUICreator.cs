using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Janela que prepara os diálogos: estilo, caixa na cena e um diálogo de teste.
/// </summary>
public class DialogueUICreator : EditorWindow
{
    // Posições medidas nas imagens atuais (pixels, a partir do canto superior esquerdo).
    private const float ImageWidth = 842f;
    private const float ImageHeight = 595f;
    private const float Scale = 1.5f;
    private const string DataFolder = "Assets/Data/Dialogue";

    private Texture2D _background;
    private Texture2D _playerFrame;
    private Texture2D _allyFrame;
    private Texture2D _enemyFrame;
    private bool _addTest = true;

    /// <summary>Menu Tools > Diálogos > Configurar.</summary>
    [MenuItem("Tools/Diálogos/Configurar")]
    private static void Open()
    {
        GetWindow<DialogueUICreator>("Diálogos");
    }

    /// <summary>Preenche os campos com o estilo que já existir.</summary>
    private void OnEnable()
    {
        DialogueStyle style = FindStyle();

        if (style == null)
            return;

        SerializedObject data = new SerializedObject(style);
        _background = TextureOf(data, "_background");
        _playerFrame = TextureOf(data, "_playerFrame");
        _allyFrame = TextureOf(data, "_allyFrame");
        _enemyFrame = TextureOf(data, "_enemyFrame");
    }

    /// <summary>Desenha a janela.</summary>
    private void OnGUI()
    {
        EditorGUILayout.LabelField("Arrasta as imagens", EditorStyles.boldLabel);
        _background = Field("Fundo", _background);
        _playerFrame = Field("Moldura do player", _playerFrame);
        _allyFrame = Field("Moldura de aliado", _allyFrame);
        _enemyFrame = Field("Moldura de inimigo", _enemyFrame);
        _addTest = EditorGUILayout.Toggle("Criar diálogo de teste", _addTest);

        bool ready = _background != null && _playerFrame != null && _allyFrame != null && _enemyFrame != null;

        using (new EditorGUI.DisabledScope(!ready))
        {
            if (GUILayout.Button("Configurar esta cena"))
                Setup();
        }
    }

    /// <summary>Campo para arrastar uma imagem.</summary>
    private static Texture2D Field(string label, Texture2D value)
    {
        return (Texture2D)EditorGUILayout.ObjectField(label, value, typeof(Texture2D), false);
    }

    /// <summary>Faz tudo: estilo, caixa e, se pedido, o teste.</summary>
    private void Setup()
    {
        DialogueStyle style = SaveStyle();
        DialogueUI ui = CreateBox(style);

        if (ui == null)
            return;

        if (_addTest)
            CreateTest(ui);

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        Selection.activeGameObject = ui.gameObject;
        Debug.Log("Diálogos configurados. Grava a cena.", ui);
    }

    /// <summary>Cria ou atualiza o asset de estilo.</summary>
    private DialogueStyle SaveStyle()
    {
        DialogueStyle style = FindStyle();

        if (style == null)
        {
            style = CreateInstance<DialogueStyle>();
            EnsureFolder(DataFolder);
            AssetDatabase.CreateAsset(style, DataFolder + "/DialogueStyle.asset");
        }

        SerializedObject data = new SerializedObject(style);
        data.FindProperty("_background").objectReferenceValue = ToSprite(_background);
        data.FindProperty("_playerFrame").objectReferenceValue = ToSprite(_playerFrame);
        data.FindProperty("_allyFrame").objectReferenceValue = ToSprite(_allyFrame);
        data.FindProperty("_enemyFrame").objectReferenceValue = ToSprite(_enemyFrame);
        data.ApplyModifiedProperties();
        return style;
    }

    /// <summary>Cria a caixa na cena. Devolve a que existir se não for para substituir.</summary>
    private static DialogueUI CreateBox(DialogueStyle style)
    {
        DialogueUI existing = Object.FindFirstObjectByType<DialogueUI>();

        if (existing != null)
        {
            if (!EditorUtility.DisplayDialog("Caixa de diálogo", "Já existe uma nesta cena. Criar de novo?", "Criar de novo", "Manter"))
                return existing;

            Undo.DestroyObjectImmediate(existing.gameObject);
        }

        GameObject root = new GameObject("DialogueUI", typeof(Canvas), typeof(CanvasScaler));
        Undo.RegisterCreatedObjectUndo(root, "Criar caixa de diálogo");

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform panel = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
        panel.SetParent(root.transform, false);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(30f, -210f);
        panel.sizeDelta = new Vector2(ImageWidth * Scale, ImageHeight * Scale);

        // A ordem de criação é a ordem de desenho: fundo, retrato, moldura, textos.
        Image background = Picture("Background", panel, 0f, 0f, ImageWidth, ImageHeight);
        background.sprite = style.Background;
        Image portrait = Picture("Portrait", panel, 49f, 178f, 214f, 407f);
        portrait.preserveAspect = true;
        Image frame = Picture("Frame", panel, 0f, 0f, ImageWidth, ImageHeight);
        frame.sprite = style.FrameFor(DialogueSide.Ally);

        TMP_Text speaker = Label("Speaker", panel, 272f, 188f, 732f, 222f, 34f);
        TMP_Text text = Label("Text", panel, 272f, 228f, 732f, 374f, 30f);
        TMP_Text hint = Label("Hint", panel, 272f, 378f, 732f, 400f, 20f);
        hint.text = "Clica para continuar";
        hint.alignment = TextAlignmentOptions.Right;

        DialogueUI ui = root.AddComponent<DialogueUI>();
        SerializedObject data = new SerializedObject(ui);
        data.FindProperty("_panel").objectReferenceValue = panel.gameObject;
        data.FindProperty("_speakerLabel").objectReferenceValue = speaker;
        data.FindProperty("_textLabel").objectReferenceValue = text;
        data.FindProperty("_portrait").objectReferenceValue = portrait;
        data.FindProperty("_advanceHint").objectReferenceValue = hint.gameObject;
        data.FindProperty("_style").objectReferenceValue = style;
        data.FindProperty("_background").objectReferenceValue = background;
        data.FindProperty("_frame").objectReferenceValue = frame;
        data.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    /// <summary>Cria um diálogo de teste que arranca com o nível, se a cena ainda não tiver triggers.</summary>
    private static void CreateTest(DialogueUI ui)
    {
        if (Object.FindFirstObjectByType<DialogueTrigger>() != null)
            return;

        string path = DataFolder + "/Dialogo_Teste.asset";
        DialogueData dialogue = AssetDatabase.LoadAssetAtPath<DialogueData>(path);

        if (dialogue == null)
        {
            dialogue = CreateInstance<DialogueData>();
            EnsureFolder(DataFolder);
            AssetDatabase.CreateAsset(dialogue, path);

            SerializedObject data = new SerializedObject(dialogue);
            SerializedProperty lines = data.FindProperty("_lines");
            lines.arraySize = 3;
            Fill(lines.GetArrayElementAtIndex(0), DialogueSide.Ally, "Companheira", "Teste de aliado: moldura azul.");
            Fill(lines.GetArrayElementAtIndex(1), DialogueSide.Player, "Player", "Teste do player: moldura verde.");
            Fill(lines.GetArrayElementAtIndex(2), DialogueSide.Enemy, "Inimigo", "Teste de inimigo: moldura vermelha.");
            data.ApplyModifiedProperties();
        }

        GameObject trigger = new GameObject("Trigger_Teste");
        Undo.RegisterCreatedObjectUndo(trigger, "Criar diálogo de teste");

        SerializedObject component = new SerializedObject(trigger.AddComponent<DialogueTrigger>());
        component.FindProperty("_dialogue").objectReferenceValue = dialogue;
        component.FindProperty("_ui").objectReferenceValue = ui;
        component.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Escreve uma fala.</summary>
    private static void Fill(SerializedProperty line, DialogueSide side, string speaker, string text)
    {
        line.FindPropertyRelative("_side").enumValueIndex = (int)side;
        line.FindPropertyRelative("_speaker").stringValue = speaker;
        line.FindPropertyRelative("_text").stringValue = text;
    }

    /// <summary>Procura o estilo pelo tipo (o nome e a pasta podem mudar).</summary>
    private static DialogueStyle FindStyle()
    {
        string[] guids = AssetDatabase.FindAssets("t:DialogueStyle");

        return guids.Length > 0
            ? AssetDatabase.LoadAssetAtPath<DialogueStyle>(AssetDatabase.GUIDToAssetPath(guids[0]))
            : null;
    }

    /// <summary>Imagem do sprite guardado num campo do estilo.</summary>
    private static Texture2D TextureOf(SerializedObject data, string property)
    {
        Sprite sprite = data.FindProperty(property).objectReferenceValue as Sprite;
        return sprite != null ? sprite.texture : null;
    }

    /// <summary>Garante que a imagem está importada como Sprite e devolve-o.</summary>
    private static Sprite ToSprite(Texture2D texture)
    {
        string path = AssetDatabase.GetAssetPath(texture);
        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);

        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Cria a pasta, um nível de cada vez.</summary>
    private static void EnsureFolder(string folder)
    {
        string current = "Assets";

        foreach (string part in folder.Substring("Assets/".Length).Split('/'))
        {
            string next = current + "/" + part;

            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, part);

            current = next;
        }
    }

    /// <summary>Cria um filho que ocupa o retângulo dado em pixels da imagem original.</summary>
    private static RectTransform Area(string name, RectTransform parent, float left, float top, float right, float bottom)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(left / ImageWidth, 1f - bottom / ImageHeight);
        rect.anchorMax = new Vector2(right / ImageWidth, 1f - top / ImageHeight);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    /// <summary>Cria uma imagem.</summary>
    private static Image Picture(string name, RectTransform parent, float left, float top, float right, float bottom)
    {
        Image image = Area(name, parent, left, top, right, bottom).gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }

    /// <summary>Cria um texto TMP.</summary>
    private static TMP_Text Label(string name, RectTransform parent, float left, float top, float right, float bottom, float fontSize)
    {
        TextMeshProUGUI label = Area(name, parent, left, top, right, bottom).gameObject.AddComponent<TextMeshProUGUI>();
        label.fontSize = fontSize;
        label.raycastTarget = false;
        return label;
    }
}
