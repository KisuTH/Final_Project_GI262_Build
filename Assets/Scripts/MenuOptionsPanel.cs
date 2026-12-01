using UnityEngine;
using UnityEngine.EventSystems;
using ColorShiftKnight.Gameplay;

public sealed class MenuOptionsPanel : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private UnityEngine.UI.Button optionButton;
    [SerializeField] private UnityEngine.UI.Button startButton;
    [SerializeField] private UnityEngine.UI.Button backButton;
    [SerializeField] private UnityEngine.UI.Slider volumeSlider;
    [SerializeField] private UnityEngine.UI.Text volumeValue;
    private bool isOpen;
    private bool startWasInteractable;
    private bool optionWasInteractable;
    private UnityEngine.UI.Slider musicSlider;
    private UnityEngine.UI.Slider effectSlider;
    private UnityEngine.UI.Text musicValue;
    private UnityEngine.UI.Text effectValue;

    private UnityEngine.UI.ScrollRect optionsScroll;
    private UnityEngine.UI.Text resolutionValue;
    private readonly System.Collections.Generic.List<Vector2Int> resolutions = new System.Collections.Generic.List<Vector2Int>();
    private int resolutionIndex;
    private GameObject lastSelected;
    private UnityEngine.UI.Button applyResolutionButton;
    private bool applyingResolution;
#if UNITY_EDITOR
    private const string WidthPreference = "Game.EditorDisplay.Width";
    private const string HeightPreference = "Game.EditorDisplay.Height";
#else
    private const string WidthPreference = "Game.Display.Width";
    private const string HeightPreference = "Game.Display.Height";
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RestoreDisplaySize()
    {
#if UNITY_EDITOR
        SetDisplaySize(PlayerPrefs.GetInt(WidthPreference, 1980), PlayerPrefs.GetInt(HeightPreference, 1080));
#else
        if (!PlayerPrefs.HasKey(WidthPreference)) return;
        int width = PlayerPrefs.GetInt(WidthPreference);
        int height = PlayerPrefs.GetInt(HeightPreference);
        if (width >= 640 && height >= 360)
            SetDisplaySize(width, height);
#endif
    }

    private static void SetDisplaySize(int width, int height)
    {
#if UNITY_EDITOR
        SetGameViewSize(width, height);
#else
        // Windowed changes the actual window dimensions, unlike borderless fullscreen.
        Screen.SetResolution(width, height, FullScreenMode.Windowed);
#endif
    }

#if UNITY_EDITOR
    private static void SetGameViewSize(int width, int height)
    {
        // Unity has no public Game View sizing API. Keep this Editor-only adapter
        // isolated so builds use Screen.SetResolution without Editor dependencies.
        var assembly = typeof(UnityEditor.Editor).Assembly;
        var sizesType = assembly.GetType("UnityEditor.GameViewSizes", true);
        var singleton = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType);
        object sizes = singleton.GetProperty("instance").GetValue(null);
        object group = sizesType.GetProperty("currentGroup").GetValue(sizes);
        var groupType = group.GetType();
        int count = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
        var sizeType = assembly.GetType("UnityEditor.GameViewSize", true);
        var kindType = assembly.GetType("UnityEditor.GameViewSizeType", true);
        object fixedSize = System.Enum.Parse(kindType, "FixedResolution");
        int index = -1;
        for (int i = 0; i < count; i++)
        {
            object size = groupType.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
            if ((int)sizeType.GetProperty("width").GetValue(size) == width &&
                (int)sizeType.GetProperty("height").GetValue(size) == height &&
                sizeType.GetProperty("sizeType").GetValue(size).Equals(fixedSize))
            { index = i; break; }
        }
        if (index < 0)
        {
            object size = System.Activator.CreateInstance(sizeType, fixedSize, width, height, "Menu Preview");
            groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
            index = count;
        }
        var gameViewType = assembly.GetType("UnityEditor.GameView", true);
        var gameView = UnityEditor.EditorWindow.GetWindow(gameViewType);
        gameViewType.GetMethod("SizeSelectionCallback").Invoke(gameView, new object[] { index, null });
        gameView.Repaint();
    }
