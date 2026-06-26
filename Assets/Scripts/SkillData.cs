using UnityEngine;

public enum BattleElement
{
    Grass,
    Fire,
    Water,
    Fighting
}

public enum SkillTarget
{
    Enemy,
    Self
}

public enum SkillKind
{
    Attack,
    Heal,
    Buff,
    Guard
}

[CreateAssetMenu(fileName = "NewSkill", menuName = "AR Battle/Skill")]
public class SkillData : ScriptableObject
{
    public int skillID;
    public string skillName = "Attack";
    public BattleElement element = BattleElement.Fighting;
    public SkillKind kind = SkillKind.Attack;
    public SkillTarget target = SkillTarget.Enemy;
    public int mpCost = 0;
    public int power = 20;
    public int durationTurns = 0;
    public int attackBonus = 0;
    public int defenseBonus = 0;
    [Range(0f, 0.9f)]
    public float damageReduction = 0f;
    public bool heals;
    public bool ignoreDefense;

    [TextArea]
    public string description;

    private void OnValidate()
    {
        heals = kind == SkillKind.Heal;
        target = kind == SkillKind.Attack ? SkillTarget.Enemy : SkillTarget.Self;
    }
}
