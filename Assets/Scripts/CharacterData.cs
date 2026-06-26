using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public enum CharacterTag
{
    Player,
    Enemy,
    Wild
}

[System.Serializable]
public class SkillUnlock
{
    public int level = 1;
    public SkillData skill;
}

[CreateAssetMenu(fileName = "NewCharacter", menuName = "AR Battle/Character")]
public class CharacterData : ScriptableObject
{
    [Header("Identity")]
    public int characterID;
    [FormerlySerializedAs("charName")]
    public string characterName;
    public CharacterTag defaultTag = CharacterTag.Enemy;
    public BattleElement element = BattleElement.Fighting;
    public GameObject modelPrefab;

    [Header("Growth")]
    public int startLevel = 1;
    public int maxLevel = 50;
    [FormerlySerializedAs("maxHP")]
    public int baseMaxHP = 100;
    [FormerlySerializedAs("maxMP")]
    public int baseMaxMP = 40;
    public int attack = 18;
    public int defense = 6;
    public int hpGrowth = 12;
    public int mpGrowth = 4;
    public int attackGrowth = 3;
    public int defenseGrowth = 2;

    [Header("Card Model Offset")]
    public Vector3 cardModelLocalPosition = Vector3.zero;
    public Vector3 cardModelLocalEulerAngles = Vector3.zero;
    public Vector3 cardModelLocalScale = Vector3.one;

    [Header("Battle Slot Offsets")]
    public Vector3 playerBattleLocalPosition = Vector3.zero;
    public Vector3 playerBattleLocalEulerAngles = Vector3.zero;
    public Vector3 playerBattleLocalScale = Vector3.one;
    public Vector3 enemyBattleLocalPosition = Vector3.zero;
    public Vector3 enemyBattleLocalEulerAngles = Vector3.zero;
    public Vector3 enemyBattleLocalScale = Vector3.one;

    [Header("Skills")]
    [FormerlySerializedAs("skills")]
    public List<SkillData> defaultEquippedSkills = new List<SkillData>();
    public List<SkillUnlock> skillUnlocks = new List<SkillUnlock>();

    [TextArea]
    public string description;

    public int GetMaxHP(int level)
    {
        return baseMaxHP + Mathf.Max(0, level - 1) * hpGrowth;
    }

    public int GetMaxMP(int level)
    {
        return baseMaxMP + Mathf.Max(0, level - 1) * mpGrowth;
    }

    public int GetAttack(int level)
    {
        return attack + Mathf.Max(0, level - 1) * attackGrowth;
    }

    public int GetDefense(int level)
    {
        return defense + Mathf.Max(0, level - 1) * defenseGrowth;
    }

    public Vector3 GetCardModelLocalPosition()
    {
        return cardModelLocalPosition;
    }

    public Vector3 GetCardModelLocalEulerAngles()
    {
        return cardModelLocalEulerAngles;
    }

    public Vector3 GetCardModelLocalScale()
    {
        return cardModelLocalScale;
    }

    public Vector3 GetBattleLocalPosition(bool asPlayer)
    {
        return asPlayer ? playerBattleLocalPosition : enemyBattleLocalPosition;
    }

    public Vector3 GetBattleLocalEulerAngles(bool asPlayer)
    {
        return asPlayer ? playerBattleLocalEulerAngles : enemyBattleLocalEulerAngles;
    }

    public Vector3 GetBattleLocalScale(bool asPlayer)
    {
        return asPlayer ? playerBattleLocalScale : enemyBattleLocalScale;
    }

    public List<SkillData> GetUnlockedSkills(int level)
    {
        List<SkillData> unlocked = new List<SkillData>();

        for (int i = 0; i < skillUnlocks.Count; i++)
        {
            SkillUnlock unlock = skillUnlocks[i];
            if (unlock != null && unlock.skill != null && level >= unlock.level && !unlocked.Contains(unlock.skill))
            {
                unlocked.Add(unlock.skill);
            }
        }

        for (int i = 0; i < defaultEquippedSkills.Count; i++)
        {
            SkillData skill = defaultEquippedSkills[i];
            if (skill != null && !unlocked.Contains(skill))
            {
                unlocked.Add(skill);
            }
        }

        return unlocked;
    }

    public List<SkillData> GetDefaultEquippedSkills(int level, int maxCount)
    {
        List<SkillData> equipped = new List<SkillData>();

        for (int i = 0; i < defaultEquippedSkills.Count && equipped.Count < maxCount; i++)
        {
            SkillData skill = defaultEquippedSkills[i];
            if (skill != null && !equipped.Contains(skill))
            {
                equipped.Add(skill);
            }
        }

        List<SkillData> unlocked = GetUnlockedSkills(level);
        for (int i = 0; i < unlocked.Count && equipped.Count < maxCount; i++)
        {
            SkillData skill = unlocked[i];
            if (skill != null && !equipped.Contains(skill))
            {
                equipped.Add(skill);
            }
        }

        return equipped;
    }
}
