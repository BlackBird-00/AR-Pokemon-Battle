using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BattleTurn
{
    Player,
    Enemy,
    Finished
}

public enum BattleSource
{
    Card,
    Wild
}

public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance { get; private set; }

    [Header("Locked Battle Slots")]
    public Transform playerBattleSlot;
    public Transform enemyBattleSlot;
    public float enemyThinkSeconds = 0.8f;

    [Header("Enemy AI Weights")]
    public int enemyAttackWeight = 70;
    public int enemyHealWeight = 8;
    public int enemyLowHpHealWeight = 45;
    public int enemyBuffWeight = 14;
    public int enemyGuardWeight = 10;

    private CardController playerCard;
    private CardController enemyCard;
    private GameObject wildPlayerModel;
    private GameObject wildEnemyModel;
    private WildMonsterController currentWildMonster;
    private RuntimeCharacter player;
    private RuntimeCharacter enemy;
    private CharacterData playerData;
    private CharacterData enemyData;
    private BattleTurn currentTurn;
    private BattleSource battleSource;
    private bool battleSessionActive;
    private bool canRecruitEnemy;
    private bool experienceAwarded;

    public bool IsBattleActive
    {
        get { return battleSessionActive; }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Update()
    {
        if (!battleSessionActive)
        {
            return;
        }

        ApplySpawnedBattleModelTransform(wildPlayerModel, playerData, true);
        ApplySpawnedBattleModelTransform(wildEnemyModel, enemyData, false);
    }

    public void StartBattle(CardController ownCard, CardController otherCard)
    {
        if (ownCard == null || otherCard == null || ownCard.data == null || otherCard.data == null)
        {
            Debug.LogWarning("StartBattle failed: missing card or character data.");
            return;
        }

        playerCard = ownCard;
        enemyCard = otherCard;
        playerData = ownCard.data;
        enemyData = otherCard.data;
        player = playerCard.CreateRuntimeCharacter();
        enemy = enemyCard.CreateRuntimeCharacter();
        battleSource = BattleSource.Card;
        canRecruitEnemy = true;
        experienceAwarded = false;
        BeginBattle();

        bool playerLocked = playerCard.LockModelForBattle(playerBattleSlot, true);
        bool enemyLocked = enemyCard.LockModelForBattle(enemyBattleSlot, false);
        if (!playerLocked || !enemyLocked)
        {
            UIManager.Instance.ShowMessage("\u6218\u6597\u6a21\u578b\u9501\u5b9a\u5931\u8d25\uff0c\u8bf7\u68c0\u67e5 Battle Slot \u548c\u89d2\u8272\u6a21\u578b\u914d\u7f6e\u3002");
        }

        UIManager.Instance.ShowBattlePanel(player, enemy, currentTurn);
    }

    public void StartWildBattle(CharacterData ownedCharacter, CharacterData wildCharacter, int wildLevel, WildMonsterController wildMonster)
    {
        if (ownedCharacter == null || wildCharacter == null)
        {
            UIManager.Instance.ShowMessage("\u91ce\u602a\u6218\u6597\u542f\u52a8\u5931\u8d25\uff1a\u7f3a\u5c11\u89d2\u8272\u6570\u636e\u3002");
            return;
        }

        currentWildMonster = wildMonster;
        playerData = ownedCharacter;
        enemyData = wildCharacter;
        player = new RuntimeCharacter(ownedCharacter, PlayerRoster.Instance.GetLevel(ownedCharacter), PlayerRoster.Instance.GetEquippedSkills(ownedCharacter));
        enemy = new RuntimeCharacter(wildCharacter, wildLevel, wildCharacter.GetDefaultEquippedSkills(wildLevel, 4));
        battleSource = BattleSource.Wild;
        canRecruitEnemy = false;
        experienceAwarded = false;
        BeginBattle();

        SpawnBattleModel(ownedCharacter, playerBattleSlot, ref wildPlayerModel, true, true);
        SpawnBattleModel(wildCharacter, enemyBattleSlot, ref wildEnemyModel, true, false);
        UIManager.Instance.ShowBattlePanel(player, enemy, currentTurn);
    }

    public void PlayerUseSkill(int skillIndex)
    {
        if (currentTurn != BattleTurn.Player || player == null || enemy == null)
        {
            return;
        }

        SkillData skill = GetSkillByIndex(player, skillIndex);
        if (skill == null)
        {
            int basicDamage = player.UseBasicAttack(enemy);
            UIManager.Instance.ShowBattleLog(player.DisplayName + " \u4f7f\u7528\u666e\u901a\u653b\u51fb\uff0c\u9020\u6210 " + basicDamage + " \u70b9\u4f24\u5bb3\u3002");
            player.TickTurnEnd();
            AdvanceAfterPlayerAction();
            return;
        }

        if (!player.CanUse(skill))
        {
            UIManager.Instance.ShowBattleLog("MP \u4e0d\u8db3\uff0c\u65e0\u6cd5\u4f7f\u7528 " + skill.skillName + "\u3002");
            return;
        }

        SkillResult result = player.UseSkill(skill, enemy);
        UIManager.Instance.ShowBattleLog(BuildSkillLog(player.DisplayName, result));
        player.TickTurnEnd();
        AdvanceAfterPlayerAction();
    }

    public void RecruitEnemy()
    {
        AwardExperienceAndLog();

        if (canRecruitEnemy && enemyData != null)
        {
            PlayerRoster.Instance.AddOwnedCharacter(enemyData);
            UIManager.Instance.ShowMessage(enemyData.characterName + " \u5df2\u52a0\u5165\u4ed3\u5e93\u3002");
        }

        EndBattle();
    }

    public void KillEnemyAndLevelUp()
    {
        AwardExperienceAndLog();
        EndBattle();
    }

    public void EndBattle()
    {
        currentTurn = BattleTurn.Finished;
        battleSessionActive = false;
        WildMonsterSpawner.SetAllWildMonstersVisible(true);

        if (enemy != null && !enemy.IsAlive)
        {
            AwardExperienceAndLog();
        }

        if (playerCard != null)
        {
            playerCard.ReleaseModelFromBattle();
        }

        if (enemyCard != null)
        {
            enemyCard.ReleaseModelFromBattle();
        }

        ClearWildBattleModels();

        if (currentWildMonster != null)
        {
            currentWildMonster.RemoveFromWorld();
        }

        playerCard = null;
        enemyCard = null;
        currentWildMonster = null;
        player = null;
        enemy = null;
        playerData = null;
        enemyData = null;

        UIManager.Instance.HideAllPanels();
        GameManager.Instance.RefreshGameState();
    }

    private void BeginBattle()
    {
        currentTurn = BattleTurn.Player;
        battleSessionActive = true;
        WildMonsterSpawner.SetAllWildMonstersVisible(false);
    }

    private IEnumerator EnemyTurnRoutine()
    {
        yield return new WaitForSeconds(enemyThinkSeconds);

        if (currentTurn != BattleTurn.Enemy || enemy == null || player == null)
        {
            yield break;
        }

        SkillData skill = PickEnemySkill();
        if (skill == null)
        {
            int basicDamage = enemy.UseBasicAttack(player);
            UIManager.Instance.ShowBattleLog(enemy.DisplayName + " \u4f7f\u7528\u666e\u901a\u653b\u51fb\uff0c\u9020\u6210 " + basicDamage + " \u70b9\u4f24\u5bb3\u3002");
        }
        else
        {
            SkillResult result = enemy.UseSkill(skill, player);
            UIManager.Instance.ShowBattleLog(BuildSkillLog(enemy.DisplayName, result));
        }

        enemy.TickTurnEnd();

        if (!player.IsAlive)
        {
            FinishBattle(false);
            yield break;
        }

        currentTurn = BattleTurn.Player;
        UIManager.Instance.RefreshBattlePanel(player, enemy, currentTurn);
    }

    private void AdvanceAfterPlayerAction()
    {
        UIManager.Instance.RefreshBattlePanel(player, enemy, currentTurn);

        if (!enemy.IsAlive)
        {
            FinishBattle(true);
            return;
        }

        currentTurn = BattleTurn.Enemy;
        UIManager.Instance.RefreshBattlePanel(player, enemy, currentTurn);
        StartCoroutine(EnemyTurnRoutine());
    }

    private SkillData PickEnemySkill()
    {
        if (enemy.EquippedSkills == null || enemy.EquippedSkills.Count == 0)
        {
            return null;
        }

        List<SkillData> candidates = new List<SkillData>();
        List<int> weights = new List<int>();
        int totalWeight = 0;

        for (int i = 0; i < enemy.EquippedSkills.Count; i++)
        {
            SkillData skill = enemy.EquippedSkills[i];
            if (enemy.CanUse(skill))
            {
                int weight = GetEnemySkillWeight(skill);
                if (weight > 0)
                {
                    candidates.Add(skill);
                    weights.Add(weight);
                    totalWeight += weight;
                }
            }
        }

        if (candidates.Count == 0 || totalWeight <= 0)
        {
            return null;
        }

        int roll = Random.Range(0, totalWeight);
        for (int i = 0; i < candidates.Count; i++)
        {
            roll -= weights[i];
            if (roll < 0)
            {
                return candidates[i];
            }
        }

        return candidates[candidates.Count - 1];
    }

    private int GetEnemySkillWeight(SkillData skill)
    {
        if (skill == null)
        {
            return 0;
        }

        switch (skill.kind)
        {
            case SkillKind.Attack:
                return enemyAttackWeight;
            case SkillKind.Heal:
                if (enemy.HpRate >= 0.88f)
                {
                    return 0;
                }

                return enemy.HpRate <= 0.35f ? enemyLowHpHealWeight : enemyHealWeight;
            case SkillKind.Buff:
                return enemyBuffWeight;
            case SkillKind.Guard:
                return player != null && player.HpRate > 0.25f ? enemyGuardWeight : Mathf.Max(1, enemyGuardWeight / 2);
            default:
                return 1;
        }
    }

    private SkillData GetSkillByIndex(RuntimeCharacter character, int index)
    {
        if (character.EquippedSkills == null || index < 0 || index >= character.EquippedSkills.Count)
        {
            return null;
        }

        return character.EquippedSkills[index];
    }

    private void FinishBattle(bool playerWon)
    {
        currentTurn = BattleTurn.Finished;
        UIManager.Instance.RefreshBattlePanel(player, enemy, currentTurn);

        if (playerWon)
        {
            int exp = CalculateExperienceReward();
            UIManager.Instance.ShowBattleLog("\u6218\u6597\u80dc\u5229\uff0c\u53ef\u83b7\u5f97 " + exp + " EXP\u3002");
            string result = canRecruitEnemy
                ? "\u80dc\u5229\uff01\u53ef\u4ee5\u6536\u670d\u5bf9\u65b9\uff0c\u6216\u51fb\u6740\u5e76\u83b7\u5f97\u7ecf\u9a8c\u3002"
                : "\u80dc\u5229\uff01\u91ce\u602a\u4e0d\u53ef\u6536\u670d\uff0c\u9000\u51fa\u540e\u83b7\u5f97\u7ecf\u9a8c\u3002";
            UIManager.Instance.ShowResultPanel(result, canRecruitEnemy);
        }
        else
        {
            UIManager.Instance.ShowBattleLog("\u6218\u6597\u5931\u8d25\u3002");
            UIManager.Instance.ShowResultPanel("\u5931\u8d25\u4e86\u3002\u8bf7\u8c03\u6574\u6280\u80fd\u6216\u5347\u7ea7\u540e\u518d\u8bd5\u3002", false);
        }
    }

    private void AwardExperienceAndLog()
    {
        if (playerData == null || enemy == null)
        {
            return;
        }

        if (experienceAwarded)
        {
            return;
        }

        experienceAwarded = true;

        int exp = CalculateExperienceReward();
        int gainedLevels = PlayerRoster.Instance.AddExperience(playerData, exp);
        if (gainedLevels > 0)
        {
            UIManager.Instance.ShowMessage(playerData.characterName + " \u83b7\u5f97 " + exp + " EXP\uff0c\u5347\u7ea7 " + gainedLevels + " \u6b21\uff01");
        }
        else
        {
            UIManager.Instance.ShowMessage(playerData.characterName + " \u83b7\u5f97 " + exp + " EXP\u3002");
        }
    }

    private int CalculateExperienceReward()
    {
        if (player == null || enemy == null)
        {
            return 0;
        }

        return 20 + enemy.Level * 12 + Mathf.Max(0, enemy.Level - player.Level) * 8;
    }

    private string BuildSkillLog(string casterName, SkillResult result)
    {
        if (result.failed || result.skill == null)
        {
            return casterName + " \u884c\u52a8\u5931\u8d25\u3002";
        }

        if (result.kind == SkillKind.Heal)
        {
            return casterName + " \u4f7f\u7528 " + result.skill.skillName + "\uff0c\u6062\u590d " + result.amount + " \u70b9 HP\u3002";
        }

        if (result.kind == SkillKind.Buff)
        {
            return casterName + " \u4f7f\u7528 " + result.skill.skillName + "\uff0c\u63d0\u5347\u80fd\u529b " + result.skill.durationTurns + " \u56de\u5408\u3002";
        }

        if (result.kind == SkillKind.Guard)
        {
            return casterName + " \u4f7f\u7528 " + result.skill.skillName + "\uff0c\u8fdb\u5165\u9632\u5fa1\u6001\u52bf\u3002";
        }

        string targetName = result.target != null ? result.target.DisplayName : "\u76ee\u6807";
        return casterName + " \u4f7f\u7528 " + result.skill.skillName + "\uff0c\u5bf9 " + targetName + " \u9020\u6210 " + result.amount + " \u70b9\u4f24\u5bb3\u3002";
    }

    private void SpawnBattleModel(CharacterData data, Transform slot, ref GameObject holder, bool replaceExisting, bool asPlayer)
    {
        if (replaceExisting && holder != null)
        {
            Destroy(holder);
            holder = null;
        }

        if (data == null || data.modelPrefab == null || slot == null)
        {
            return;
        }

        GameObject model = Instantiate(data.modelPrefab, slot);
        model.transform.localPosition = data.GetBattleLocalPosition(asPlayer);
        model.transform.localRotation = Quaternion.Euler(data.GetBattleLocalEulerAngles(asPlayer));
        model.transform.localScale = data.GetBattleLocalScale(asPlayer);
        Debug.Log("Wild battle model spawned: " + data.characterName + " -> " + slot.name + ", role=" + (asPlayer ? "Player" : "Enemy") + ", localPosition=" + model.transform.localPosition + ", localRotation=" + model.transform.localRotation.eulerAngles + ", localScale=" + model.transform.localScale + ", slotWorldPosition=" + slot.position);

        if (replaceExisting)
        {
            holder = model;
        }
    }

    private void ClearWildBattleModels()
    {
        if (wildEnemyModel != null)
        {
            Destroy(wildEnemyModel);
            wildEnemyModel = null;
        }

        if (wildPlayerModel != null)
        {
            Destroy(wildPlayerModel);
            wildPlayerModel = null;
        }
    }

    private void ApplySpawnedBattleModelTransform(GameObject model, CharacterData data, bool asPlayer)
    {
        if (model == null || data == null)
        {
            return;
        }

        model.transform.localPosition = data.GetBattleLocalPosition(asPlayer);
        model.transform.localRotation = Quaternion.Euler(data.GetBattleLocalEulerAngles(asPlayer));
        model.transform.localScale = data.GetBattleLocalScale(asPlayer);
    }
}
