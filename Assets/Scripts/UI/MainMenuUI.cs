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

    [Header("Custom Art & Audio (Optional)")]
    [SerializeField] private Sprite customBackground;
    [SerializeField] private TMP_FontAsset customFont;
    [SerializeField] private AudioClip customMusic;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.65f;

    private Canvas uiCanvas;
    private Sprite backgroundSprite;
    private AudioSource musicSource;

    private void Awake()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        backgroundSprite = customBackground != null
            ? customBackground
            : Resources.Load<Sprite>("UI/MainMenu_Background");

        EnsureEventSystem();
        EnsureAudioListener();
        StartMenuMusic();
        BuildMenuUI();
    }

    private void OnDestroy()
    {
        if (uiCanvas != null) Destroy(uiCanvas.gameObject);
    }

    private void OnPlayClicked()
    {
        if (musicSource != null) musicSource.Stop();

        if (Application.CanStreamedLevelBeLoaded(gameplaySceneName))
            SceneManager.LoadScene(gameplaySceneName);
        else
            Debug.LogError($"[MainMenu] Scene '{gameplaySceneName}' is not in Build Settings. Run Tools > Main Menu > Create Main Menu Scene & Update Build Settings.");
    }

    private void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void StartMenuMusic()
    {
        AudioClip clip = customMusic != null
            ? customMusic
            : Resources.Load<AudioClip>("Audio/MainMenu_Music");

        if (clip == null) return;

        musicSource = GetComponent<AudioSource>();
        if (musicSource == null)
            musicSource = gameObject.AddComponent<AudioSource>();

        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.volume = musicVolume;
        musicSource.Play();
    }

    private void EnsureAudioListener()
    {
        if (FindAnyObjectByType<AudioListener>() != null) return;
        gameObject.AddComponent<AudioListener>();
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
        bgImg.sprite = backgroundSprite;
        bgImg.color = Color.white;
        bgImg.preserveAspect = false;

        GameObject btnStack = CreateObj("BottomRightButtons", canvasObj.transform);
        RectTransform brRt = btnStack.GetComponent<RectTransform>();
        brRt.anchorMin = new Vector2(1f, 0f);
        brRt.anchorMax = new Vector2(1f, 0f);
        brRt.pivot = new Vector2(1f, 0f);
        brRt.anchoredPosition = new Vector2(-145f, 95f);
        brRt.sizeDelta = new Vector2(380f, 210f);

        VerticalLayoutGroup vlg = btnStack.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 6f;
        vlg.childAlignment = TextAnchor.LowerCenter;
        vlg.childControlWidth = vlg.childControlHeight = vlg.childForceExpandWidth = vlg.childForceExpandHeight = false;

        CreateMenuButton(btnStack.transform, "PLAY", new Color(0.22f, 1f, 0.45f), OnPlayClicked);
        CreateMenuButton(btnStack.transform, "QUIT", new Color(1f, 0.30f, 0.30f), OnQuitClicked);
    }

    private void CreateMenuButton(Transform parent, string label, Color textColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = CreateObj($"{label}Button", parent);
        btnObj.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 96f);

        Image hitArea = btnObj.AddComponent<Image>();
        hitArea.color = Color.clear;

        TextMeshProUGUI shadowTxt = CreateText("Shadow", btnObj.transform, 86, new Color(0f, 0f, 0f, 0.92f), TextAlignmentOptions.Center);
        shadowTxt.text = label;
        shadowTxt.fontStyle = FontStyles.Bold | FontStyles.Italic;
        shadowTxt.characterSpacing = 4f;
        Stretch(shadowTxt.rectTransform, 6f, -6f, -6f, 6f);

        TextMeshProUGUI txt = CreateText("Label", btnObj.transform, 86, textColor, TextAlignmentOptions.Center);
        txt.text = label;
        txt.fontStyle = FontStyles.Bold | FontStyles.Italic;
        txt.characterSpacing = 4f;
        Stretch(txt.rectTransform, 0, 0, 0, 0);

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = txt;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.94f, 0.55f, 1f);
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
        btn.colors = cb;
        btn.onClick.AddListener(onClick);
    }

    private static GameObject CreateObj(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private TextMeshProUGUI CreateText(string name, Transform parent, int size, Color color, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = CreateObj(name, parent).AddComponent<TextMeshProUGUI>();
        if (customFont != null) t.font = customFont;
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