#endif

    private void ApplyResolution()
    {
        if (applyingResolution) return;
        Vector2Int size = resolutions[resolutionIndex];
        SetDisplaySize(size.x, size.y);
        StartCoroutine(ConfirmDisplaySize(size));
    }

    private System.Collections.IEnumerator ConfirmDisplaySize(Vector2Int requested)
    {
        applyingResolution = true;
        applyResolutionButton.interactable = false;
        // Resolution switches happen after the current frame. Read back the result
        // before saving so an OS-adjusted window size is not reported as requested.
        float deadline = Time.realtimeSinceStartup + 2f;
        do
        {
            yield return null;
        }
        while ((Screen.width != requested.x || Screen.height != requested.y) &&
            Time.realtimeSinceStartup < deadline);
        PlayerPrefs.SetInt(WidthPreference, Screen.width);
        PlayerPrefs.SetInt(HeightPreference, Screen.height);
        PlayerPrefs.Save();
        SyncResolution();
        applyingResolution = false;
        applyResolutionButton.interactable = true;
    }

    private void BuildScrollingOptions()
    {
        Transform plaque = volumeSlider.transform.parent;
        var scrollRoot = NewOptionsRect("OptionsScroll", plaque);
        Place(scrollRoot, .23f, .17f, .81f, .74f);
        optionsScroll = scrollRoot.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
        var viewport = NewOptionsRect("Viewport", scrollRoot);
        Place(viewport, 0f, 0f, .94f, 1f);
        viewport.gameObject.AddComponent<UnityEngine.UI.Image>().color = Color.clear;
        viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
        var content = NewOptionsRect("Content", viewport);
        // Twice the visible height; fractional anchors adapt to the stone plaque's size.
        content.pivot = new Vector2(.5f, 1f);
        Place(content, 0f, -1f, 1f, 1f);
        optionsScroll.viewport = viewport;
        optionsScroll.content = content;
        optionsScroll.horizontal = false;
        optionsScroll.vertical = true;
        optionsScroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
        optionsScroll.scrollSensitivity = 35f;

        MoveAudioRow(plaque.Find("VolumeLabel"), volumeValue, volumeSlider, content, .94f);
        MoveAudioRow(plaque.Find("MUSICLabel"), musicValue, musicSlider, content, .77f);
        MoveAudioRow(plaque.Find("EFFECTLabel"), effectValue, effectSlider, content, .60f);
        MoveOption(plaque.Find("LanguageLabel"), content, 0f, .43f, 1f, .49f);
        MoveOption(plaque.Find("Language_en"), content, 0f, .33f, .47f, .42f);
        MoveOption(plaque.Find("Language_th"), content, .53f, .33f, 1f, .42f);

        var heading = NewOptionsText("ResolutionLabel", content);
        Place(heading.rectTransform, 0f, .25f, 1f, .31f);
        GameLocalization.Set(heading, "Resolution");
        var previous = NewOptionsButton("PreviousResolution", content, "<");
        Place((RectTransform)previous.transform, 0f, .15f, .15f, .24f);
        previous.onClick.AddListener(() => ChangeResolution(-1));
        resolutionValue = NewOptionsText("ResolutionValue", content);
        resolutionValue.alignment = TextAnchor.MiddleCenter;
        Place(resolutionValue.rectTransform, .16f, .15f, .84f, .24f);
        var next = NewOptionsButton("NextResolution", content, ">");
        Place((RectTransform)next.transform, .85f, .15f, 1f, .24f);
        next.onClick.AddListener(() => ChangeResolution(1));
        var apply = NewOptionsButton("ApplyResolution", content, "");
        Place((RectTransform)apply.transform, .22f, .03f, .78f, .12f);
        GameLocalization.Set(apply.GetComponentInChildren<UnityEngine.UI.Text>(), "ApplyResolution");
        applyResolutionButton = apply;
        apply.onClick.AddListener(ApplyResolution);

        var barRect = NewOptionsRect("Scrollbar", scrollRoot);
        Place(barRect, .97f, 0f, 1f, 1f);
        barRect.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(.22f, .20f, .18f, .8f);
        var handle = NewOptionsRect("Handle", barRect);
        Place(handle, 0f, 0f, 1f, 1f);
        var handleImage = handle.gameObject.AddComponent<UnityEngine.UI.Image>();
        handleImage.color = new Color(.85f, .79f, .68f);
        var bar = barRect.gameObject.AddComponent<UnityEngine.UI.Scrollbar>();
        bar.handleRect = handle;
        bar.targetGraphic = handleImage;
        bar.direction = UnityEngine.UI.Scrollbar.Direction.BottomToTop;
        optionsScroll.verticalScrollbar = bar;
        optionsScroll.verticalScrollbarVisibility = UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHide;
        // Back remains outside the clipped, scrolling region.
        backButton.transform.SetAsLastSibling();
    }

    private static RectTransform NewOptionsRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private UnityEngine.UI.Text NewOptionsText(string name, Transform parent)
    {
        var text = NewOptionsRect(name, parent).gameObject.AddComponent<UnityEngine.UI.Text>();
        text.font = volumeValue.font;
        text.fontSize = volumeValue.fontSize;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 12;
        text.resizeTextMaxSize = volumeValue.fontSize;
        text.color = volumeValue.color;
        text.alignment = TextAnchor.MiddleLeft;
        text.raycastTarget = false;
        return text;
    }

    private UnityEngine.UI.Button NewOptionsButton(string name, Transform parent, string caption)
    {
        var rect = NewOptionsRect(name, parent);
        var image = rect.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = backButton.GetComponent<UnityEngine.UI.Image>().sprite;
        image.color = Color.white;
        var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = image;
        var label = NewOptionsText("Label", rect);
        Place(label.rectTransform, .08f, .08f, .92f, .92f);
        label.alignment = TextAnchor.MiddleCenter;
        label.text = caption;
        return button;
    }

    private static void MoveOption(Transform item, Transform content, float left, float bottom, float right, float top)
    {
        item.SetParent(content, false);
        Place((RectTransform)item, left, bottom, right, top);
    }

    private static void MoveAudioRow(Transform label, UnityEngine.UI.Text value, UnityEngine.UI.Slider slider,
        Transform content, float y)
    {
        MoveOption(label, content, 0f, y, .75f, y + .06f);
        MoveOption(value.transform, content, .76f, y, 1f, y + .06f);
        MoveOption(slider.transform, content, 0f, y - .09f, 1f, y - .02f);
    }

    private void SyncResolution()
    {
        resolutions.Clear();
        foreach (Resolution mode in Screen.resolutions)
        {
            var size = new Vector2Int(mode.width, mode.height);
            if (!resolutions.Contains(size)) resolutions.Add(size);
        }
        // Windowed sizes do not have to be exclusive-fullscreen monitor modes.
        foreach (var size in new[] { new Vector2Int(960, 540), new Vector2Int(1280, 720),
            new Vector2Int(1600, 900), new Vector2Int(1920, 1080), new Vector2Int(1980, 1080) })
            if (!resolutions.Contains(size)) resolutions.Add(size);
        var current = new Vector2Int(Screen.width, Screen.height);
        if (!resolutions.Contains(current)) resolutions.Add(current);
        resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        resolutionIndex = resolutions.IndexOf(current);
        RefreshResolutionValue();
    }

    private void ChangeResolution(int direction)
    {
        resolutionIndex = (resolutionIndex + direction + resolutions.Count) % resolutions.Count;
        RefreshResolutionValue();
    }

    private void RefreshResolutionValue()
    {
        Vector2Int size = resolutions[resolutionIndex];
        resolutionValue.text = size.x + " x " + size.y;
    }

    private void Update()
    {
        if (!isOpen || EventSystem.current == null) return;
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == lastSelected) return;
        lastSelected = selected;
        if (selected == null || !selected.transform.IsChildOf(optionsScroll.content)) return;
        // Keep keyboard/controller focus visible when navigating past a clipped row.
        Canvas.ForceUpdateCanvases();
        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(optionsScroll.viewport, selected.transform);
        Rect view = optionsScroll.viewport.rect;
        float offset = bounds.min.y < view.yMin ? view.yMin - bounds.min.y :
            bounds.max.y > view.yMax ? view.yMax - bounds.max.y : 0f;
        float range = optionsScroll.content.rect.height - view.height;
        if (range > 0f && offset != 0f)
        {
            optionsScroll.StopMovement();
            optionsScroll.verticalNormalizedPosition = Mathf.Clamp01(optionsScroll.verticalNormalizedPosition - offset / range);
        }
    }


    private void Awake()
    {
        var canvas = GetComponentInParent<Canvas>();
        if (canvas != null)
        {
            var scaler = canvas.rootCanvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (scaler != null)
                scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
        }
        panel.SetActive(false);
        BuildAudioRows();
        StyleBackButton();
        SyncVolume();
        BuildLanguageRow();
        BuildScrollingOptions();
        foreach (var label in GetComponentsInChildren<UnityEngine.UI.Text>(true))
            GameLocalization.Label(label, label.text);
    }

    public void Open()
    {
        if (isOpen) return;
        startWasInteractable = startButton.interactable;
        optionWasInteractable = optionButton.interactable;
        isOpen = true;
        startButton.interactable = false;
        optionButton.interactable = false;
        SyncVolume();
        SyncResolution();
        panel.SetActive(true);
        Canvas.ForceUpdateCanvases();
        optionsScroll.StopMovement();
        optionsScroll.verticalNormalizedPosition = 1f;
        lastSelected = null;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(backButton.gameObject);
    }

    public void Close()
    {
        if (!isOpen) return;
        RestoreMenu();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(optionButton.gameObject);
    }

    public void SetVolume(float value)
    {
        GameAudioSettings.Set(GameAudioSettings.Channel.Main, value);
        volumeValue.text = Mathf.RoundToInt(AudioListener.volume * 100f) + "%";
    }

    private void SyncVolume()
    {
        SyncRow(volumeSlider, volumeValue, GameAudioSettings.Channel.Main);
        SyncRow(musicSlider, musicValue, GameAudioSettings.Channel.Music);
        SyncRow(effectSlider, effectValue, GameAudioSettings.Channel.Effect);
    }

    private void BuildAudioRows()
    {
        Transform parent = volumeSlider.transform.parent;
        UnityEngine.UI.Text label = parent.Find("VolumeLabel").GetComponent<UnityEngine.UI.Text>();
        label.text = "MAIN SOUND";
        PlaceRow(label, volumeValue, volumeSlider, .67f);
        CloneRow(parent, label, "MUSIC", .52f, GameAudioSettings.Channel.Music, out musicSlider, out musicValue);
        CloneRow(parent, label, "EFFECT", .37f, GameAudioSettings.Channel.Effect, out effectSlider, out effectValue);
        Place((RectTransform)backButton.transform, .37f, .08f, .63f, .17f);
    }

    private void BuildLanguageRow()
    {
        Transform parent = volumeSlider.transform.parent;
        var label = Instantiate(parent.Find("VolumeLabel").GetComponent<UnityEngine.UI.Text>(), parent);
        label.name = "LanguageLabel";
        label.text = "";
        Place((RectTransform)label.transform, .23f, .255f, .78f, .30f);
        GameLocalization.Set(label, "Language");
        for (int i = 0; i < 2; i++)
        {
            string code = i == 0 ? "en" : "th";
            var language = Instantiate(backButton, parent);
            language.name = "Language_" + code;
            float left = i == 0 ? .23f : .515f;
            Place((RectTransform)language.transform, left, .165f, left + .265f, .255f);
            LanguageChoiceButton.Configure(language, code);
        }
        Place((RectTransform)backButton.transform, .37f, .055f, .63f, .145f);
    }

    private void StyleBackButton()
    {
        Sprite[] states = Resources.LoadAll<Sprite>("UI/StoneButtonStates");
        Sprite intact = System.Array.Find(states, sprite => sprite.name == "StoneButtonState0");
        if (intact == null) return;
        var image = backButton.GetComponent<UnityEngine.UI.Image>();
        image.sprite = intact;
        image.type = UnityEngine.UI.Image.Type.Simple;
        image.preserveAspect = true;
        image.color = Color.white;
        backButton.GetComponentInChildren<UnityEngine.UI.Text>(true).color = Color.white;
    }

    private void CloneRow(Transform parent, UnityEngine.UI.Text template, string title, float y,
        GameAudioSettings.Channel channel, out UnityEngine.UI.Slider slider, out UnityEngine.UI.Text value)
    {
        var label = Instantiate(template, parent);
        label.name = title + "Label";
        label.text = title;
        value = Instantiate(volumeValue, parent);
        value.name = title + "Value";
        slider = Instantiate(volumeSlider, parent);
        slider.name = title + "Slider";
        // Cloning also copies the serialized master callback; replace the event entirely.
        slider.onValueChanged = new UnityEngine.UI.Slider.SliderEvent();
        UnityEngine.UI.Text display = value;
        slider.onValueChanged.AddListener(amount =>
        {
            GameAudioSettings.Set(channel, amount);
            display.text = Mathf.RoundToInt(amount * 100) + "%";
        });
        PlaceRow(label, value, slider, y);
    }

    private static void SyncRow(UnityEngine.UI.Slider slider, UnityEngine.UI.Text value, GameAudioSettings.Channel channel)
    {
        float amount = GameAudioSettings.Get(channel);
        slider.SetValueWithoutNotify(amount);
        value.text = Mathf.RoundToInt(amount * 100) + "%";
    }

    private static void PlaceRow(UnityEngine.UI.Text label, UnityEngine.UI.Text value, UnityEngine.UI.Slider slider, float y)
    {
        Place((RectTransform)label.transform, .23f, y, .64f, y + .07f);
        Place((RectTransform)value.transform, .65f, y, .78f, y + .07f);
        Place((RectTransform)slider.transform, .23f, y - .08f, .78f, y - .01f);
    }

    private static void Place(RectTransform rect, float left, float bottom, float right, float top)
    {
        rect.anchorMin = new Vector2(left, bottom);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void RestoreMenu()
    {
        GameAudioSettings.Save();
        panel.SetActive(false);
        startButton.interactable = startWasInteractable;
        optionButton.interactable = optionWasInteractable;
        isOpen = false;
    }

    private void OnDisable()
    {
        if (isOpen) RestoreMenu();
    }
}
