using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Cria na cena a UI do bloqueio de alvo e dos planetas (antes construida por codigo em runtime).
// Colocar numa pasta Editor. Todos os metodos reaproveitam o que ja existir na cena.
public static class HudUiBuilder
{
    private const string TargetLockCanvasName = "TargetLockCanvas";
    private const string PlanetPromptCanvasName = "PlanetPromptCanvas";

    // Canvas "TargetLockCanvas" com o componente TargetLockUI. Os sprites sao PNG guardados em <pasta>/TargetLock.
    public static TargetLockUI EnsureTargetLockUI(string spriteFolder)
    {
        TargetLockUI existing = UnityEngine.Object.FindFirstObjectByType<TargetLockUI>(FindObjectsInactive.Include);

        if (existing != null)
            return existing;

        string folder = $"{spriteFolder.TrimEnd('/')}/TargetLock";
        EditorAssetUtility.EnsureFolder(folder);

        Sprite square = LoadOrCreateSprite(folder, "TargetLock_Square", 64,
            (x, y, s) => Mathf.Min(Mathf.Min(x, y), Mathf.Min(s - 1 - x, s - 1 - y)) < 3);

        Sprite brackets = LoadOrCreateSprite(folder, "TargetLock_Brackets", 64, (x, y, s) =>
        {
            int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(s - 1 - x, s - 1 - y));

            if (edge >= 3)
                return false;

            int cx = Mathf.Min(x, s - 1 - x);
            int cy = Mathf.Min(y, s - 1 - y);
            return cx < 16 || cy < 16;
        });

        Sprite flat = LoadOrCreateSprite(folder, "TargetLock_Flat", 4, (x, y, s) => true);

        Sprite ring = LoadOrCreateSprite(folder, "TargetLock_Ring", 64, (x, y, s) =>
        {
            float c = (s - 1) * 0.5f;
            float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
            return (d <= c && d >= c - 4f) || d <= 4f;
        });

        GameObject canvasObject = CreateOverlayCanvas(TargetLockCanvasName, 200);
        TargetLockUI ui = Undo.AddComponent<TargetLockUI>(canvasObject);

        RectTransform root = CreateRect("Root", canvasObject.transform);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        RectTransform line = CreateImage("Line", root, flat, out Image lineImage);
        RectTransform targetBox = CreateImage("TargetBox", root, brackets, out Image targetImage);
        RectTransform leadBox = CreateImage("LeadBox", root, square, out Image leadImage);
        RectTransform predictBox = CreateImage("PredictedPosition", root, ring, out Image predictImage);

        TMP_Text distance = CreateLabel("Distance", targetBox, 16, FontStyles.Normal, TextAlignmentOptions.Top,
            new Vector2(120f, 24f));
        RectTransform distanceRect = distance.rectTransform;
        distanceRect.anchorMin = new Vector2(0.5f, 0f);
        distanceRect.anchorMax = new Vector2(0.5f, 0f);
        distanceRect.pivot = new Vector2(0.5f, 1f);
        distanceRect.anchoredPosition = new Vector2(0f, -4f);

        EditorAssetUtility.SetObject(ui, "_root", root);
        EditorAssetUtility.SetObject(ui, "_line", line);
        EditorAssetUtility.SetObject(ui, "_lineImage", lineImage);
        EditorAssetUtility.SetObject(ui, "_targetBox", targetBox);
        EditorAssetUtility.SetObject(ui, "_targetImage", targetImage);
        EditorAssetUtility.SetObject(ui, "_distanceLabel", distance);
        EditorAssetUtility.SetObject(ui, "_leadBox", leadBox);
        EditorAssetUtility.SetObject(ui, "_leadImage", leadImage);
        EditorAssetUtility.SetObject(ui, "_predictBox", predictBox);
        EditorAssetUtility.SetObject(ui, "_predictImage", predictImage);

        // Comeca escondida: o TargetLockSystem mostra-a quando ha um alvo.
        root.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log($"Game Tools: UI do bloqueio de alvo criada ('{TargetLockCanvasName}').", canvasObject);
        return ui;
    }

    // Canvas "PlanetPromptCanvas" com o componente PlanetPromptView e os dois textos TMP.
    public static PlanetPromptView EnsurePlanetPromptView()
    {
        PlanetPromptView existing = UnityEngine.Object.FindFirstObjectByType<PlanetPromptView>(FindObjectsInactive.Include);

        if (existing != null)
            return existing;

        GameObject canvasObject = CreateOverlayCanvas(PlanetPromptCanvasName, 150);
        PlanetPromptView view = Undo.AddComponent<PlanetPromptView>(canvasObject);

        TMP_Text prompt = CreateLabel("Prompt", canvasObject.transform, 22, FontStyles.Bold,
            TextAlignmentOptions.Center, new Vector2(420f, 36f));
        TMP_Text info = CreateLabel("PlanetInfo", canvasObject.transform, 18, FontStyles.Bold,
            TextAlignmentOptions.Top, new Vector2(320f, 50f));

        EditorAssetUtility.SetObject(view, "_promptLabel", prompt);
        EditorAssetUtility.SetObject(view, "_infoLabel", info);

        prompt.gameObject.SetActive(false);
        info.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(canvasObject.scene);
        Debug.Log($"Game Tools: UI dos planetas criada ('{PlanetPromptCanvasName}').", canvasObject);
        return view;
    }

    private static GameObject CreateOverlayCanvas(string objectName, int sortingOrder)
    {
        GameObject canvasObject = new GameObject(objectName, typeof(Canvas));
        Undo.RegisterCreatedObjectUndo(canvasObject, $"Create {objectName}");

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        return canvasObject;
    }

    private static RectTransform CreateRect(string objectName, Transform parent)
    {
        GameObject rectObject = new GameObject(objectName, typeof(RectTransform));
        rectObject.transform.SetParent(parent, false);
        return (RectTransform)rectObject.transform;
    }

    private static RectTransform CreateImage(string objectName, Transform parent, Sprite sprite, out Image image)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);

        image = imageObject.GetComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;

        return (RectTransform)imageObject.transform;
    }

    private static TMP_Text CreateLabel(string objectName, Transform parent, float fontSize, FontStyles style,
        TextAlignmentOptions alignment, Vector2 size)
    {
        GameObject labelObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObject.transform.SetParent(parent, false);

        TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
        label.fontSize = fontSize;
        label.fontStyle = style;
        label.alignment = alignment;
        label.raycastTarget = false;
        label.text = string.Empty;
        label.rectTransform.sizeDelta = size;

        return label;
    }

    // Guarda o sprite como PNG (importado como Sprite) para a UI nao depender de texturas geradas em runtime.
    private static Sprite LoadOrCreateSprite(string folder, string spriteName, int size, Func<int, int, int, bool> fill)
    {
        string path = $"{folder}/{spriteName}.png";
        Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);

        if (existing != null)
            return existing;

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                pixels[y * size + x] = fill(x, y, size)
                    ? new Color32(255, 255, 255, 255)
                    : new Color32(255, 255, 255, 0);
            }
        }

        texture.SetPixels32(pixels);
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);

        AssetDatabase.ImportAsset(path);

        TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.spritePixelsPerUnit = 100f;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
