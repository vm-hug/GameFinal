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
    /// Editor utility that builds the floating Character Select popup UI inside the current Canvas,
    /// saves Assets/Prefabs/CharacterSelectPopup.prefab, and wires bt_select on MainMenuController.
    /// </summary>
    [InitializeOnLoad]
    public static class CharacterSelectBuilder
    {
        private const string AutoRunSessionKey = "CharacterSelectBuilder_AutoRan_v1";
        private const string SelectFolder = "Assets/main_menu/select/";
        private const string MainMenuFolder = "Assets/main_menu/";
        private const string DefaultFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string PrefabPath = "Assets/Prefabs/CharacterSelectPopup.prefab";

        private const string SpriteBtnSelect = MainMenuFolder + "btn_character_select.png";
        private const string SpritePanel = SelectFolder + "character_select_panel.png";
        private const string SpriteBtn1Player = SelectFolder + "btn_1_player.png";
        private const string SpriteBtn2Players = SelectFolder + "btn_2_players.png";
        private const string SpriteDivider = SelectFolder + "divider_line.png";
        private const string SpriteCardFrame = SelectFolder + "character_card_frame_empty.png";
        private const string SpriteGemSelector = SelectFolder + "character_gem_selector.png";
        private const string SpriteCharRedSpear = SelectFolder + "char_red_spear_fullbody.png";
        private const string SpriteCharBlueHammer = SelectFolder + "char_blue_hammer_fullbody.png";
        private const string SpriteBtnStart = SelectFolder + "btn_start.png";
        private const string SpriteBtnBack = SelectFolder + "btn_back.png";

        private static readonly Color HeaderTextColor = new Color(0.89f, 0.95f, 1f, 1f);

        static CharacterSelectBuilder()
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

            UnityEngine.UI.Image selectImg = FindImageByHint(canvas.transform, "select", LoadSprite(SpriteBtnSelect));
            if (selectImg == null)
            {
                return;
            }

            bool hasOverlay = canvas.transform.Find("CharacterSelectPopupOverlay") != null;
            bool selectHasButton = selectImg.GetComponent<UnityEngine.UI.Button>() != null;
            MainMenuController menuController = canvas.GetComponent<MainMenuController>();
            bool controllerWired = false;
            if (menuController != null)
            {
                SerializedObject so = new SerializedObject(menuController);
                controllerWired = so.FindProperty("characterSelectButton").objectReferenceValue != null
                    && so.FindProperty("characterSelectPopup").objectReferenceValue != null;
            }

            SessionState.SetBool(AutoRunSessionKey, true);

            if (!hasOverlay || !selectHasButton || !controllerWired)
            {
                BuildCharacterSelectPopup();
            }
        }

        [MenuItem("Tools/Main Menu/Build Character Select Popup (Current Canvas)")]
        public static void BuildCharacterSelectPopup()
        {
            EnsureEventSystem();
            Canvas canvas = EnsureCanvas();
            TMP_FontAsset font = LoadFont();

            Transform existingOverlay = canvas.transform.Find("CharacterSelectPopupOverlay");
            if (existingOverlay != null)
            {
                Undo.DestroyObjectImmediate(existingOverlay.gameObject);
            }

            UnityEngine.UI.Button selectBtn = FindOrAttachButtonByHint(canvas.transform, "select", LoadSprite(SpriteBtnSelect));
            CharacterSelectPopupController popupController = CreatePopupHierarchy(canvas.transform, font);

            SavePrefab(popupController.gameObject);
            popupController.gameObject.SetActive(false);

            MainMenuController menuController = canvas.GetComponent<MainMenuController>();
            if (menuController == null)
            {
                menuController = Undo.AddComponent<MainMenuController>(canvas.gameObject);
            }

            SerializedObject menuSo = new SerializedObject(menuController);
            if (selectBtn != null)
            {
                menuSo.FindProperty("characterSelectButton").objectReferenceValue = selectBtn;
            }

            menuSo.FindProperty("characterSelectPopup").objectReferenceValue = popupController;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(menuController);
            EditorUtility.SetDirty(popupController);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            Selection.activeGameObject = popupController.gameObject;
            Debug.Log("[CharacterSelectBuilder] Built CharacterSelectPopupOverlay, saved Prefab, and wired bt_select successfully.");
        }

        private static CharacterSelectPopupController CreatePopupHierarchy(Transform canvasTransform, TMP_FontAsset font)
        {
            // Full-screen dim backdrop blocking clicks to underlying Main Menu buttons
            GameObject overlayObj = CreateUIObject("CharacterSelectPopupOverlay", canvasTransform);
            Undo.RegisterCreatedObjectUndo(overlayObj, "Create CharacterSelectPopupOverlay");
            StretchFull(overlayObj.GetComponent<RectTransform>());

            UnityEngine.UI.Image backdropImg = overlayObj.AddComponent<UnityEngine.UI.Image>();
            backdropImg.color = new Color(0.02f, 0.05f, 0.09f, 0.62f);
            backdropImg.raycastTarget = true;

            CanvasGroup overlayGroup = overlayObj.AddComponent<CanvasGroup>();
            overlayGroup.alpha = 1f;
            overlayGroup.interactable = true;
            overlayGroup.blocksRaycasts = true;

            // Main ornate panel (1152x864, 4:3)
            GameObject panelObj = CreateUIObject("CharacterSelectPanel", overlayObj.transform);
            RectTransform panelRect = panelObj.GetComponent<RectTransform>();
            SetCenteredRect(panelRect, Vector2.zero, new Vector2(1160f, 870f));

            UnityEngine.UI.Image panelImg = panelObj.AddComponent<UnityEngine.UI.Image>();
            panelImg.sprite = LoadSprite(SpritePanel);
            panelImg.preserveAspect = true;
            panelImg.raycastTarget = true;

            // Mode toggle buttons: 1 PLAYER / 2 PLAYERS
            UnityEngine.UI.Button onePlayerBtn = CreateSpriteButton(
                "OnePlayerButton", panelObj.transform, LoadSprite(SpriteBtn1Player),
                new Vector2(-148f, 232f), new Vector2(258f, 86f));

            UnityEngine.UI.Button twoPlayersBtn = CreateSpriteButton(
                "TwoPlayersButton", panelObj.transform, LoadSprite(SpriteBtn2Players),
                new Vector2(148f, 232f), new Vector2(258f, 86f));

            // Ornate divider below mode buttons
            GameObject dividerObj = CreateUIObject("ModeDivider", panelObj.transform);
            SetCenteredRect(dividerObj.GetComponent<RectTransform>(), new Vector2(0f, 178f), new Vector2(760f, 44f));
            UnityEngine.UI.Image dividerImg = dividerObj.AddComponent<UnityEngine.UI.Image>();
            dividerImg.sprite = LoadSprite(SpriteDivider);
            dividerImg.preserveAspect = true;
            dividerImg.raycastTarget = false;

            // Character Cards (Player 1 & Player 2)
            CreateCharacterCard(
                "Player1Card", panelObj.transform, "PLAYER 1", LoadSprite(SpriteCharRedSpear), font,
                new Vector2(-205f, -52f),
                out UnityEngine.UI.Button card1Btn,
                out UnityEngine.UI.Image card1Frame,
                out UnityEngine.UI.Image card1Portrait,
                out UnityEngine.UI.Image card1Gem,
                out TMP_Text card1Header);

            CreateCharacterCard(
                "Player2Card", panelObj.transform, "PLAYER 2", LoadSprite(SpriteCharBlueHammer), font,
                new Vector2(205f, -52f),
                out UnityEngine.UI.Button card2Btn,
                out UnityEngine.UI.Image card2Frame,
                out UnityEngine.UI.Image card2Portrait,
                out UnityEngine.UI.Image card2Gem,
                out TMP_Text card2Header);

            // Bottom action buttons: START and BACK
            UnityEngine.UI.Button startBtn = CreateSpriteButton(
                "StartButton", panelObj.transform, LoadSprite(SpriteBtnStart),
                new Vector2(-175f, -342f), new Vector2(285f, 95f));

            UnityEngine.UI.Button backBtn = CreateSpriteButton(
                "BackButton", panelObj.transform, LoadSprite(SpriteBtnBack),
                new Vector2(175f, -342f), new Vector2(285f, 95f));

            // Wire CharacterSelectPopupController
            CharacterSelectPopupController controller = overlayObj.AddComponent<CharacterSelectPopupController>();
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("overlayCanvasGroup").objectReferenceValue = overlayGroup;
            so.FindProperty("panelTransform").objectReferenceValue = panelRect;
            so.FindProperty("onePlayerButton").objectReferenceValue = onePlayerBtn;
            so.FindProperty("twoPlayersButton").objectReferenceValue = twoPlayersBtn;
            so.FindProperty("card1Button").objectReferenceValue = card1Btn;
            so.FindProperty("card1Frame").objectReferenceValue = card1Frame;
            so.FindProperty("card1Portrait").objectReferenceValue = card1Portrait;
            so.FindProperty("card1Gem").objectReferenceValue = card1Gem;
            so.FindProperty("card1Header").objectReferenceValue = card1Header;
            so.FindProperty("card2Button").objectReferenceValue = card2Btn;
            so.FindProperty("card2Frame").objectReferenceValue = card2Frame;
            so.FindProperty("card2Portrait").objectReferenceValue = card2Portrait;
            so.FindProperty("card2Gem").objectReferenceValue = card2Gem;
            so.FindProperty("card2Header").objectReferenceValue = card2Header;
            so.FindProperty("startButton").objectReferenceValue = startBtn;
            so.FindProperty("backButton").objectReferenceValue = backBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            return controller;
        }

        private static void CreateCharacterCard(
            string cardName,
            Transform parent,
            string headerText,
            Sprite characterSprite,
            TMP_FontAsset font,
            Vector2 position,
            out UnityEngine.UI.Button cardButton,
            out UnityEngine.UI.Image frameImage,
            out UnityEngine.UI.Image portraitImage,
            out UnityEngine.UI.Image gemImage,
            out TMP_Text headerLabel)
        {
            GameObject cardObj = CreateUIObject(cardName, parent);
            SetCenteredRect(cardObj.GetComponent<RectTransform>(), position, new Vector2(340f, 452f));

            frameImage = cardObj.AddComponent<UnityEngine.UI.Image>();
            frameImage.sprite = LoadSprite(SpriteCardFrame);
            frameImage.preserveAspect = true;
            frameImage.raycastTarget = true;

            cardButton = cardObj.AddComponent<UnityEngine.UI.Button>();
            cardButton.targetGraphic = frameImage;
            ApplyFantasyButtonColors(cardButton);

            // Header label ("PLAYER 1" / "PLAYER 2")
            GameObject headerObj = CreateUIObject("HeaderLabel", cardObj.transform);
            SetCenteredRect(headerObj.GetComponent<RectTransform>(), new Vector2(0f, 174f), new Vector2(240f, 40f));
            TextMeshProUGUI tmp = headerObj.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = headerText;
            tmp.fontSize = 24f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 2f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = HeaderTextColor;
            tmp.raycastTarget = false;
            headerLabel = tmp;

            // Character full-body portrait
            GameObject portraitObj = CreateUIObject("CharacterPortrait", cardObj.transform);
            SetCenteredRect(portraitObj.GetComponent<RectTransform>(), new Vector2(0f, -14f), new Vector2(256f, 326f));
            portraitImage = portraitObj.AddComponent<UnityEngine.UI.Image>();
            portraitImage.sprite = characterSprite;
            portraitImage.preserveAspect = true;
            portraitImage.raycastTarget = false;

            // Glowing bottom diamond gem indicator
            GameObject gemObj = CreateUIObject("GemIndicator", cardObj.transform);
            SetCenteredRect(gemObj.GetComponent<RectTransform>(), new Vector2(0f, -206f), new Vector2(54f, 54f));
            gemImage = gemObj.AddComponent<UnityEngine.UI.Image>();
            gemImage.sprite = LoadSprite(SpriteGemSelector);
            gemImage.preserveAspect = true;
            gemImage.raycastTarget = false;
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
            cb.highlightedColor = new Color(0.90f, 0.98f, 1f, 1f);
            cb.pressedColor = new Color(0.70f, 0.86f, 0.96f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f);
            cb.fadeDuration = 0.08f;
            button.colors = cb;
        }

        private static UnityEngine.UI.Button FindOrAttachButtonByHint(Transform root, string nameHint, Sprite spriteHint)
        {
            Transform settingsOverlay = root.Find("SettingsPopupOverlay");
            Transform charOverlay = root.Find("CharacterSelectPopupOverlay");

            UnityEngine.UI.Button[] buttons = root.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            foreach (UnityEngine.UI.Button btn in buttons)
            {
                if ((settingsOverlay != null && btn.transform.IsChildOf(settingsOverlay))
                    || (charOverlay != null && btn.transform.IsChildOf(charOverlay)))
                {
                    continue;
                }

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
            Transform settingsOverlay = root.Find("SettingsPopupOverlay");
            Transform charOverlay = root.Find("CharacterSelectPopupOverlay");

            UnityEngine.UI.Image[] images = root.GetComponentsInChildren<UnityEngine.UI.Image>(true);
            foreach (UnityEngine.UI.Image img in images)
            {
                if ((settingsOverlay != null && img.transform.IsChildOf(settingsOverlay))
                    || (charOverlay != null && img.transform.IsChildOf(charOverlay)))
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

        private static void EnsureEventSystem()
        {
            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                Undo.RegisterCreatedObjectUndo(esObj, "Create EventSystem");
                esObj.AddComponent<EventSystem>();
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

            UnityEngine.UI.CanvasScaler scaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            return canvas;
        }

        private static void SavePrefab(GameObject overlayObj)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            PrefabUtility.SaveAsPrefabAsset(overlayObj, PrefabPath);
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
                Debug.LogWarning($"[CharacterSelectBuilder] Sprite not found at: {path}");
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
