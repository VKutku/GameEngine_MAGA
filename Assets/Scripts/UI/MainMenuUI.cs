using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string gameplaySceneName = "City_Playtest";

    [Header("Branding (Swappable)")]
    [SerializeField] private string gameTitle = "DEADZONE EXTRACTION";
    [SerializeField] private string subtitleText = "SURVIVE   •   LOOT   •   EXTRACT";

    [Header("Custom Art Assets (Optional)")]
    [SerializeField] private Sprite customBackground;
    [SerializeField] private Sprite customLogo;
    [SerializeField] private Sprite customButtonSprite;

    private Canvas uiCanvas;
    private Sprite defaultFrameSprite;
    private GameObject controlsPanel;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        defaultFrameSprite = customButtonSprite != null
            ? customButtonSprite
            : Resources.Load<Sprite>("UI/UI_InventoryFrame");

        EnsureEventSystem();
        BuildMenuUI();
    }

    private void OnDestroy()
    {
        if (uiCanvas != null) Destroy(uiCanvas.gameObject);
    }

    private void OnPlayClicked()
    {
        if (Application.CanStreamedLevelBeLoaded(gameplaySceneName))
            SceneManager.LoadScene(gameplaySceneName);
        else
            Debug.LogError($"[MainMenu] Scene '{gameplaySceneName}' is not in Build Settings. Run Tools > Main Menu > Create Main Menu Scene & Update Build Settings.");
    }

    private void OnControlsClicked()
    {
        if (controlsPanel != null)
            controlsPanel.SetActive(!controlsPanel.activeSelf);
    }

    private void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    private void BuildMenuUI()
    {
        GameObject canvasObj = new GameObject("MainMenuCanvas");
        uiCanvas = canvasObj.AddComponent<Canvas>();
        uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        uiCanvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject bgObj = CreateObj("Background", canvasObj.transform);
        Stretch(bgObj.GetComponent<RectTransform>(), 0, 0, 0, 0);
        Image bgImg = bgObj.AddComponent<Image>();
        if (customBackground != null)
        {
            bgImg.sprite = customBackground;
            bgImg.color = Color.white;
        }
        else
        {
            bgImg.sprite = CreateGradientSprite();
            bgImg.color = Color.white;
        }

        GameObject vignette = CreateObj("LeftAccent", canvasObj.transform);
        RectTransform lRt = vignette.GetComponent<RectTransform>();
        lRt.anchorMin = new Vector2(0f, 0f);
        lRt.anchorMax = new Vector2(0f, 1f);
        lRt.pivot = new Vector2(0f, 0.5f);
        lRt.sizeDelta = new Vector2(10f, 0f);
        vignette.AddComponent<Image>().color = new Color(0.98f, 0.80f, 0.16f, 0.9f);

        GameObject centerCol = CreateObj("MenuContent", canvasObj.transform);
        RectTransform cRt = centerCol.GetComponent<RectTransform>();
        cRt.anchorMin = cRt.anchorMax = cRt.pivot = new Vector2(0.5f, 0.5f);
        cRt.sizeDelta = new Vector2(720f, 640f);

        if (customLogo != null)
        {
            GameObject logoObj = CreateObj("Logo", centerCol.transform);
            RectTransform lgRt = logoObj.GetComponent<RectTransform>();
            lgRt.anchorMin = lgRt.anchorMax = lgRt.pivot = new Vector2(0.5f, 1f);
            lgRt.anchoredPosition = new Vector2(0f, -10f);
            lgRt.sizeDelta = new Vector2(560f, 180f);
            Image lgImg = logoObj.AddComponent<Image>();
            lgImg.sprite = customLogo;
            lgImg.preserveAspect = true;
            lgImg.raycastTarget = false;
        }
        else
        {
            TextMeshProUGUI titleTmp = CreateText("Title", centerCol.transform, 64, Color.white, TextAlignmentOptions.Center);
            titleTmp.text = gameTitle;
            titleTmp.fontStyle = FontStyles.Bold;
            RectTransform tRt = titleTmp.rectTransform;
            tRt.anchorMin = new Vector2(0f, 1f);
            tRt.anchorMax = new Vector2(1f, 1f);
            tRt.pivot = new Vector2(0.5f, 1f);
            tRt.anchoredPosition = new Vector2(0f, -20f);
            tRt.sizeDelta = new Vector2(0f, 84f);

            GameObject divider = CreateObj("Divider", centerCol.transform);
            RectTransform dRt = divider.GetComponent<RectTransform>();
            dRt.anchorMin = dRt.anchorMax = dRt.pivot = new Vector2(0.5f, 1f);
            dRt.anchoredPosition = new Vector2(0f, -112f);
            dRt.sizeDelta = new Vector2(360f, 4f);
            divider.AddComponent<Image>().color = new Color(0.98f, 0.80f, 0.16f, 1f);

            TextMeshProUGUI subTmp = CreateText("Subtitle", centerCol.transform, 20, new Color(0.72f, 0.78f, 0.86f), TextAlignmentOptions.Center);
            subTmp.text = subtitleText;
            subTmp.fontStyle = FontStyles.Bold;
            RectTransform sRt = subTmp.rectTransform;
            sRt.anchorMin = new Vector2(0f, 1f);
            sRt.anchorMax = new Vector2(1f, 1f);
            sRt.pivot = new Vector2(0.5f, 1f);
            sRt.anchoredPosition = new Vector2(0f, -130f);
            sRt.sizeDelta = new Vector2(0f, 34f);
        }

        GameObject btnStack = CreateObj("ButtonStack", centerCol.transform);
        RectTransform bsRt = btnStack.GetComponent<RectTransform>();
        bsRt.anchorMin = bsRt.anchorMax = bsRt.pivot = new Vector2(0.5f, 0.5f);
        bsRt.anchoredPosition = new Vector2(0f, -70f);
        bsRt.sizeDelta = new Vector2(360f, 270f);

        VerticalLayoutGroup vlg = btnStack.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 20f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = vlg.childControlHeight = vlg.childForceExpandWidth = vlg.childForceExpandHeight = false;

        CreateMenuButton(btnStack.transform, "PLAY", new Color(0.24f, 0.94f, 0.46f), OnPlayClicked);
        CreateMenuButton(btnStack.transform, "CONTROLS", Color.white, OnControlsClicked);
        CreateMenuButton(btnStack.transform, "QUIT", new Color(0.96f, 0.36f, 0.36f), OnQuitClicked);

        BuildControlsOverlay(canvasObj.transform);
        controlsPanel.SetActive(false);
    }

    private void CreateMenuButton(Transform parent, string label, Color textColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = CreateObj($"{label}Button", parent);
        btnObj.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 74f);

        Image img = btnObj.AddComponent<Image>();
        img.sprite = defaultFrameSprite;
        img.type = defaultFrameSprite != null ? Image.Type.Sliced : Image.Type.Simple;
        img.color = Color.white;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.84f, 0.92f, 1f, 1f);
        cb.pressedColor = new Color(0.66f, 0.76f, 0.86f, 1f);
        btn.colors = cb;
        btn.onClick.AddListener(onClick);

        TextMeshProUGUI txt = CreateText("Label", btnObj.transform, 26, textColor, TextAlignmentOptions.Center);
        txt.text = label;
        txt.fontStyle = FontStyles.Bold;
        Stretch(txt.rectTransform, 0, 0, 0, 0);
    }

    private void BuildControlsOverlay(Transform parent)
    {
        controlsPanel = CreateObj("ControlsOverlay", parent);
        Stretch(controlsPanel.GetComponent<RectTransform>(), 0, 0, 0, 0);
        controlsPanel.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.05f, 0.85f);

        GameObject card = CreateObj("ControlsCard", controlsPanel.transform);
        RectTransform cRt = card.GetComponent<RectTransform>();
        cRt.anchorMin = cRt.anchorMax = cRt.pivot = new Vector2(0.5f, 0.5f);
        cRt.sizeDelta = new Vector2(560f, 520f);
        Image cardImg = card.AddComponent<Image>();
        cardImg.sprite = defaultFrameSprite;
        cardImg.type = defaultFrameSprite != null ? Image.Type.Sliced : Image.Type.Simple;
        cardImg.color = Color.white;

        TextMeshProUGUI header = CreateText("Header", card.transform, 28, new Color(0.98f, 0.80f, 0.16f), TextAlignmentOptions.Center);
        header.text = "CONTROLS";
        header.fontStyle = FontStyles.Bold;
        RectTransform hRt = header.rectTransform;
        hRt.anchorMin = new Vector2(0f, 1f);
        hRt.anchorMax = new Vector2(1f, 1f);
        hRt.pivot = new Vector2(0.5f, 1f);
        hRt.anchoredPosition = new Vector2(0f, -26f);
        hRt.sizeDelta = new Vector2(-40f, 38f);

        TextMeshProUGUI body = CreateText("Body", card.transform, 19, new Color(0.90f, 0.93f, 0.97f), TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        body.lineSpacing = 14f;
        body.text =
            "WASD / Space  —  Move & Jump\n" +
            "Shift / Ctrl  —  Sprint, Crouch & Slide\n" +
            "Q / E  —  Lean Left / Right\n" +
            "1 / 2 / 3  —  Rifle / Pistol / Melee\n" +
            "4  —  Grappling Hook\n" +
            "5  —  Use Medical Item (Heal / Adrenaline)\n" +
            "R  —  Reload Weapon\n" +
            "I  —  Open Inventory\n" +
            "E  —  Open Loot Chest\n" +
            "F  —  Extract at Exit Point";
        Stretch(body.rectTransform, 42, 92, 42, 78);

        GameObject closeObj = CreateObj("CloseButton", card.transform);
        RectTransform clRt = closeObj.GetComponent<RectTransform>();
        clRt.anchorMin = clRt.anchorMax = clRt.pivot = new Vector2(0.5f, 0f);
        clRt.anchoredPosition = new Vector2(0f, 26f);
        clRt.sizeDelta = new Vector2(220f, 54f);
        Image clImg = closeObj.AddComponent<Image>();
        clImg.sprite = defaultFrameSprite;
        clImg.type = defaultFrameSprite != null ? Image.Type.Sliced : Image.Type.Simple;
        Button clBtn = closeObj.AddComponent<Button>();
        clBtn.targetGraphic = clImg;
        clBtn.onClick.AddListener(OnControlsClicked);

        TextMeshProUGUI clTxt = CreateText("Label", closeObj.transform, 20, Color.white, TextAlignmentOptions.Center);
        clTxt.text = "CLOSE";
        clTxt.fontStyle = FontStyles.Bold;
        Stretch(clTxt.rectTransform, 0, 0, 0, 0);
    }

    private static Sprite CreateGradientSprite()
    {
        Texture2D tex = new Texture2D(2, 64, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color bottom = new Color(0.05f, 0.07f, 0.11f, 1f);
        Color mid = new Color(0.08f, 0.11f, 0.17f, 1f);
        Color top = new Color(0.03f, 0.05f, 0.08f, 1f);

        for (int y = 0; y < 64; y++)
        {
            float t = y / 63f;
            Color c = t < 0.5f ? Color.Lerp(bottom, mid, t * 2f) : Color.Lerp(mid, top, (t - 0.5f) * 2f);
            tex.SetPixel(0, y, c);
            tex.SetPixel(1, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 2, 64), new Vector2(0.5f, 0.5f));
    }

    private static GameObject CreateObj(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, int size, Color color, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = CreateObj(name, parent).AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    private static void Stretch(RectTransform rt, float l, float b, float r, float t)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b);
        rt.offsetMax = new Vector2(-r, -t);
    }
}
