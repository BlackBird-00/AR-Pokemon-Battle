using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Detail Panel")]
    public GameObject detailPanel;
    public Text detailNameText;
    public Text detailHpText;
    public Text detailMpText;
    public Text detailOwnerText;
    public Text detailDescText;
    public Button registerButton;
    public Button rosterButton;
    public Button releaseButton;
    public Button detailButton;

    [Header("Full Detail Panel")]
    public GameObject fullDetailPanel;
    public Text fullDetailText;
    public Button fullDetailCloseButton;
    public Button[] equipSkillButtons;

    [Header("Battle Prompt")]
    public GameObject battlePromptPanel;
    public Text battlePromptText;

    [Header("Wild Battle Prompt")]
    public GameObject wildBattlePromptPanel;
    public Text wildBattlePromptText;
    public Button[] wildBattleCharacterButtons;

    [Header("Battle Panel")]
    public GameObject battlePanel;
    public Text playerNameText;
    public Text playerHpText;
    public Text playerMpText;
    public Text enemyNameText;
    public Text enemyHpText;
    public Text enemyMpText;
    public Text turnText;
    public Text battleLogText;
    public Button[] skillButtons;

    [Header("Result Panel")]
    public GameObject resultPanel;
    public Text resultText;
    public Button killButton;
    public Button recruitButton;
    public Button resultCloseButton;

    [Header("Roster Panel")]
    public GameObject rosterPanel;
    public Text rosterText;

    [Header("Message")]
    public GameObject messagePanel;
    public Text messageText;
    public float messageAutoHideSeconds = 1.8f;

    private readonly List<string> battleLogs = new List<string>();
    private CardController detailCard;
    private CharacterData selectedRosterCharacter;
    private CharacterData fullDetailCharacter;
    private readonly List<SkillData> fullDetailUnlockedSkills = new List<SkillData>();
    private readonly List<CharacterData> wildPromptOwnedCharacters = new List<CharacterData>();
    private CardController promptPlayerCard;
    private CardController promptEnemyCard;
    private WildMonsterController promptWildMonster;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        EnsureEventSystem();
        BindButtonEvents();
        CleanCanvasRaycasts();
        HideAllPanels();
    }

    public void ShowDetailPanel(CardController card, bool owned)
    {
        detailCard = card;
        HideAllPanels();
        SetActive(detailPanel, true);

        CharacterData data = card.data;
        int level = owned ? PlayerRoster.Instance.GetLevel(data) : data.startLevel;
        SetText(detailNameText, data.characterName + " Lv." + level);
        SetText(detailHpText, "HP: " + data.GetMaxHP(level));
        SetText(detailMpText, "MP: " + data.GetMaxMP(level) + "  EXP: " + (owned ? PlayerRoster.Instance.GetExperience(data) + "/" + PlayerRoster.Instance.GetExpToNextLevel(level) : "0/" + PlayerRoster.Instance.GetExpToNextLevel(level)));
        SetText(detailOwnerText, owned ? "\u6240\u5c5e\uff1a\u5df1\u65b9\u4ed3\u5e93" : "\u6240\u5c5e\uff1a\u672a\u62e5\u6709");
        SetText(detailDescText, BuildCharacterDetailText(data, level, owned));
        if (DetailModelPresenter.Instance != null)
        {
            DetailModelPresenter.Instance.Show(data);
        }

        if (registerButton != null)
        {
            bool canBindStarter = !owned && PlayerRoster.Instance.CanBindStarter(data);
            registerButton.gameObject.SetActive(canBindStarter);
        }

        if (releaseButton != null)
        {
            releaseButton.gameObject.SetActive(owned);
        }

        if (detailButton != null)
        {
            detailButton.gameObject.SetActive(true);
        }
    }

    public void ShowFullDetailPanel(CharacterData data)
    {
        if (data == null)
        {
            ShowMessage("\u6ca1\u6709\u53ef\u67e5\u770b\u7684\u89d2\u8272\u6570\u636e\u3002");
            return;
        }

        fullDetailCharacter = data;
        bool owned = PlayerRoster.Instance.IsOwned(data);
        int level = owned ? PlayerRoster.Instance.GetLevel(data) : data.startLevel;
        HideAllPanels();
        SetActive(fullDetailPanel, true);

        if (DetailModelPresenter.Instance != null)
        {
            DetailModelPresenter.Instance.Show(data);
        }

        SetText(fullDetailText, BuildFullDetailText(data, level, owned));
        RefreshEquipSkillButtons(data, level, owned);
    }

    public void ShowBattlePrompt(CardController playerCard, CardController enemyCard)
    {
        promptPlayerCard = playerCard;
        promptEnemyCard = enemyCard;
        HideAllPanels();
        SetActive(battlePromptPanel, true);

        string text = "\u68c0\u6d4b\u5230 " + playerCard.data.characterName + " \u4e0e " + enemyCard.data.characterName + "\uff0c\u662f\u5426\u8fdb\u5165\u5bf9\u6218\uff1f";
        SetText(battlePromptText, text);
    }

    public void ShowWildBattlePrompt(WildMonsterController wildMonster)
    {
        if (wildMonster == null || wildMonster.data == null)
        {
            ShowMessage("\u91ce\u602a\u6570\u636e\u4e22\u5931\uff0c\u65e0\u6cd5\u5bf9\u6218\u3002");
            return;
        }

        promptWildMonster = wildMonster;
        wildPromptOwnedCharacters.Clear();
        wildPromptOwnedCharacters.AddRange(PlayerRoster.Instance.GetKnownOwnedCharacters());

        if (wildPromptOwnedCharacters.Count == 0)
        {
            ShowMessage("\u4ed3\u5e93\u4e2d\u6ca1\u6709\u53ef\u51fa\u6218\u7684\u89d2\u8272\u3002");
            return;
        }

        HideAllPanels();
        if (wildBattlePromptPanel == null)
        {
            BattleManager.Instance.StartWildBattle(wildPromptOwnedCharacters[0], wildMonster.data, wildMonster.level, wildMonster);
            return;
        }

        SetActive(wildBattlePromptPanel, true);
        SetText(wildBattlePromptText, "\u53d1\u73b0\u91ce\u602a " + wildMonster.data.characterName + " Lv." + wildMonster.level + "\n\u9009\u62e9\u51fa\u6218\u89d2\u8272");
        RefreshWildBattleButtons();
    }

    public void ShowBattlePanel(RuntimeCharacter player, RuntimeCharacter enemy, BattleTurn turn)
    {
        HideAllPanels();
        battleLogs.Clear();
        SetActive(battlePanel, true);
        RefreshBattlePanel(player, enemy, turn);
        ShowBattleLog("\u6218\u6597\u5f00\u59cb\u3002");
    }

    public void RefreshBattlePanel(RuntimeCharacter player, RuntimeCharacter enemy, BattleTurn turn)
    {
        SetActive(battlePanel, true);

        SetText(playerNameText, player.DisplayName + " Lv." + player.Level);
        SetText(playerHpText, "HP: " + player.CurrentHP + "/" + player.MaxHP);
        SetText(playerMpText, "MP: " + player.CurrentMP + "/" + player.MaxMP);
        SetText(enemyNameText, enemy.DisplayName + " Lv." + enemy.Level);
        SetText(enemyHpText, "HP: " + enemy.CurrentHP + "/" + enemy.MaxHP);
        SetText(enemyMpText, "MP: " + enemy.CurrentMP + "/" + enemy.MaxMP);

        string turnLabel = turn == BattleTurn.Player ? "\u4f60\u7684\u56de\u5408" : turn == BattleTurn.Enemy ? "\u654c\u65b9\u56de\u5408" : "\u6218\u6597\u7ed3\u675f";
        SetText(turnText, turnLabel);

        RefreshSkillButtons(player, turn == BattleTurn.Player);
    }

    public void ShowResultPanel(string text, bool playerWon)
    {
        SetActive(resultPanel, true);
        SetText(resultText, text);

        if (killButton != null)
        {
            killButton.gameObject.SetActive(playerWon);
        }

        if (recruitButton != null)
        {
            recruitButton.gameObject.SetActive(playerWon);
        }

        if (resultCloseButton != null)
        {
            resultCloseButton.gameObject.SetActive(true);
        }
    }

    public void ShowBattleLog(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        battleLogs.Add(text);
        while (battleLogs.Count > 5)
        {
            battleLogs.RemoveAt(0);
        }

        SetText(battleLogText, string.Join("\n", battleLogs));
    }

    public void ShowMessage(string text)
    {
        SetActive(messagePanel, true);
        SetText(messageText, text);
        CancelInvoke("HideMessage");
        Invoke("HideMessage", messageAutoHideSeconds);
    }

    public void HideMessage()
    {
        SetActive(messagePanel, false);
    }

    public void ShowRosterPanel()
    {
        HideAllPanels();
        SetActive(rosterPanel, true);
        CharacterData visibleData = detailCard != null ? detailCard.data : null;
        selectedRosterCharacter = visibleData;
        SetText(rosterText, PlayerRoster.Instance.BuildRosterText(visibleData));
    }

    public void HideAllPanels()
    {
        SetActive(detailPanel, false);
        SetActive(fullDetailPanel, false);
        SetActive(battlePromptPanel, false);
        SetActive(wildBattlePromptPanel, false);
        SetActive(battlePanel, false);
        SetActive(resultPanel, false);
        SetActive(rosterPanel, false);
        SetActive(messagePanel, false);
        if (DetailModelPresenter.Instance != null)
        {
            DetailModelPresenter.Instance.Clear();
        }
    }

    public void OnRegisterButtonClick()
    {
        if (detailCard != null)
        {
            detailCard.RegisterAsPlayer();
            ShowDetailPanel(detailCard, true);
            ShowMessage("\u5df2\u7ed1\u5b9a\u4e3a\u521d\u59cb\u5df1\u65b9\u89d2\u8272\u3002");
        }
    }

    public void OnRosterButtonClick()
    {
        ShowRosterPanel();
    }

    public void OnDetailButtonClick()
    {
        CharacterData data = detailCard != null ? detailCard.data : selectedRosterCharacter;
        ShowFullDetailPanel(data);
    }

    public void OnReleaseSelectedCharacterClick()
    {
        CharacterData data = selectedRosterCharacter != null ? selectedRosterCharacter : (detailCard != null ? detailCard.data : null);
        if (data == null || !PlayerRoster.Instance.IsOwned(data))
        {
            ShowMessage("\u6ca1\u6709\u53ef\u653e\u751f\u7684\u89d2\u8272\u3002");
            return;
        }

        bool lastCharacter = PlayerRoster.Instance.GetOwnedCharacterIds().Count <= 1;
        PlayerRoster.Instance.ReleaseCharacter(data);
        HideAllPanels();
        ShowMessage(lastCharacter ? "\u5df2\u653e\u751f\u3002\u4ed3\u5e93\u5df2\u7a7a\uff0c\u9700\u8981\u91cd\u65b0\u7ed1\u5b9a\u6216\u6536\u670d\u89d2\u8272\u624d\u80fd\u6218\u6597\u3002" : "\u5df2\u653e\u751f " + data.characterName + "\uff0c\u7b49\u7ea7\u548c\u7ecf\u9a8c\u5df2\u6e05\u9664\u3002");
        GameManager.Instance.RefreshGameState();
    }

    public void OnClosePanelButtonClick()
    {
        HideAllPanels();
        GameManager.Instance.RefreshGameState();
    }

    public void OnFullDetailCloseButtonClick()
    {
        HideAllPanels();
        GameManager.Instance.RefreshGameState();
    }

    public void OnCloseMessageButtonClick()
    {
        CancelInvoke("HideMessage");
        HideMessage();
    }

    public void OnBattleConfirmClick()
    {
        if (promptPlayerCard != null && promptEnemyCard != null)
        {
            BattleManager.Instance.StartBattle(promptPlayerCard, promptEnemyCard);
        }
    }

    public void OnBattleCancelClick()
    {
        promptPlayerCard = null;
        promptEnemyCard = null;
        promptWildMonster = null;
        HideAllPanels();
        GameManager.Instance.RefreshGameState();
    }

    public void OnWildBattleCancelClick()
    {
        promptWildMonster = null;
        HideAllPanels();
        GameManager.Instance.RefreshGameState();
    }

    public void OnSkillButton0()
    {
        OnSkillButtonClick(0);
    }

    public void OnSkillButton1()
    {
        OnSkillButtonClick(1);
    }

    public void OnSkillButton2()
    {
        OnSkillButtonClick(2);
    }

    public void OnSkillButton3()
    {
        OnSkillButtonClick(3);
    }

    public void OnEquipSkillButton0()
    {
        OnEquipSkillButtonClick(0);
    }

    public void OnEquipSkillButton1()
    {
        OnEquipSkillButtonClick(1);
    }

    public void OnEquipSkillButton2()
    {
        OnEquipSkillButtonClick(2);
    }

    public void OnEquipSkillButton3()
    {
        OnEquipSkillButtonClick(3);
    }

    public void OnEquipSkillButton4()
    {
        OnEquipSkillButtonClick(4);
    }

    public void OnEquipSkillButton5()
    {
        OnEquipSkillButtonClick(5);
    }

    public void OnEquipSkillButton6()
    {
        OnEquipSkillButtonClick(6);
    }

    public void OnEquipSkillButton7()
    {
        OnEquipSkillButtonClick(7);
    }

    public void OnWildBattleCharacterButton0()
    {
        OnWildBattleCharacterButtonClick(0);
    }

    public void OnWildBattleCharacterButton1()
    {
        OnWildBattleCharacterButtonClick(1);
    }

    public void OnWildBattleCharacterButton2()
    {
        OnWildBattleCharacterButtonClick(2);
    }

    public void OnWildBattleCharacterButton3()
    {
        OnWildBattleCharacterButtonClick(3);
    }

    public void OnSkillButtonClick(int skillIndex)
    {
        BattleManager.Instance.PlayerUseSkill(skillIndex);
    }

    public void OnEquipSkillButtonClick(int skillIndex)
    {
        if (fullDetailCharacter == null || skillIndex < 0 || skillIndex >= fullDetailUnlockedSkills.Count)
        {
            return;
        }

        EquipSkill(fullDetailCharacter, fullDetailUnlockedSkills[skillIndex]);
        bool owned = PlayerRoster.Instance.IsOwned(fullDetailCharacter);
        int level = owned ? PlayerRoster.Instance.GetLevel(fullDetailCharacter) : fullDetailCharacter.startLevel;
        SetText(fullDetailText, BuildFullDetailText(fullDetailCharacter, level, owned));
        RefreshEquipSkillButtons(fullDetailCharacter, level, owned);
    }

    public void OnWildBattleCharacterButtonClick(int characterIndex)
    {
        if (promptWildMonster == null || promptWildMonster.data == null)
        {
            ShowMessage("\u91ce\u602a\u5df2\u6d88\u5931\u3002");
            HideAllPanels();
            return;
        }

        if (characterIndex < 0 || characterIndex >= wildPromptOwnedCharacters.Count)
        {
            return;
        }

        CharacterData owned = wildPromptOwnedCharacters[characterIndex];
        BattleManager.Instance.StartWildBattle(owned, promptWildMonster.data, promptWildMonster.level, promptWildMonster);
    }

    public void OnKillButtonClick()
    {
        BattleManager.Instance.KillEnemyAndLevelUp();
    }

    public void OnRecruitButtonClick()
    {
        BattleManager.Instance.RecruitEnemy();
    }

    public void OnCloseResultButtonClick()
    {
        BattleManager.Instance.EndBattle();
    }

    private void RefreshSkillButtons(RuntimeCharacter player, bool interactable)
    {
        if (skillButtons == null)
        {
            return;
        }

        bool hasConfiguredSkills = player.EquippedSkills != null && player.EquippedSkills.Count > 0;

        for (int i = 0; i < skillButtons.Length; i++)
        {
            Button button = skillButtons[i];
            if (button == null)
            {
                continue;
            }

            if (!hasConfiguredSkills)
            {
                button.gameObject.SetActive(i == 0);
                button.interactable = interactable && i == 0;
                SetButtonLabel(button, "\u666e\u901a\u653b\u51fb");
                continue;
            }

            bool hasSkill = i < player.EquippedSkills.Count && player.EquippedSkills[i] != null;
            button.gameObject.SetActive(hasSkill);
            button.interactable = interactable && hasSkill && player.CanUse(player.EquippedSkills[i]);

            if (hasSkill)
            {
                SkillData skill = player.EquippedSkills[i];
                SetButtonLabel(button, skill.skillName + " (" + skill.mpCost + "MP)");
            }
        }
    }

    private void SetButtonLabel(Button button, string value)
    {
        Text label = button.GetComponentInChildren<Text>();
        if (label != null)
        {
            label.text = value;
        }
    }

    private void SetText(Text text, string value)
    {
        if (text != null)
        {
            text.text = value;
        }
    }

    private void SetActive(GameObject target, bool active)
    {
        if (target != null)
        {
            target.SetActive(active);
        }
    }

    public void EquipSkill(CharacterData data, SkillData skill)
    {
        if (data == null || skill == null || !PlayerRoster.Instance.IsOwned(data))
        {
            return;
        }

        List<SkillData> equipped = PlayerRoster.Instance.GetEquippedSkills(data);
        if (equipped.Contains(skill))
        {
            equipped.Remove(skill);
        }
        else
        {
            if (equipped.Count >= 4)
            {
                ShowMessage("\u6700\u591a\u53ea\u80fd\u643a\u5e26 4 \u4e2a\u6280\u80fd\u3002");
                return;
            }

            equipped.Add(skill);
        }

        PlayerRoster.Instance.SetEquippedSkills(data, equipped);
        ShowMessage("\u6280\u80fd\u914d\u7f6e\u5df2\u66f4\u65b0\u3002");
    }

    private string BuildCharacterDetailText(CharacterData data, int level, bool owned)
    {
        string text = data.description + "\n";
        text += "\u5143\u7d20\uff1a" + GetElementName(data.element) + "\n";
        text += "\u653b\u51fb\uff1a" + data.GetAttack(level) + "  \u9632\u5fa1\uff1a" + data.GetDefense(level) + "\n";

        if (owned)
        {
            List<SkillData> equipped = PlayerRoster.Instance.GetEquippedSkills(data);
            text += "\u5df2\u643a\u5e26\u6280\u80fd\uff1a";
            if (equipped.Count == 0)
            {
                text += "\u65e0";
            }

            for (int i = 0; i < equipped.Count; i++)
            {
                text += (i == 0 ? "" : "\uff0c") + equipped[i].skillName;
            }
        }

        return text;
    }

    private string GetElementName(BattleElement element)
    {
        switch (element)
        {
            case BattleElement.Grass:
                return "\u8349";
            case BattleElement.Fire:
                return "\u706b";
            case BattleElement.Water:
                return "\u6c34";
            case BattleElement.Fighting:
                return "\u683c\u6597";
            default:
                return element.ToString();
        }
    }

    private void BindButtonEvents()
    {
        BindButton(registerButton, OnRegisterButtonClick);
        BindButton(rosterButton, OnRosterButtonClick);
        BindButton(releaseButton, OnReleaseSelectedCharacterClick);
        BindButton(detailButton, OnDetailButtonClick);
        BindButton(fullDetailCloseButton, OnFullDetailCloseButtonClick);
        BindButton(killButton, OnKillButtonClick);
        BindButton(recruitButton, OnRecruitButtonClick);
        BindButton(resultCloseButton, OnCloseResultButtonClick);

        BindButtonByName("RegisterButton", OnRegisterButtonClick);
        BindButtonByName("RosterButton", OnRosterButtonClick);
        BindButtonByName("ReleaseButton", OnReleaseSelectedCharacterClick);
        BindButtonByName("DetailButton", OnDetailButtonClick);
        BindButtonByName("FullDetailCloseButton", OnFullDetailCloseButtonClick);
        BindButtonByName("ConfirmButton", OnBattleConfirmClick);
        BindButtonByName("CancelButton", OnBattleCancelClick);
        BindButtonByName("WildBattleCancelButton", OnWildBattleCancelClick);
        BindButtonByName("KillButton", OnKillButtonClick);
        BindButtonByName("RecruitButton", OnRecruitButtonClick);
        BindButtonByName("ExitBattleButton", OnCloseResultButtonClick);

        if (skillButtons != null)
        {
            for (int i = 0; i < skillButtons.Length; i++)
            {
                int skillIndex = i;
                Button button = skillButtons[i];
                if (button == null)
                {
                    continue;
                }

                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => OnSkillButtonClick(skillIndex));
            }
        }

        if (equipSkillButtons != null)
        {
            for (int i = 0; i < equipSkillButtons.Length; i++)
            {
                int skillIndex = i;
                Button button = equipSkillButtons[i];
                if (button == null)
                {
                    continue;
                }

                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => OnEquipSkillButtonClick(skillIndex));
            }
        }

        BindEquipButtonByName("SkillEquipButton0", 0);
        BindEquipButtonByName("SkillEquipButton1", 1);
        BindEquipButtonByName("SkillEquipButton2", 2);
        BindEquipButtonByName("SkillEquipButton3", 3);
        BindEquipButtonByName("SkillEquipButton4", 4);
        BindEquipButtonByName("SkillEquipButton5", 5);
        BindEquipButtonByName("SkillEquipButton6", 6);
        BindEquipButtonByName("SkillEquipButton7", 7);
        BindWildBattleButtonByName("WildBattleCharacterButton0", 0);
        BindWildBattleButtonByName("WildBattleCharacterButton1", 1);
        BindWildBattleButtonByName("WildBattleCharacterButton2", 2);
        BindWildBattleButtonByName("WildBattleCharacterButton3", 3);

        Debug.Log("UI buttons rebound at runtime.");
    }

    private void BindButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null)
        {
            return;
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
        button.interactable = true;
    }

    private void BindButtonByName(string buttonName, UnityEngine.Events.UnityAction action)
    {
        Button[] buttons = FindObjectsOfType<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button != null && button.name == buttonName)
            {
                BindButton(button, action);
            }
        }
    }

    private void BindEquipButtonByName(string buttonName, int index)
    {
        Button[] buttons = FindObjectsOfType<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button != null && button.name == buttonName)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => OnEquipSkillButtonClick(index));
                button.interactable = true;
            }
        }
    }

    private void BindWildBattleButtonByName(string buttonName, int index)
    {
        Button[] buttons = FindObjectsOfType<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button != null && button.name == buttonName)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => OnWildBattleCharacterButtonClick(index));
                button.interactable = true;
            }
        }
    }

    private void RefreshWildBattleButtons()
    {
        if (wildBattleCharacterButtons == null)
        {
            return;
        }

        for (int i = 0; i < wildBattleCharacterButtons.Length; i++)
        {
            Button button = wildBattleCharacterButtons[i];
            if (button == null)
            {
                continue;
            }

            bool hasCharacter = i < wildPromptOwnedCharacters.Count && wildPromptOwnedCharacters[i] != null;
            button.gameObject.SetActive(hasCharacter);
            button.interactable = hasCharacter;
            if (hasCharacter)
            {
                CharacterData data = wildPromptOwnedCharacters[i];
                int level = PlayerRoster.Instance.GetLevel(data);
                SetButtonLabel(button, data.characterName + " Lv." + level + "  HP " + data.GetMaxHP(level));
            }
        }
    }

    private void RefreshEquipSkillButtons(CharacterData data, int level, bool owned)
    {
        fullDetailUnlockedSkills.Clear();
        if (data != null)
        {
            fullDetailUnlockedSkills.AddRange(data.GetUnlockedSkills(level));
        }

        List<SkillData> equipped = owned ? PlayerRoster.Instance.GetEquippedSkills(data) : new List<SkillData>();

        if (equipSkillButtons == null)
        {
            return;
        }

        for (int i = 0; i < equipSkillButtons.Length; i++)
        {
            Button button = equipSkillButtons[i];
            if (button == null)
            {
                continue;
            }

            bool hasSkill = i < fullDetailUnlockedSkills.Count && fullDetailUnlockedSkills[i] != null;
            button.gameObject.SetActive(hasSkill);
            button.interactable = owned && hasSkill;

            if (!hasSkill)
            {
                continue;
            }

            SkillData skill = fullDetailUnlockedSkills[i];
            bool isEquipped = equipped.Contains(skill);
            SetButtonLabel(button, (isEquipped ? "\u5df2\u643a\u5e26  " : "\u88c5\u5907  ") + skill.skillName + " / " + GetSkillKindName(skill.kind) + " / " + skill.mpCost + "MP");
        }
    }

    private string BuildFullDetailText(CharacterData data, int level, bool owned)
    {
        string text = data.characterName + " Lv." + level + "\n";
        text += "\u6240\u5c5e\uff1a" + (owned ? "\u5df1\u65b9\u4ed3\u5e93" : "\u672a\u62e5\u6709") + "  \u5143\u7d20\uff1a" + GetElementName(data.element) + "\n";
        text += "HP: " + data.GetMaxHP(level) + "  MP: " + data.GetMaxMP(level) + "\n";
        text += "\u653b\u51fb\uff1a" + data.GetAttack(level) + "  \u9632\u5fa1\uff1a" + data.GetDefense(level) + "\n";
        text += "\u6210\u957f\uff1aHP +" + data.hpGrowth + " / MP +" + data.mpGrowth + " / \u653b\u51fb +" + data.attackGrowth + " / \u9632\u5fa1 +" + data.defenseGrowth + "\n";
        text += owned ? "EXP: " + PlayerRoster.Instance.GetExperience(data) + "/" + PlayerRoster.Instance.GetExpToNextLevel(level) + "\n" : "\n";

        List<SkillData> equipped = owned ? PlayerRoster.Instance.GetEquippedSkills(data) : data.GetDefaultEquippedSkills(level, 4);
        text += "\n\u5df2\u643a\u5e26\u6280\u80fd\uff1a";
        if (equipped.Count == 0)
        {
            text += "\u65e0";
        }

        for (int i = 0; i < equipped.Count; i++)
        {
            text += (i == 0 ? "" : "\uff0c") + equipped[i].skillName;
        }

        text += "\n\n\u5df2\u89e3\u9501\u6280\u80fd\uff1a";
        List<SkillData> unlocked = data.GetUnlockedSkills(level);
        if (unlocked.Count == 0)
        {
            text += "\u65e0";
        }
        else
        {
            for (int i = 0; i < unlocked.Count; i++)
            {
                SkillData skill = unlocked[i];
                text += "\n- " + skill.skillName + " / " + GetSkillKindName(skill.kind) + " / " + skill.mpCost + "MP / " + skill.description;
            }
        }

        return text;
    }

    private string GetSkillKindName(SkillKind kind)
    {
        switch (kind)
        {
            case SkillKind.Attack:
                return "\u653b\u51fb";
            case SkillKind.Heal:
                return "\u6cbb\u7597";
            case SkillKind.Buff:
                return "\u5f3a\u5316";
            case SkillKind.Guard:
                return "\u9632\u5fa1";
            default:
                return kind.ToString();
        }
    }

    private void CleanCanvasRaycasts()
    {
        Canvas[] canvases = FindObjectsOfType<Canvas>(true);
        for (int i = 0; i < canvases.Length; i++)
        {
            UIRaycastCleaner cleaner = canvases[i].GetComponent<UIRaycastCleaner>();
            if (cleaner == null)
            {
                cleaner = canvases[i].gameObject.AddComponent<UIRaycastCleaner>();
            }

            cleaner.Clean();
        }
    }

    private void EnsureEventSystem()
    {
        if (EventSystem.current != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<StandaloneInputModule>();
        Debug.Log("Runtime EventSystem created for UI input.");
    }
}
