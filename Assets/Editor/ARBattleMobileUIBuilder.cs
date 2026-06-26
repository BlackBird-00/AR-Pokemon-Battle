using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class ARBattleMobileUIBuilder
{
    private const string CanvasName = "MobileBattleCanvas";

    private static readonly Color PanelColor = new Color(0.025f, 0.035f, 0.045f, 0.86f);
    private static readonly Color PanelColorStrong = new Color(0.018f, 0.026f, 0.034f, 0.94f);
    private static readonly Color LineColor = new Color(0.12f, 0.88f, 0.95f, 0.72f);
    private static readonly Color TextColor = new Color(0.86f, 0.96f, 0.98f, 1f);
    private static readonly Color MutedTextColor = new Color(0.58f, 0.72f, 0.76f, 1f);
    private static readonly Color ButtonColor = new Color(0.08f, 0.16f, 0.20f, 0.96f);
    private static readonly Color ButtonHighlightColor = new Color(0.10f, 0.36f, 0.42f, 1f);

    private static Font cachedFont;

    [MenuItem("AR Battle/Build Mobile UI")]
    public static void BuildMobileUI()
    {
        UIManager uiManager = FindOrCreateUIManager();
        EnsureDetailModelPresenter(uiManager.gameObject);
        GameObject oldCanvas = GameObject.Find(CanvasName);
        if (oldCanvas != null)
        {
            Undo.DestroyObjectImmediate(oldCanvas);
        }

        GameObject canvasObject = new GameObject(CanvasName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(UIRaycastCleaner));
        Undo.RegisterCreatedObjectUndo(canvasObject, "Create Mobile Battle Canvas");
        canvasObject.SetActive(false);

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        EnsureEventSystem();

        GameObject detailPanel = BuildDetailPanel(canvasObject.transform, uiManager, out Text detailName, out Text detailHp, out Text detailMp, out Text detailOwner, out Text detailDesc, out Button registerButton, out Button rosterButton, out Button releaseButton, out Button detailButton);
        GameObject fullDetailPanel = BuildFullDetailPanel(canvasObject.transform, uiManager, out Text fullDetailText, out Button fullDetailCloseButton, out Button[] equipSkillButtons);
        GameObject promptPanel = BuildPromptPanel(canvasObject.transform, uiManager, out Text promptText);
        GameObject wildPromptPanel = BuildWildBattlePromptPanel(canvasObject.transform, uiManager, out Text wildPromptText, out Button[] wildCharacterButtons);
        GameObject battlePanel = BuildBattlePanel(canvasObject.transform, uiManager, out Text playerName, out Text playerHp, out Text playerMp, out Text enemyName, out Text enemyHp, out Text enemyMp, out Text turnText, out Text battleLog, out Button[] skillButtons);
        GameObject resultPanel = BuildResultPanel(canvasObject.transform, uiManager, out Text resultText, out Button killButton, out Button recruitButton, out Button resultCloseButton);
        GameObject rosterPanel = BuildRosterPanel(canvasObject.transform, uiManager, out Text rosterText);
        GameObject messagePanel = BuildMessagePanel(canvasObject.transform, out Text messageText);

        uiManager.detailPanel = detailPanel;
        uiManager.detailNameText = detailName;
        uiManager.detailHpText = detailHp;
        uiManager.detailMpText = detailMp;
        uiManager.detailOwnerText = detailOwner;
        uiManager.detailDescText = detailDesc;
        uiManager.registerButton = registerButton;
        uiManager.rosterButton = rosterButton;
        uiManager.releaseButton = releaseButton;
        uiManager.detailButton = detailButton;
        uiManager.fullDetailPanel = fullDetailPanel;
        uiManager.fullDetailText = fullDetailText;
        uiManager.fullDetailCloseButton = fullDetailCloseButton;
        uiManager.equipSkillButtons = equipSkillButtons;
        uiManager.battlePromptPanel = promptPanel;
        uiManager.battlePromptText = promptText;
        uiManager.wildBattlePromptPanel = wildPromptPanel;
        uiManager.wildBattlePromptText = wildPromptText;
        uiManager.wildBattleCharacterButtons = wildCharacterButtons;
        uiManager.battlePanel = battlePanel;
        uiManager.playerNameText = playerName;
        uiManager.playerHpText = playerHp;
        uiManager.playerMpText = playerMp;
        uiManager.enemyNameText = enemyName;
        uiManager.enemyHpText = enemyHp;
        uiManager.enemyMpText = enemyMp;
        uiManager.turnText = turnText;
        uiManager.battleLogText = battleLog;
        uiManager.skillButtons = skillButtons;
        uiManager.resultPanel = resultPanel;
        uiManager.resultText = resultText;
        uiManager.killButton = killButton;
        uiManager.recruitButton = recruitButton;
        uiManager.resultCloseButton = resultCloseButton;
        uiManager.rosterPanel = rosterPanel;
        uiManager.rosterText = rosterText;
        uiManager.messagePanel = messagePanel;
        uiManager.messageText = messageText;

        detailPanel.SetActive(false);
        fullDetailPanel.SetActive(false);
        promptPanel.SetActive(false);
        wildPromptPanel.SetActive(false);
        battlePanel.SetActive(false);
        resultPanel.SetActive(false);
        rosterPanel.SetActive(false);
        messagePanel.SetActive(false);

        DisableOtherCanvases(canvas);
        canvasObject.GetComponent<UIRaycastCleaner>().Clean();
        canvasObject.SetActive(true);

        EditorUtility.SetDirty(uiManager);
        Selection.activeGameObject = canvasObject;
        Debug.Log("Mobile battle UI generated. Preview with Game view set to 1080x1920 or 9:16 portrait.");
    }

    [MenuItem("AR Battle/Build Premium Mobile UI")]
    public static void BuildPremiumMobileUI()
    {
        BuildMobileUI();
        Debug.Log("Premium mobile UI generated with the current sci-fi flat template.");
    }

    [MenuItem("AR Battle/Fix UI Raycasts")]
    public static void FixUIRaycasts()
    {
        Canvas[] canvases = Object.FindObjectsOfType<Canvas>(true);
        for (int i = 0; i < canvases.Length; i++)
        {
            UIRaycastCleaner cleaner = canvases[i].GetComponent<UIRaycastCleaner>();
            if (cleaner == null)
            {
                cleaner = Undo.AddComponent<UIRaycastCleaner>(canvases[i].gameObject);
            }

            cleaner.Clean();
            EditorUtility.SetDirty(canvases[i].gameObject);
        }

        Debug.Log("UI raycasts fixed. Only Button children receive UI clicks.");
    }

    private static GameObject BuildDetailPanel(Transform parent, UIManager uiManager, out Text nameText, out Text hpText, out Text mpText, out Text ownerText, out Text descText, out Button registerButton, out Button rosterButton, out Button releaseButton, out Button detailButton)
    {
        GameObject panel = CreatePanel(parent, "DetailPanel", AnchorBottom(), PivotBottom(), new Vector2(980, 560), new Vector2(0, 72), PanelColorStrong);
        AddOutline(panel, LineColor, new Vector2(2, -2));
        CreateText(panel.transform, "TitleText", U("89d2 8272 6863 6848"), 24, TextAnchor.MiddleLeft, StretchTop(), new Vector2(44, -48), new Vector2(-44, -14), MutedTextColor);
        nameText = CreateText(panel.transform, "NameText", U("89d2 8272 540d 79f0 0020 004c 0076 002e 0031"), 42, TextAnchor.MiddleLeft, StretchTop(), new Vector2(44, -112), new Vector2(-44, -58), TextColor);
        hpText = CreateText(panel.transform, "HPText", "HP 100", 28, TextAnchor.MiddleLeft, StretchTop(), new Vector2(44, -166), new Vector2(-44, -126), TextColor);
        mpText = CreateText(panel.transform, "MPText", "MP 40", 28, TextAnchor.MiddleLeft, StretchTop(), new Vector2(44, -214), new Vector2(-44, -174), TextColor);
        ownerText = CreateText(panel.transform, "OwnerText", U("6240 5c5e ff1a 672a 62e5 6709"), 26, TextAnchor.MiddleLeft, StretchTop(), new Vector2(44, -258), new Vector2(-44, -222), LineColor);
        descText = CreateText(panel.transform, "DescriptionText", U("89d2 8272 4ecb 7ecd"), 26, TextAnchor.UpperLeft, StretchAll(), new Vector2(44, 140), new Vector2(-44, -285), MutedTextColor);
        registerButton = CreateButton(panel.transform, "RegisterButton", U("7ed1 5b9a"), new Vector2(0.16f, 0), PivotBottom(), new Vector2(210, 82), new Vector2(0, 42));
        detailButton = CreateButton(panel.transform, "DetailButton", U("8be6 60c5 002f 6280 80fd"), new Vector2(0.39f, 0), PivotBottom(), new Vector2(230, 82), new Vector2(0, 42));
        rosterButton = CreateButton(panel.transform, "RosterButton", U("89d2 8272 4ed3 5e93"), new Vector2(0.63f, 0), PivotBottom(), new Vector2(230, 82), new Vector2(0, 42));
        releaseButton = CreateButton(panel.transform, "ReleaseButton", U("653e 751f"), new Vector2(0.86f, 0), PivotBottom(), new Vector2(210, 82), new Vector2(0, 42));
        UnityEventTools.AddPersistentListener(registerButton.onClick, uiManager.OnRegisterButtonClick);
        UnityEventTools.AddPersistentListener(detailButton.onClick, uiManager.OnDetailButtonClick);
        UnityEventTools.AddPersistentListener(rosterButton.onClick, uiManager.OnRosterButtonClick);
        UnityEventTools.AddPersistentListener(releaseButton.onClick, uiManager.OnReleaseSelectedCharacterClick);
        return panel;
    }

    private static GameObject BuildFullDetailPanel(Transform parent, UIManager uiManager, out Text detailText, out Button closeButton, out Button[] skillButtons)
    {
        GameObject panel = CreatePanel(parent, "FullDetailPanel", AnchorCenter(), PivotCenter(), new Vector2(980, 1500), Vector2.zero, PanelColorStrong);
        AddOutline(panel, LineColor, new Vector2(2, -2));
        CreateText(panel.transform, "HeaderText", U("89d2 8272 8be6 60c5"), 34, TextAnchor.MiddleLeft, StretchTop(), new Vector2(46, -76), new Vector2(-150, -18), LineColor);
        closeButton = CreateButton(panel.transform, "FullDetailCloseButton", "X", new Vector2(1, 1), new Vector2(1, 1), new Vector2(72, 72), new Vector2(-36, -36));
        UnityEventTools.AddPersistentListener(closeButton.onClick, uiManager.OnFullDetailCloseButtonClick);

        detailText = CreateText(panel.transform, "FullDetailText", U("89d2 8272 6570 636e"), 25, TextAnchor.UpperLeft, StretchAll(), new Vector2(54, 575), new Vector2(-54, -104), TextColor);
        CreateText(panel.transform, "SkillTitleText", U("6280 80fd 914d 7f6e"), 28, TextAnchor.MiddleLeft, StretchTop(), new Vector2(54, -900), new Vector2(-54, -846), LineColor);

        skillButtons = new Button[8];
        float startY = -980f;
        for (int i = 0; i < skillButtons.Length; i++)
        {
            float xAnchor = i % 2 == 0 ? 0.275f : 0.725f;
            float y = startY - (i / 2) * 122f;
            skillButtons[i] = CreateButton(panel.transform, "SkillEquipButton" + i, U("6280 80fd"), new Vector2(xAnchor, 1), new Vector2(0.5f, 1), new Vector2(405, 92), new Vector2(0, y));
        }

        return panel;
    }

    private static GameObject BuildPromptPanel(Transform parent, UIManager uiManager, out Text promptText)
    {
        GameObject panel = CreatePanel(parent, "BattlePromptPanel", AnchorCenter(), PivotCenter(), new Vector2(900, 430), Vector2.zero, PanelColorStrong);
        AddOutline(panel, LineColor, new Vector2(2, -2));
        CreateText(panel.transform, "HeaderText", U("5bf9 6218 63d0 793a"), 24, TextAnchor.MiddleCenter, StretchTop(), new Vector2(40, -58), new Vector2(-40, -20), LineColor);
        promptText = CreateText(panel.transform, "PromptText", U("662f 5426 8fdb 5165 5bf9 6218 003f"), 36, TextAnchor.MiddleCenter, StretchAll(), new Vector2(60, 130), new Vector2(-60, -92), TextColor);
        Button confirmButton = CreateButton(panel.transform, "ConfirmButton", U("5f00 59cb 5bf9 6218"), new Vector2(0.28f, 0), PivotBottom(), new Vector2(300, 86), new Vector2(0, 58));
        Button cancelButton = CreateButton(panel.transform, "CancelButton", U("53d6 6d88"), new Vector2(0.72f, 0), PivotBottom(), new Vector2(300, 86), new Vector2(0, 58));
        UnityEventTools.AddPersistentListener(confirmButton.onClick, uiManager.OnBattleConfirmClick);
        UnityEventTools.AddPersistentListener(cancelButton.onClick, uiManager.OnBattleCancelClick);
        return panel;
    }

    private static GameObject BuildWildBattlePromptPanel(Transform parent, UIManager uiManager, out Text promptText, out Button[] characterButtons)
    {
        GameObject panel = CreatePanel(parent, "WildBattlePromptPanel", AnchorCenter(), PivotCenter(), new Vector2(920, 700), Vector2.zero, PanelColorStrong);
        AddOutline(panel, LineColor, new Vector2(2, -2));
        CreateText(panel.transform, "HeaderText", U("91ce 602a 5bf9 6218"), 30, TextAnchor.MiddleLeft, StretchTop(), new Vector2(46, -76), new Vector2(-140, -20), LineColor);
        Button closeButton = CreateButton(panel.transform, "WildBattleCancelButton", "X", new Vector2(1, 1), new Vector2(1, 1), new Vector2(72, 72), new Vector2(-36, -36));
        UnityEventTools.AddPersistentListener(closeButton.onClick, uiManager.OnWildBattleCancelClick);

        promptText = CreateText(panel.transform, "WildBattlePromptText", U("9009 62e9 51fa 6218 89d2 8272"), 30, TextAnchor.MiddleCenter, StretchTop(), new Vector2(54, -190), new Vector2(-54, -92), TextColor);

        characterButtons = new Button[4];
        characterButtons[0] = CreateButton(panel.transform, "WildBattleCharacterButton0", U("89d2 8272 0020 0031"), new Vector2(0.5f, 0.55f), PivotCenter(), new Vector2(760, 86), Vector2.zero);
        characterButtons[1] = CreateButton(panel.transform, "WildBattleCharacterButton1", U("89d2 8272 0020 0032"), new Vector2(0.5f, 0.40f), PivotCenter(), new Vector2(760, 86), Vector2.zero);
        characterButtons[2] = CreateButton(panel.transform, "WildBattleCharacterButton2", U("89d2 8272 0020 0033"), new Vector2(0.5f, 0.25f), PivotCenter(), new Vector2(760, 86), Vector2.zero);
        characterButtons[3] = CreateButton(panel.transform, "WildBattleCharacterButton3", U("89d2 8272 0020 0034"), new Vector2(0.5f, 0.10f), PivotCenter(), new Vector2(760, 86), Vector2.zero);

        UnityEventTools.AddPersistentListener(characterButtons[0].onClick, uiManager.OnWildBattleCharacterButton0);
        UnityEventTools.AddPersistentListener(characterButtons[1].onClick, uiManager.OnWildBattleCharacterButton1);
        UnityEventTools.AddPersistentListener(characterButtons[2].onClick, uiManager.OnWildBattleCharacterButton2);
        UnityEventTools.AddPersistentListener(characterButtons[3].onClick, uiManager.OnWildBattleCharacterButton3);
        return panel;
    }

    private static GameObject BuildBattlePanel(Transform parent, UIManager uiManager, out Text playerName, out Text playerHp, out Text playerMp, out Text enemyName, out Text enemyHp, out Text enemyMp, out Text turnText, out Text battleLog, out Button[] skillButtons)
    {
        GameObject root = CreateTransparentPanel(parent, "BattlePanel");

        GameObject top = CreatePanel(root.transform, "TopStatusPanel", AnchorTop(), PivotTop(), new Vector2(1000, 230), new Vector2(0, -70), PanelColor);
        AddOutline(top, LineColor, new Vector2(1.5f, -1.5f));
        playerName = CreateText(top.transform, "PlayerNameText", U("5df1 65b9 0020 004c 0076 002e 0031"), 28, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(0.48f, 1), new Vector2(0.5f, 0.5f), new Vector2(36, -20), new Vector2(-20, -20), TextColor);
        playerHp = CreateText(top.transform, "PlayerHPText", "HP 100/100", 24, TextAnchor.MiddleLeft, new Vector2(0, 0.18f), new Vector2(0.48f, 0.58f), new Vector2(0.5f, 0.5f), new Vector2(36, 0), new Vector2(-20, 0), TextColor);
        playerMp = CreateText(top.transform, "PlayerMPText", "MP 40/40", 24, TextAnchor.MiddleLeft, new Vector2(0, 0), new Vector2(0.48f, 0.32f), new Vector2(0.5f, 0.5f), new Vector2(36, 0), new Vector2(-20, 0), MutedTextColor);
        enemyName = CreateText(top.transform, "EnemyNameText", U("654c 65b9 0020 004c 0076 002e 0031"), 28, TextAnchor.MiddleRight, new Vector2(0.52f, 0.5f), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(20, -20), new Vector2(-36, -20), TextColor);
        enemyHp = CreateText(top.transform, "EnemyHPText", "HP 100/100", 24, TextAnchor.MiddleRight, new Vector2(0.52f, 0.18f), new Vector2(1, 0.58f), new Vector2(0.5f, 0.5f), new Vector2(20, 0), new Vector2(-36, 0), TextColor);
        enemyMp = CreateText(top.transform, "EnemyMPText", "MP 40/40", 24, TextAnchor.MiddleRight, new Vector2(0.52f, 0), new Vector2(1, 0.32f), new Vector2(0.5f, 0.5f), new Vector2(20, 0), new Vector2(-36, 0), MutedTextColor);
        turnText = CreateText(top.transform, "TurnText", U("4f60 7684 56de 5408"), 30, TextAnchor.MiddleCenter, new Vector2(0.32f, 0), new Vector2(0.68f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, LineColor);

        GameObject bottom = CreatePanel(root.transform, "BottomCommandPanel", AnchorBottom(), PivotBottom(), new Vector2(1080, 520), Vector2.zero, PanelColorStrong);
        AddOutline(bottom, LineColor, new Vector2(0, 2));
        CreateText(bottom.transform, "CommandTitleText", U("6307 4ee4"), 22, TextAnchor.MiddleLeft, StretchTop(), new Vector2(42, -50), new Vector2(-42, -14), LineColor);
        battleLog = CreateText(bottom.transform, "BattleLogText", U("6218 6597 5f00 59cb"), 24, TextAnchor.UpperCenter, StretchTop(), new Vector2(42, -160), new Vector2(-42, -58), TextColor);

        skillButtons = new Button[4];
        skillButtons[0] = CreateButton(bottom.transform, "SkillButton0", U("6280 80fd 0020 0031"), new Vector2(0.27f, 0.39f), PivotCenter(), new Vector2(440, 104), Vector2.zero);
        skillButtons[1] = CreateButton(bottom.transform, "SkillButton1", U("6280 80fd 0020 0032"), new Vector2(0.73f, 0.39f), PivotCenter(), new Vector2(440, 104), Vector2.zero);
        skillButtons[2] = CreateButton(bottom.transform, "SkillButton2", U("6280 80fd 0020 0033"), new Vector2(0.27f, 0.14f), PivotCenter(), new Vector2(440, 104), Vector2.zero);
        skillButtons[3] = CreateButton(bottom.transform, "SkillButton3", U("6280 80fd 0020 0034"), new Vector2(0.73f, 0.14f), PivotCenter(), new Vector2(440, 104), Vector2.zero);
        UnityEventTools.AddPersistentListener(skillButtons[0].onClick, uiManager.OnSkillButton0);
        UnityEventTools.AddPersistentListener(skillButtons[1].onClick, uiManager.OnSkillButton1);
        UnityEventTools.AddPersistentListener(skillButtons[2].onClick, uiManager.OnSkillButton2);
        UnityEventTools.AddPersistentListener(skillButtons[3].onClick, uiManager.OnSkillButton3);

        return root;
    }

    private static GameObject BuildResultPanel(Transform parent, UIManager uiManager, out Text resultText, out Button killButton, out Button recruitButton, out Button closeButton)
    {
        GameObject panel = CreatePanel(parent, "ResultPanel", AnchorCenter(), PivotCenter(), new Vector2(900, 520), Vector2.zero, PanelColorStrong);
        AddOutline(panel, LineColor, new Vector2(2, -2));
        CreateText(panel.transform, "HeaderText", U("6218 6597 7ed3 679c"), 24, TextAnchor.MiddleCenter, StretchTop(), new Vector2(40, -58), new Vector2(-40, -20), LineColor);
        resultText = CreateText(panel.transform, "ResultText", U("6218 6597 7ed3 679c"), 34, TextAnchor.MiddleCenter, StretchAll(), new Vector2(70, 150), new Vector2(-70, -130), TextColor);
        killButton = CreateButton(panel.transform, "KillButton", U("51fb 6740 5347 7ea7"), new Vector2(0.24f, 0), PivotBottom(), new Vector2(260, 86), new Vector2(0, 70));
        recruitButton = CreateButton(panel.transform, "RecruitButton", U("6536 670d 52a0 5165"), new Vector2(0.50f, 0), PivotBottom(), new Vector2(260, 86), new Vector2(0, 70));
        closeButton = CreateButton(panel.transform, "ExitBattleButton", U("9000 51fa 6218 6597"), new Vector2(0.76f, 0), PivotBottom(), new Vector2(260, 86), new Vector2(0, 70));
        UnityEventTools.AddPersistentListener(killButton.onClick, uiManager.OnKillButtonClick);
        UnityEventTools.AddPersistentListener(recruitButton.onClick, uiManager.OnRecruitButtonClick);
        UnityEventTools.AddPersistentListener(closeButton.onClick, uiManager.OnCloseResultButtonClick);
        return panel;
    }

    private static GameObject BuildRosterPanel(Transform parent, UIManager uiManager, out Text rosterText)
    {
        GameObject panel = CreatePanel(parent, "RosterPanel", AnchorCenter(), PivotCenter(), new Vector2(920, 900), Vector2.zero, PanelColorStrong);
        AddOutline(panel, LineColor, new Vector2(2, -2));
        CreateText(panel.transform, "HeaderText", U("89d2 8272 4ed3 5e93"), 32, TextAnchor.MiddleLeft, StretchTop(), new Vector2(46, -70), new Vector2(-140, -20), LineColor);
        Button closeButton = CreateButton(panel.transform, "CloseButton", "X", new Vector2(1, 1), new Vector2(1, 1), new Vector2(72, 72), new Vector2(-34, -34));
        UnityEventTools.AddPersistentListener(closeButton.onClick, uiManager.OnClosePanelButtonClick);
        rosterText = CreateText(panel.transform, "RosterText", U("4ed3 5e93 4e3a 7a7a"), 28, TextAnchor.UpperLeft, StretchAll(), new Vector2(54, 70), new Vector2(-54, -110), TextColor);
        return panel;
    }

    private static GameObject BuildMessagePanel(Transform parent, out Text messageText)
    {
        GameObject panel = CreatePanel(parent, "MessagePanel", new Vector2(0.5f, 0.14f), PivotCenter(), new Vector2(920, 170), Vector2.zero, PanelColorStrong);
        AddOutline(panel, LineColor, new Vector2(1.5f, -1.5f));
        messageText = CreateText(panel.transform, "MessageText", U("63d0 793a"), 28, TextAnchor.MiddleCenter, StretchAll(), new Vector2(36, 12), new Vector2(-110, -12), TextColor);
        Button closeButton = CreateButton(panel.transform, "CloseButton", "X", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(70, 70), new Vector2(-34, 0));
        UIManager uiManager = Object.FindObjectOfType<UIManager>();
        if (uiManager != null)
        {
            UnityEventTools.AddPersistentListener(closeButton.onClick, uiManager.OnCloseMessageButtonClick);
        }
        return panel;
    }

    private static UIManager FindOrCreateUIManager()
    {
        UIManager uiManager = Object.FindObjectOfType<UIManager>();
        if (uiManager != null)
        {
            return uiManager;
        }

        GameObject managers = GameObject.Find("ARBattleManagers");
        if (managers == null)
        {
            managers = new GameObject("ARBattleManagers");
            Undo.RegisterCreatedObjectUndo(managers, "Create ARBattleManagers");
        }

        return managers.GetComponent<UIManager>() ?? Undo.AddComponent<UIManager>(managers);
    }

    private static void EnsureDetailModelPresenter(GameObject managerObject)
    {
        DetailModelPresenter presenter = Object.FindObjectOfType<DetailModelPresenter>();
        if (presenter == null)
        {
            presenter = managerObject.GetComponent<DetailModelPresenter>();
            if (presenter == null)
            {
                presenter = Undo.AddComponent<DetailModelPresenter>(managerObject);
            }
        }

        if (presenter.detailModelSlot != null)
        {
            return;
        }

        Camera camera = Camera.main;
        Transform parent = camera != null ? camera.transform : null;
        GameObject slot = new GameObject("DetailModelSlot");
        Undo.RegisterCreatedObjectUndo(slot, "Create DetailModelSlot");
        if (parent != null)
        {
            slot.transform.SetParent(parent, false);
            slot.transform.localPosition = new Vector3(0f, -0.25f, 1.2f);
            slot.transform.localRotation = Quaternion.identity;
            slot.transform.localScale = Vector3.one;
        }

        presenter.detailModelSlot = slot.transform;
        EditorUtility.SetDirty(presenter);
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Undo.RegisterCreatedObjectUndo(eventSystem, "Create EventSystem");
    }

    private static void DisableOtherCanvases(Canvas activeCanvas)
    {
        Canvas[] canvases = Object.FindObjectsOfType<Canvas>();
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas != null && canvas != activeCanvas && canvas.gameObject.activeSelf)
            {
                Undo.RecordObject(canvas.gameObject, "Disable Old Canvas");
                canvas.gameObject.SetActive(false);
            }
        }
    }

    private static GameObject CreateTransparentPanel(Transform parent, string name)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return obj;
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 position, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return obj;
    }

    private static Text CreateText(Transform parent, string name, string value, int fontSize, TextAnchor alignment, RectAnchor anchors, Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        Text text = obj.GetComponent<Text>();
        text.text = value;
        text.font = GetUiFont();
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchors.min;
        rect.anchorMax = anchors.max;
        rect.pivot = anchors.pivot;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return text;
    }

    private static Text CreateText(Transform parent, string name, string value, int fontSize, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        return CreateText(parent, name, value, fontSize, alignment, new RectAnchor(anchorMin, anchorMax, pivot), offsetMin, offsetMax, color);
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 position)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        obj.transform.SetParent(parent, false);

        Image image = obj.GetComponent<Image>();
        image.color = ButtonColor;
        image.raycastTarget = true;

        Outline outline = obj.GetComponent<Outline>();
        outline.effectColor = LineColor;
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        Button button = obj.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = ButtonColor;
        colors.highlightedColor = ButtonHighlightColor;
        colors.pressedColor = new Color(0.04f, 0.44f, 0.50f, 1f);
        colors.selectedColor = ButtonHighlightColor;
        colors.disabledColor = new Color(0.08f, 0.09f, 0.10f, 0.55f);
        button.colors = colors;

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = position;

        CreateText(obj.transform, "Text", label, 28, TextAnchor.MiddleCenter, StretchAll(), new Vector2(12, 8), new Vector2(-12, -8), TextColor);
        return button;
    }

    private static void AddOutline(GameObject obj, Color color, Vector2 distance)
    {
        Outline outline = obj.GetComponent<Outline>();
        if (outline == null)
        {
            outline = obj.AddComponent<Outline>();
        }

        outline.effectColor = color;
        outline.effectDistance = distance;
    }

    private static Font GetUiFont()
    {
        if (cachedFont != null)
        {
            return cachedFont;
        }

        cachedFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial" }, 24);
        if (cachedFont != null)
        {
            return cachedFont;
        }

        cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return cachedFont;
    }

    private static string U(string hexCodes)
    {
        string[] parts = hexCodes.Split(' ');
        char[] chars = new char[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            chars[i] = (char)System.Convert.ToInt32(parts[i], 16);
        }

        return new string(chars);
    }

    private static RectAnchor StretchAll()
    {
        return new RectAnchor(Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
    }

    private static RectAnchor StretchTop()
    {
        return new RectAnchor(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1));
    }

    private static Vector2 AnchorCenter()
    {
        return new Vector2(0.5f, 0.5f);
    }

    private static Vector2 AnchorTop()
    {
        return new Vector2(0.5f, 1f);
    }

    private static Vector2 AnchorBottom()
    {
        return new Vector2(0.5f, 0f);
    }

    private static Vector2 PivotCenter()
    {
        return new Vector2(0.5f, 0.5f);
    }

    private static Vector2 PivotTop()
    {
        return new Vector2(0.5f, 1f);
    }

    private static Vector2 PivotBottom()
    {
        return new Vector2(0.5f, 0f);
    }

    private struct RectAnchor
    {
        public Vector2 min;
        public Vector2 max;
        public Vector2 pivot;

        public RectAnchor(Vector2 min, Vector2 max, Vector2 pivot)
        {
            this.min = min;
            this.max = max;
            this.pivot = pivot;
        }
    }
}
