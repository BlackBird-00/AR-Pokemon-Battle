using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class ARBattleSkillLibraryBuilder
{
    private const string SkillRoot = "Assets/ScriptableObjects/Skills";

    [MenuItem("AR Battle/Generate Skill Library")]
    public static void GenerateSkillLibrary()
    {
        EnsureFolders();

        List<SkillData> water = CreateElementSkills(BattleElement.Water, "Water", 1000, new[]
        {
            SkillSpec.Attack(U("6c34 67aa"), 1, 5, 20),
            SkillSpec.Attack(U("6fc0 6d41 51fb"), 3, 8, 28),
            SkillSpec.Heal(U("51c0 6c34 6062 590d"), 5, 10, 26),
            SkillSpec.Buff(U("6f6e 6c50 84c4 52bf"), 8, 12, 8, 0),
            SkillSpec.Guard(U("6c34 5e55 9632 5fa1"), 12, 12, 0.35f, 8),
            SkillSpec.Attack(U("6d6a 6d8c 51b2 51fb"), 16, 18, 48),
            SkillSpec.Buff(U("6df1 6d77 4e13 6ce8"), 20, 18, 14, 6),
            SkillSpec.Attack(U("6d77 5578 7206 88c2"), 25, 28, 78)
        });

        List<SkillData> fire = CreateElementSkills(BattleElement.Fire, "Fire", 2000, new[]
        {
            SkillSpec.Attack(U("706b 82b1"), 1, 5, 22),
            SkillSpec.Attack(U("70c8 7130 8e22"), 3, 8, 30),
            SkillSpec.Heal(U("6696 6d41 590d 82cf"), 5, 10, 22),
            SkillSpec.Buff(U("71c3 5fc3"), 8, 12, 12, 0),
            SkillSpec.Guard(U("7130 76fe"), 12, 12, 0.25f, 10),
            SkillSpec.Attack(U("7206 71c3 51b2 950b"), 16, 18, 52),
            SkillSpec.Buff(U("8fc7 70ed"), 20, 20, 18, -4),
            SkillSpec.Attack(U("6d41 661f 706b 96e8"), 25, 30, 82)
        });

        List<SkillData> grass = CreateElementSkills(BattleElement.Grass, "Grass", 3000, new[]
        {
            SkillSpec.Attack(U("85e4 97ad"), 1, 4, 18),
            SkillSpec.Attack(U("53f6 5203"), 3, 8, 29),
            SkillSpec.Heal(U("5149 5408 4f5c 7528"), 5, 10, 30),
            SkillSpec.Buff(U("751f 957f"), 8, 12, 8, 8),
            SkillSpec.Guard(U("85e4 7532"), 12, 12, 0.3f, 12),
            SkillSpec.Attack(U("8346 68d8 7a81 523a"), 16, 18, 46),
            SkillSpec.Buff(U("68ee 6797 5e87 62a4"), 20, 18, 6, 16),
            SkillSpec.Attack(U("82cd 7fe0 98ce 66b4"), 25, 28, 76)
        });

        List<SkillData> fighting = CreateElementSkills(BattleElement.Fighting, "Fighting", 4000, new[]
        {
            SkillSpec.Attack(U("76f4 62f3"), 1, 4, 20),
            SkillSpec.Attack(U("56de 65cb 8e22"), 3, 8, 32),
            SkillSpec.Heal(U("6218 610f 56de 590d"), 5, 10, 20),
            SkillSpec.Buff(U("84c4 529b"), 8, 12, 14, 0),
            SkillSpec.Guard(U("683c 6321"), 12, 10, 0.4f, 6),
            SkillSpec.Attack(U("7834 7532 51fb"), 16, 18, 44, true),
            SkillSpec.Buff(U("6597 5fd7 7206 53d1"), 20, 18, 18, 4),
            SkillSpec.Attack(U("7ec8 7ed3 91cd 51fb"), 25, 30, 85)
        });

        AssignExistingCharacters(water, fire, grass, fighting);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Generated AR battle skill library: 32 skills and updated known characters.");
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets/ScriptableObjects");
        EnsureFolder(SkillRoot);
        EnsureFolder(SkillRoot + "/Grass");
        EnsureFolder(SkillRoot + "/Fire");
        EnsureFolder(SkillRoot + "/Water");
        EnsureFolder(SkillRoot + "/Fighting");
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string name = Path.GetFileName(path);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static List<SkillData> CreateElementSkills(BattleElement element, string folder, int idBase, SkillSpec[] specs)
    {
        List<SkillData> skills = new List<SkillData>();
        for (int i = 0; i < specs.Length; i++)
        {
            SkillSpec spec = specs[i];
            string path = SkillRoot + "/" + folder + "/" + idBase + "_" + i + ".asset";
            SkillData skill = AssetDatabase.LoadAssetAtPath<SkillData>(path);
            if (skill == null)
            {
                skill = ScriptableObject.CreateInstance<SkillData>();
                AssetDatabase.CreateAsset(skill, path);
            }

            skill.skillID = idBase + i + 1;
            skill.skillName = spec.name;
            skill.element = element;
            skill.kind = spec.kind;
            skill.mpCost = spec.mpCost;
            skill.power = spec.power;
            skill.durationTurns = spec.durationTurns;
            skill.attackBonus = spec.attackBonus;
            skill.defenseBonus = spec.defenseBonus;
            skill.damageReduction = spec.damageReduction;
            skill.ignoreDefense = spec.ignoreDefense;
            skill.description = spec.description;
            EditorUtility.SetDirty(skill);
            skills.Add(skill);
        }

        return skills;
    }

    private static void AssignExistingCharacters(List<SkillData> water, List<SkillData> fire, List<SkillData> grass, List<SkillData> fighting)
    {
        string[] guids = AssetDatabase.FindAssets("t:CharacterData");
        int[] levels = { 1, 3, 5, 8, 12, 16, 20, 25 };

        for (int i = 0; i < guids.Length; i++)
        {
            CharacterData character = AssetDatabase.LoadAssetAtPath<CharacterData>(AssetDatabase.GUIDToAssetPath(guids[i]));
            if (character == null)
            {
                continue;
            }

            string assetName = character.name.ToLower();
            string displayName = character.characterName == null ? string.Empty : character.characterName;
            bool isWater = assetName.Contains("shui") || displayName.Contains(U("6c34"));
            bool isDinosaur = assetName.Contains("kong") || assetName.Contains("dino") || displayName.Contains(U("6050 9f99"));
            bool isGrass = assetName.Contains("cao") || assetName.Contains("grass") || displayName.Contains(U("8349"));

            List<SkillData> chosen = fighting;
            character.element = BattleElement.Fighting;
            if (isWater)
            {
                chosen = water;
                character.element = BattleElement.Water;
                character.hpGrowth = 12;
                character.mpGrowth = 5;
                character.attackGrowth = 3;
                character.defenseGrowth = 2;
            }
            else if (isDinosaur)
            {
                chosen = fire;
                character.element = BattleElement.Fire;
                character.hpGrowth = 20;
                character.mpGrowth = 6;
                character.attackGrowth = 5;
                character.defenseGrowth = 4;
                if (string.IsNullOrEmpty(character.description))
                {
                    character.description = U("9ad8 6210 957f 7684 706b 7cfb 6050 9f99 ff0c 62e5 6709 5f3a 653b 51fb 548c 9ad8 751f 5b58 80fd 529b 3002");
                }
            }
            else if (isGrass)
            {
                chosen = grass;
                character.element = BattleElement.Grass;
                character.hpGrowth = 14;
                character.mpGrowth = 5;
                character.attackGrowth = 3;
                character.defenseGrowth = 3;
            }
            else
            {
                character.hpGrowth = 14;
                character.mpGrowth = 4;
                character.attackGrowth = 4;
                character.defenseGrowth = 2;
            }

            character.defaultTag = CharacterTag.Enemy;
            character.defaultEquippedSkills = chosen.GetRange(0, Mathf.Min(4, chosen.Count));
            character.skillUnlocks.Clear();
            for (int j = 0; j < chosen.Count; j++)
            {
                character.skillUnlocks.Add(new SkillUnlock { level = levels[j], skill = chosen[j] });
            }

            EditorUtility.SetDirty(character);
        }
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

    private struct SkillSpec
    {
        public string name;
        public SkillKind kind;
        public int mpCost;
        public int power;
        public int durationTurns;
        public int attackBonus;
        public int defenseBonus;
        public float damageReduction;
        public bool ignoreDefense;
        public string description;

        public static SkillSpec Attack(string name, int level, int mp, int power, bool ignoreDefense = false)
        {
            return new SkillSpec { name = name, kind = SkillKind.Attack, mpCost = mp, power = power, ignoreDefense = ignoreDefense, description = "Lv." + level + " Attack" };
        }

        public static SkillSpec Heal(string name, int level, int mp, int power)
        {
            return new SkillSpec { name = name, kind = SkillKind.Heal, mpCost = mp, power = power, description = "Lv." + level + " Heal" };
        }

        public static SkillSpec Buff(string name, int level, int mp, int attackBonus, int defenseBonus)
        {
            return new SkillSpec { name = name, kind = SkillKind.Buff, mpCost = mp, durationTurns = 3, attackBonus = attackBonus, defenseBonus = defenseBonus, description = "Lv." + level + " Buff" };
        }

        public static SkillSpec Guard(string name, int level, int mp, float reduction, int defenseBonus)
        {
            return new SkillSpec { name = name, kind = SkillKind.Guard, mpCost = mp, durationTurns = 2, damageReduction = reduction, defenseBonus = defenseBonus, description = "Lv." + level + " Guard" };
        }
    }
}
