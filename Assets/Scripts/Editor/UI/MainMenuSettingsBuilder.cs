using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace MainMenuSettings.Editor
{
    /// <summary>
    /// Editor utility that builds the Main Menu and floating Settings Popup UI
    /// using the sprites in Assets/main_menu and music in Assets/music.
    /// </summary>
    [InitializeOnLoad]
    public static class MainMenuSettingsBuilder
    {
        private const string AutoRunSessionKey = "MainMenuSettingsBuilder_AutoRan_v2";
        private const string MainMenuFolder = "Assets/main_menu/";

        static MainMenuSettingsBuilder()
        {
            EditorApplication.delayCall += TryAutoBuildInOpenScene;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += TryAutoBuildInOpenScene;
            }
        }

        private static void TryAutoBuildInOpenScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(AutoRunSessionKey, false))
            {
                return;
            }

            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                return;
            }

            UnityEngine.UI.Image settingImg = FindImageByHint(canvas.transform, "setting", LoadSprite(SpriteBtnSettings));
            if (settingImg == null)
            {
                return;
            }

            bool hasOverlay = canvas.transform.Find("SettingsPopupOverlay") != null;
            bool settingHasButton = settingImg.GetComponent<UnityEngine.UI.Button>() != null;
            MainMenuController menuController = canvas.GetComponent<MainMenuController>();
            bool controllerWired = false;
            if (menuController != null)
            {
                SerializedObject so = new SerializedObject(menuController);
                controllerWired = so.FindProperty("settingsButton").objectReferenceValue != null
                    && so.FindProperty("settingsPopup").objectReferenceValue != null;
            }

            SessionState.SetBool(AutoRunSessionKey, true);

            if (!hasOverlay || !settingHasButton || !controllerWired)
            {
                BuildInternal(createMainMenuIfMissing: false);
            }
        }
        private const string MusicClipPath = "Assets/music/seaeagle_music-the-battle-is-near-flute-170235.mp3";
        private const string DefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string SettingsPrefabPath = "Assets/Prefabs/SettingsPopup.prefab";

        // Note: In Assets/main_menu, header_controls.png contains the text "MUSIC"
        // and header_music.png contains the text "CONTROLS".
        private const string SpriteBg = MainMenuFolder + "main_menu_background.png";
        private const string SpriteBtnPlay = MainMenuFolder + "btn_play.png";
        private const string SpriteBtnSettings = MainMenuFolder + "btn_settings.png";
        private const string SpriteBtnExit = MainMenuFolder + "btn_exit.png";
        private const string SpritePanel = MainMenuFolder + "settings_panel.png";
        private const string SpriteHeaderMusic = MainMenuFolder + "header_controls.png";
        private const string SpriteHeaderControls = MainMenuFolder + "header_music.png";
        private const string SpriteSliderTrack = MainMenuFolder + "slider_track.png";
        private const string SpriteSliderFill = MainMenuFolder + "slider_fill.png";
        private const string SpriteSliderKnob = MainMenuFolder + "slider_knob.png";
        private const string SpriteKeyBox = MainMenuFolder + "key_box.png";
        private const string SpriteBtnApply = MainMenuFolder + "btn_apply.png";
        private const string SpriteBtnBack = MainMenuFolder + "btn_back.png";

        private static readonly Color HeaderTextColor = new Color(0.81f, 0.90f, 0.96f, 1f);
        private static readonly Color LabelTextColor = new Color(0.85f, 0.91f, 0.95f, 1f);
        private static readonly Color KeyTextColor = new Color(0.90f, 0.96f, 1f, 1f);
        private static readonly Color DividerColor = new Color(0.55f, 0.78f, 0.90f, 0.30f);

        [MenuItem("Tools/Main Menu/Build Main Menu & Settings UI (Current Scene)")]
        public static void BuildFullMainMenuAndSettings()
        {
            BuildInternal(createMainMenuIfMissing: true);
        }

        [MenuItem("Tools/Main Menu/Build Settings Popup Only (Into Current Canvas)")]
        public static void BuildSettingsPopupOnly()
        {
            BuildInternal(createMainMenuIfMissing: false);
        }

        private static void BuildInternal(bool createMainMenuIfMissing)
        {
            EnsureEventSystem();
            AudioSource musicAudioSource = EnsureMusicManager();
            Canvas canvas = EnsureCanvas();
            TMP_FontAsset font = LoadFont();

            Transform existingOverlay = canvas.transform.Find("SettingsPopupOverlay");
            if (existingOverlay != null)
            {
                Undo.DestroyObjectImmediate(existingOverlay.gameObject);
            }

            UnityEngine.UI.Button playBtn = FindOrAttachButtonByHint(canvas.transform, "play", LoadSprite(SpriteBtnPlay));
            UnityEngine.UI.Button settingsBtn = FindOrAttachButtonByHint(canvas.transform, "setting", LoadSprite(SpriteBtnSettings));
            UnityEngine.UI.Button exitBtn = FindOrAttachButtonByHint(canvas.transform, "exit", LoadSprite(SpriteBtnExit));

            if (createMainMenuIfMissing && settingsBtn == null)
            {
                BuildMainMenuLayout(canvas.transform, out playBtn, out settingsBtn, out exitBtn);
            }

            SettingsPopupController popupController = BuildSettingsPopup(canvas.transform, font, musicAudioSource);

            // Save reusable prefab while active, then keep scene instance inactive by default.
            SaveSettingsPrefab(popupController.gameObject);
            popupController.gameObject.SetActive(false);

            MainMenuController menuController = canvas.GetComponent<MainMenuController>();
            if (menuController == null)
            {
                menuController = Undo.AddComponent<MainMenuController>(canvas.gameObject);
            }

            SerializedObject menuSo = new SerializedObject(menuController);
            menuSo.FindProperty("playButton").objectReferenceValue = playBtn;
            menuSo.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
            menuSo.FindProperty("exitButton").objectReferenceValue = exitBtn;
            menuSo.FindProperty("settingsPopup").objectReferenceValue = popupController;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(menuController);
            EditorUtility.SetDirty(popupController);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            Selection.activeGameObject = popupController.gameObject;
            Debug.Log("[MainMenuSettingsBuilder] Built Settings Popup UI and wired Music + Controls successfully. Press Play to test!");
        }

        private static void EnsureEventSystem()
        {
            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                Undo.RegisterCreatedObjectUndo(esObj, "Create EventSystem");
                eventSystem = esObj.AddComponent<EventSystem>();
                esObj.AddComponent<InputSystemUIInputModule>();
                return;
            }

            StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                Undo.DestroyObjectImmediate(legacyModule);
            }

            if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            {
                Undo.AddComponent<InputSystemUIInputModule>(eventSystem.gameObject);
            }
        }

        private static AudioSource EnsureMusicManager()
        {
            MusicManager manager = Object.FindFirstObjectByType<MusicManager>();
            if (manager == null)
            {
                GameObject go = new GameObject("MusicManager");
                Undo.RegisterCreatedObjectUndo(go, "Create MusicManager");
                go.AddComponent<AudioSource>();
                manager = go.AddComponent<MusicManager>();
            }

            AudioSource source = manager.GetComponent<AudioSource>();
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicClipPath);
            if (clip != null)
            {
                source.clip = clip;
                source.loop = true;
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.volume = SettingsData.DefaultMusicVolume;

                SerializedObject managerSo = new SerializedObject(manager);
                managerSo.FindProperty("backgroundMusic").objectReferenceValue = clip;
                managerSo.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning($"[MainMenuSettingsBuilder] Music clip not found at: {MusicClipPath}");
            }

            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(source);
            return source;
        }

        private static Canvas EnsureCanvas()
        {
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas != null)
            {
                if (canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
                {
                    Undo.AddComponent<UnityEngine.UI.GraphicRaycaster>(canvas.gameObject);
                }

                return canvas;
            }

            GameObject canvasObj = new GameObject("MainMenuCanvas");
            Undo.RegisterCreatedObjectUndo(canvasObj, "Create MainMenuCanvas");
            canvasObj.layer = LayerMask.NameToLayer("UI");

            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            UnityEngine.UI.CanvasScaler scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            return canvas;
        }

        private static void BuildMainMenuLayout(
            Transform canvasTransform,
            out UnityEngine.UI.Button playBtn,
            out UnityEngine.UI.Button settingsBtn,
            out UnityEngine.UI.Button exitBtn)
        {
            GameObject bgObj = CreateUIObject("MainMenuBackground", canvasTransform);
            StretchFull(bgObj.GetComponent<RectTransform>());
            UnityEngine.UI.Image bgImg = bgObj.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = LoadSprite(SpriteBg);
            bgImg.raycastTarget = false;
            bgObj.transform.SetAsFirstSibling();

            GameObject buttonsRoot = CreateUIObject("MainMenuButtons", canvasTransform);
            RectTransform rootRect = buttonsRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.anchoredPosition = new Vector2(-600f, 0f);
            rootRect.sizeDelta = new Vector2(460f, 520f);

            playBtn = CreateSpriteButton("PlayButton", buttonsRoot.transform, LoadSprite(SpriteBtnPlay), new Vector2(0f, 140f), new Vector2(450f, 150f));
            settingsBtn = CreateSpriteButton("SettingsButton", buttonsRoot.transform, LoadSprite(SpriteBtnSettings), new Vector2(0f, 0f), new Vector2(450f, 150f));
            exitBtn = CreateSpriteButton("ExitButton", buttonsRoot.transform, LoadSprite(SpriteBtnExit), new Vector2(0f, -140f), new Vector2(450f, 150f));
        }

        private static SettingsPopupController BuildSettingsPopup(
            Transform canvasTransform,
            TMP_FontAsset font,
            AudioSource musicAudioSource)
        {
            // Full-screen dim backdrop that blocks clicks to underlying main menu buttons
            GameObject overlayObj = CreateUIObject("SettingsPopupOverlay", canvasTransform);
            Undo.RegisterCreatedObjectUndo(overlayObj, "Create SettingsPopupOverlay");
            StretchFull(overlayObj.GetComponent<RectTransform>());

            UnityEngine.UI.Image backdropImg = overlayObj.AddComponent<UnityEngine.UI.Image>();
            backdropImg.color = new Color(0.02f, 0.05f, 0.09f, 0.62f);
            backdropImg.raycastTarget = true;

            CanvasGroup overlayGroup = overlayObj.AddComponent<CanvasGroup>();
            overlayGroup.alpha = 1f;
            overlayGroup.interactable = true;
            overlayGroup.blocksRaycasts = true;

            // Main ornate Settings Panel frame (1024x1024 sprite with ~820x904 visible frame)
            GameObject panelObj = CreateUIObject("SettingsPanel", overlayObj.transform);
            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            SetCenteredRect(panelRect, Vector2.zero, new Vector2(960f, 960f));

            UnityEngine.UI.Image panelImg = panelObj.AddComponent<UnityEngine.UI.Image>();
            panelImg.sprite = LoadSprite(SpritePanel);
            panelImg.preserveAspect = true;
            panelImg.raycastTarget = true;

            // MUSIC header (header_controls.png displays "MUSIC")
            GameObject musicHeaderObj = CreateUIObject("MusicHeader", panelObj.transform);
            SetCenteredRect(musicHeaderObj.GetComponent<RectTransform>(), new Vector2(0f, 226f), new Vector2(540f, 135f));
            UnityEngine.UI.Image musicHeaderImg = musicHeaderObj.AddComponent<UnityEngine.UI.Image>();
            musicHeaderImg.sprite = LoadSprite(SpriteHeaderMusic);
            musicHeaderImg.preserveAspect = true;
            musicHeaderImg.raycastTarget = false;

            // Music Slider
            UnityEngine.UI.Slider musicSlider = CreateMusicSlider(panelObj.transform, new Vector2(0f, 148f), new Vector2(540f, 44f));

            // CONTROLS header (header_music.png displays "CONTROLS")
            GameObject controlsHeaderObj = CreateUIObject("ControlsHeader", panelObj.transform);
            SetCenteredRect(controlsHeaderObj.GetComponent<RectTransform>(), new Vector2(0f, 64f), new Vector2(540f, 135f));
            UnityEngine.UI.Image controlsHeaderImg = controlsHeaderObj.AddComponent<UnityEngine.UI.Image>();
            controlsHeaderImg.sprite = LoadSprite(SpriteHeaderControls);
            controlsHeaderImg.preserveAspect = true;
            controlsHeaderImg.raycastTarget = false;

            // Vertical divider between Player 1 and Player 2
            CreateLine("CenterDivider", panelObj.transform, new Vector2(0f, -118f), new Vector2(2f, 236f), DividerColor);

            // PLAYER 1 column (left)
            CreateColumnHeader("Player1Header", panelObj.transform, "PLAYER 1", font, new Vector2(-165f, -8f));
            CreateLine("Player1Underline", panelObj.transform, new Vector2(-165f, -30f), new Vector2(268f, 2f), DividerColor);

            CreateFixedKeyRow("P1MoveRow", panelObj.transform, "MOVE", "WASD", font, -260f, -108f, -74f);
            CreateRebindKeyRow("P1JumpRow", panelObj.transform, "JUMP", "SPACE", font, -260f, -108f, -140f, out UnityEngine.UI.Button p1JumpBtn, out TMP_Text p1JumpLabel);
            CreateRebindKeyRow("P1AttackRow", panelObj.transform, "ATTACK", "J", font, -260f, -108f, -206f, out UnityEngine.UI.Button p1AttackBtn, out TMP_Text p1AttackLabel);

            // PLAYER 2 column (right)
            CreateColumnHeader("Player2Header", panelObj.transform, "PLAYER 2", font, new Vector2(165f, -8f));
            CreateLine("Player2Underline", panelObj.transform, new Vector2(165f, -30f), new Vector2(268f, 2f), DividerColor);

            CreateFixedKeyRow("P2MoveRow", panelObj.transform, "MOVE", "ARROWS", font, 74f, 226f, -74f);
            CreateRebindKeyRow("P2JumpRow", panelObj.transform, "JUMP", "0", font, 74f, 226f, -140f, out UnityEngine.UI.Button p2JumpBtn, out TMP_Text p2JumpLabel);
            CreateRebindKeyRow("P2AttackRow", panelObj.transform, "ATTACK", "1", font, 74f, 226f, -206f, out UnityEngine.UI.Button p2AttackBtn, out TMP_Text p2AttackLabel);

            // Bottom buttons: APPLY and BACK
            UnityEngine.UI.Button applyBtn = CreateSpriteButton("ApplyButton", panelObj.transform, LoadSprite(SpriteBtnApply), new Vector2(-158f, -318f), new Vector2(290f, 96f));
            UnityEngine.UI.Button backBtn = CreateSpriteButton("BackButton", panelObj.transform, LoadSprite(SpriteBtnBack), new Vector2(158f, -318f), new Vector2(290f, 96f));

            // Attach & wire SettingsPopupController
            SettingsPopupController controller = overlayObj.AddComponent<SettingsPopupController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("overlayCanvasGroup").objectReferenceValue = overlayGroup;
            so.FindProperty("panelTransform").objectReferenceValue = panelRect;
            so.FindProperty("musicSlider").objectReferenceValue = musicSlider;
            so.FindProperty("fallbackAudioSource").objectReferenceValue = musicAudioSource;
            so.FindProperty("p1JumpButton").objectReferenceValue = p1JumpBtn;
            so.FindProperty("p1JumpLabel").objectReferenceValue = p1JumpLabel;
            so.FindProperty("p1AttackButton").objectReferenceValue = p1AttackBtn;
            so.FindProperty("p1AttackLabel").objectReferenceValue = p1AttackLabel;
            so.FindProperty("p2JumpButton").objectReferenceValue = p2JumpBtn;
            so.FindProperty("p2JumpLabel").objectReferenceValue = p2JumpLabel;
            so.FindProperty("p2AttackButton").objectReferenceValue = p2AttackBtn;
            so.FindProperty("p2AttackLabel").objectReferenceValue = p2AttackLabel;
            so.FindProperty("applyButton").objectReferenceValue = applyBtn;
            so.FindProperty("backButton").objectReferenceValue = backBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            return controller;
        }

        private static UnityEngine.UI.Slider CreateMusicSlider(Transform parent, Vector2 position, Vector2 size)
        {
            GameObject sliderObj = CreateUIObject("MusicSlider", parent);
            SetCenteredRect(sliderObj.GetComponent<RectTransform>(), position, size);

            UnityEngine.UI.Slider slider = sliderObj.AddComponent<UnityEngine.UI.Slider>();
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.value = SettingsData.DefaultMusicVolume;

            // Track background
            GameObject bgObj = CreateUIObject("Background", sliderObj.transform);
            StretchFull(bgObj.GetComponent<RectTransform>());
            UnityEngine.UI.Image bgImg = bgObj.AddComponent<UnityEngine.UI.Image>();
            bgImg.sprite = LoadSprite(SpriteSliderTrack);
            bgImg.raycastTarget = true;

            // Fill Area + Fill
            GameObject fillAreaObj = CreateUIObject("Fill Area", sliderObj.transform);
            RectTransform fillAreaRect = fillAreaObj.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = Vector2.zero;
            fillAreaRect.anchorMax = Vector2.one;
            fillAreaRect.offsetMin = new Vector2(6f, 2f);
            fillAreaRect.offsetMax = new Vector2(-6f, -2f);

            GameObject fillObj = CreateUIObject("Fill", fillAreaObj.transform);
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(SettingsData.DefaultMusicVolume, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            UnityEngine.UI.Image fillImg = fillObj.AddComponent<UnityEngine.UI.Image>();
            fillImg.sprite = LoadSprite(SpriteSliderFill);
            fillImg.raycastTarget = false;

            // Handle Slide Area + Handle (cyan gem knob)
            GameObject handleAreaObj = CreateUIObject("Handle Slide Area", sliderObj.transform);
            RectTransform handleAreaRect = handleAreaObj.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(18f, 0f);
            handleAreaRect.offsetMax = new Vector2(-18f, 0f);

            GameObject handleObj = CreateUIObject("Handle", handleAreaObj.transform);
            RectTransform handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(SettingsData.DefaultMusicVolume, 0.5f);
            handleRect.anchorMax = new Vector2(SettingsData.DefaultMusicVolume, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.anchoredPosition = Vector2.zero;
            handleRect.sizeDelta = new Vector2(68f, 68f);

            UnityEngine.UI.Image handleImg = handleObj.AddComponent<UnityEngine.UI.Image>();
            handleImg.sprite = LoadSprite(SpriteSliderKnob);
            handleImg.preserveAspect = true;
            handleImg.raycastTarget = true;

            slider.targetGraphic = handleImg;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;

            UnityEngine.UI.ColorBlock colors = slider.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.85f, 0.96f, 1f, 1f);
            colors.selectedColor = Color.white;
            slider.colors = colors;

            return slider;
        }

        private static void CreateColumnHeader(string name, Transform parent, string text, TMP_FontAsset font, Vector2 position)
        {
            GameObject obj = CreateUIObject(name, parent);
            SetCenteredRect(obj.GetComponent<RectTransform>(), position, new Vector2(260f, 38f));

            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 26f;
            tmp.characterSpacing = 3f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = HeaderTextColor;
            tmp.raycastTarget = false;
        }

        private static void CreateFixedKeyRow(
            string rowName,
            Transform parent,
            string actionLabel,
            string fixedKeyText,
            TMP_FontAsset font,
            float labelX,
            float boxX,
            float y)
        {
            CreateActionLabel($"{rowName}_Label", parent, actionLabel, font, new Vector2(labelX, y));

            GameObject boxObj = CreateUIObject($"{rowName}_FixedBox", parent);
            SetCenteredRect(boxObj.GetComponent<RectTransform>(), new Vector2(boxX, y), new Vector2(174f, 58f));
            UnityEngine.UI.Image boxImg = boxObj.AddComponent<UnityEngine.UI.Image>();
            boxImg.sprite = LoadSprite(SpriteKeyBox);
            boxImg.preserveAspect = true;
            boxImg.color = new Color(0.86f, 0.90f, 0.94f, 0.92f);
            boxImg.raycastTarget = false;

            CreateBoxText("KeyText", boxObj.transform, fixedKeyText, font, KeyTextColor);
        }

        private static void CreateRebindKeyRow(
            string rowName,
            Transform parent,
            string actionLabel,
            string initialKeyText,
            TMP_FontAsset font,
            float labelX,
            float boxX,
            float y,
            out UnityEngine.UI.Button button,
            out TMP_Text keyLabel)
        {
            CreateActionLabel($"{rowName}_Label", parent, actionLabel, font, new Vector2(labelX, y));

            GameObject btnObj = CreateUIObject($"{rowName}_Button", parent);
            SetCenteredRect(btnObj.GetComponent<RectTransform>(), new Vector2(boxX, y), new Vector2(174f, 58f));

            UnityEngine.UI.Image boxImg = btnObj.AddComponent<UnityEngine.UI.Image>();
            boxImg.sprite = LoadSprite(SpriteKeyBox);
            boxImg.preserveAspect = true;
            boxImg.raycastTarget = true;

            button = btnObj.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = boxImg;
            ApplyFantasyButtonColors(button);

            keyLabel = CreateBoxText("KeyText", btnObj.transform, initialKeyText, font, KeyTextColor);
        }

        private static void CreateActionLabel(string name, Transform parent, string text, TMP_FontAsset font, Vector2 position)
        {
            GameObject labelObj = CreateUIObject(name, parent);
            SetCenteredRect(labelObj.GetComponent<RectTransform>(), position, new Vector2(106f, 40f));

            TextMeshProUGUI tmp = labelObj.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 22f;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.color = LabelTextColor;
            tmp.raycastTarget = false;
        }

        private static TMP_Text CreateBoxText(string name, Transform parent, string text, TMP_FontAsset font, Color color)
        {
            GameObject textObj = CreateUIObject(name, parent);
            RectTransform rect = textObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(18f, 6f);
            rect.offsetMax = new Vector2(-18f, -6f);

            TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = 22f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 13f;
            tmp.fontSizeMax = 22f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static UnityEngine.UI.Button CreateSpriteButton(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size)
        {
            GameObject btnObj = CreateUIObject(name, parent);
            SetCenteredRect(btnObj.GetComponent<RectTransform>(), position, size);

            UnityEngine.UI.Image img = btnObj.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = true;

            UnityEngine.UI.Button button = btnObj.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = img;
            ApplyFantasyButtonColors(button);
            return button;
        }

        private static void ApplyFantasyButtonColors(UnityEngine.UI.Button button)
        {
            UnityEngine.UI.ColorBlock cb = button.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.88f, 0.98f, 1f, 1f);
            cb.pressedColor = new Color(0.68f, 0.85f, 0.95f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
            cb.fadeDuration = 0.08f;
            button.colors = cb;
        }

        private static void CreateLine(string name, Transform parent, Vector2 position, Vector2 size, Color color)
        {
            GameObject lineObj = CreateUIObject(name, parent);
            SetCenteredRect(lineObj.GetComponent<RectTransform>(), position, size);
            UnityEngine.UI.Image img = lineObj.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static UnityEngine.UI.Button FindOrAttachButtonByHint(Transform root, string nameHint, Sprite spriteHint)
        {
            UnityEngine.UI.Button[] buttons = root.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            foreach (UnityEngine.UI.Button btn in buttons)
            {
                UnityEngine.UI.Image img = btn.GetComponent<UnityEngine.UI.Image>();
                bool nameMatches = btn.name.ToLowerInvariant().Contains(nameHint);
                bool spriteMatches = spriteHint != null && img != null && img.sprite == spriteHint;
                if (nameMatches || spriteMatches)
                {
                    if (img != null)
                    {
                        img.raycastTarget = true;
                    }

                    return btn;
                }
            }

            UnityEngine.UI.Image matchedImg = FindImageByHint(root, nameHint, spriteHint);
            if (matchedImg != null)
            {
                matchedImg.raycastTarget = true;
                UnityEngine.UI.Button addedBtn = Undo.AddComponent<UnityEngine.UI.Button>(matchedImg.gameObject);
                addedBtn.targetGraphic = matchedImg;
                ApplyFantasyButtonColors(addedBtn);
                return addedBtn;
            }

            return null;
        }

        private static UnityEngine.UI.Image FindImageByHint(Transform root, string nameHint, Sprite spriteHint)
        {
            Transform overlay = root.Find("SettingsPopupOverlay");
            UnityEngine.UI.Image[] images = root.GetComponentsInChildren<UnityEngine.UI.Image>(true);
            foreach (UnityEngine.UI.Image img in images)
            {
                if (overlay != null && img.transform.IsChildOf(overlay))
                {
                    continue;
                }

                if (img.name.ToLowerInvariant().Contains(nameHint))
                {
                    return img;
                }

                if (spriteHint != null && img.sprite == spriteHint)
                {
                    return img;
                }
            }

            return null;
        }

        private static void SaveSettingsPrefab(GameObject overlayObj)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            PrefabUtility.SaveAsPrefabAsset(overlayObj, SettingsPrefabPath);
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            obj.layer = LayerMask.NameToLayer("UI");
            obj.transform.SetParent(parent, false);
            return obj;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetCenteredRect(RectTransform rect, Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = sizeDelta;
        }

        private static Sprite LoadSprite(string path)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning($"[MainMenuSettingsBuilder] Sprite not found at: {path}");
            }

            return sprite;
        }

        private static TMP_FontAsset LoadFont()
        {
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DefaultFontPath);
            if (font == null)
            {
                font = TMP_Settings.defaultFontAsset;
            }

            return font;
        }
    }
}
