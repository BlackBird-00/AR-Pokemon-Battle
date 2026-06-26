using System.Collections.Generic;
using UnityEngine;

public class PlayerRoster : MonoBehaviour
{
    public static PlayerRoster Instance { get; private set; }

    private const string OwnedPrefix = "OwnedCharacter_";
    private const string LevelPrefix = "CharacterLevel_";
    private const string ExpPrefix = "CharacterExp_";
    private const string EquippedPrefix = "CharacterEquippedSkills_";
    private const string OwnedIdsKey = "OwnedCharacterIds";

    private readonly HashSet<int> ownedCharacterIds = new HashSet<int>();
    private readonly Dictionary<int, CharacterData> knownCharacters = new Dictionary<int, CharacterData>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        LoadOwnedIds();
    }

    public bool HasAnyOwnedCharacter()
    {
        LoadOwnedIds();
        return ownedCharacterIds.Count > 0;
    }

    public bool IsOwned(CharacterData data)
    {
        if (data == null)
        {
            return false;
        }

        RegisterKnownCharacter(data);
        LoadOwnedIds();

        if (ownedCharacterIds.Contains(data.characterID))
        {
            return true;
        }

        bool saved = PlayerPrefs.GetInt(GetOwnedKey(data.characterID), 0) == 1;
        if (saved)
        {
            ownedCharacterIds.Add(data.characterID);
            SaveOwnedIds();
        }

        return saved;
    }

    public bool CanBindStarter(CharacterData data)
    {
        RegisterKnownCharacter(data);
        return data != null && !HasAnyOwnedCharacter();
    }

    public void AddOwnedCharacter(CharacterData data)
    {
        if (data == null)
        {
            return;
        }

        RegisterKnownCharacter(data);
        ownedCharacterIds.Add(data.characterID);
        PlayerPrefs.SetInt(GetOwnedKey(data.characterID), 1);

        if (!PlayerPrefs.HasKey(GetLevelKey(data.characterID)))
        {
            PlayerPrefs.SetInt(GetLevelKey(data.characterID), data.startLevel);
        }

        SaveOwnedIds();
        PlayerPrefs.Save();
    }

    public void ReleaseCharacter(CharacterData data)
    {
        if (data == null)
        {
            return;
        }

        ownedCharacterIds.Remove(data.characterID);
        PlayerPrefs.DeleteKey(GetOwnedKey(data.characterID));
        PlayerPrefs.DeleteKey(GetLevelKey(data.characterID));
        PlayerPrefs.DeleteKey(GetExpKey(data.characterID));
        PlayerPrefs.DeleteKey(GetEquippedKey(data.characterID));
        SaveOwnedIds();
        PlayerPrefs.Save();
    }

    public int AddExperience(CharacterData data, int amount)
    {
        if (data == null || amount <= 0)
        {
            return 0;
        }

        AddOwnedCharacter(data);

        int level = GetLevel(data);
        int exp = GetExperience(data) + amount;
        int gainedLevels = 0;

        while (level < data.maxLevel && exp >= GetExpToNextLevel(level))
        {
            exp -= GetExpToNextLevel(level);
            level++;
            gainedLevels++;
        }

        PlayerPrefs.SetInt(GetLevelKey(data.characterID), level);
        PlayerPrefs.SetInt(GetExpKey(data.characterID), exp);
        PlayerPrefs.Save();
        return gainedLevels;
    }

    public int GetLevel(CharacterData data)
    {
        if (data == null)
        {
            return 1;
        }

        return PlayerPrefs.GetInt(GetLevelKey(data.characterID), data.startLevel);
    }

    public int GetExperience(CharacterData data)
    {
        return data == null ? 0 : PlayerPrefs.GetInt(GetExpKey(data.characterID), 0);
    }

    public int GetExpToNextLevel(int level)
    {
        return 100 + Mathf.Max(1, level) * 35;
    }

    public int GetHighestOwnedLevel()
    {
        LoadOwnedIds();
        int highest = 1;
        foreach (int id in ownedCharacterIds)
        {
            CharacterData data;
            if (knownCharacters.TryGetValue(id, out data) && data != null)
            {
                highest = Mathf.Max(highest, GetLevel(data));
            }
        }

        return highest;
    }

    public List<int> GetOwnedCharacterIds()
    {
        LoadOwnedIds();
        return new List<int>(ownedCharacterIds);
    }

    public List<CharacterData> GetKnownOwnedCharacters()
    {
        LoadOwnedIds();
        List<CharacterData> result = new List<CharacterData>();
        foreach (int id in ownedCharacterIds)
        {
            CharacterData data;
            if (knownCharacters.TryGetValue(id, out data) && data != null)
            {
                result.Add(data);
            }
        }

        return result;
    }

    public CharacterData GetFirstKnownOwnedCharacter()
    {
        List<CharacterData> owned = GetKnownOwnedCharacters();
        return owned.Count > 0 ? owned[0] : null;
    }

    public void SetEquippedSkills(CharacterData data, List<SkillData> skills)
    {
        if (data == null || skills == null)
        {
            return;
        }

        List<string> ids = new List<string>();
        for (int i = 0; i < skills.Count && ids.Count < 4; i++)
        {
            if (skills[i] != null)
            {
                ids.Add(skills[i].skillID.ToString());
            }
        }

        PlayerPrefs.SetString(GetEquippedKey(data.characterID), string.Join(",", ids));
        PlayerPrefs.Save();
    }

    public List<SkillData> GetEquippedSkills(CharacterData data)
    {
        RegisterKnownCharacter(data);
        if (data == null)
        {
            return new List<SkillData>();
        }

        int level = GetLevel(data);
        List<SkillData> unlocked = data.GetUnlockedSkills(level);
        Dictionary<int, SkillData> byId = new Dictionary<int, SkillData>();
        for (int i = 0; i < unlocked.Count; i++)
        {
            if (unlocked[i] != null)
            {
                byId[unlocked[i].skillID] = unlocked[i];
            }
        }

        List<SkillData> equipped = new List<SkillData>();
        string csv = PlayerPrefs.GetString(GetEquippedKey(data.characterID), string.Empty);
        if (!string.IsNullOrEmpty(csv))
        {
            string[] parts = csv.Split(',');
            for (int i = 0; i < parts.Length && equipped.Count < 4; i++)
            {
                int id;
                SkillData skill;
                if (int.TryParse(parts[i], out id) && byId.TryGetValue(id, out skill) && !equipped.Contains(skill))
                {
                    equipped.Add(skill);
                }
            }
        }

        if (equipped.Count == 0)
        {
            equipped = data.GetDefaultEquippedSkills(level, 4);
        }

        return equipped;
    }

    public string BuildRosterText(CharacterData visibleCharacter)
    {
        RegisterKnownCharacter(visibleCharacter);
        LoadOwnedIds();

        if (ownedCharacterIds.Count == 0)
        {
            return "\u4ed3\u5e93\u4e3a\u7a7a\n\n\u626b\u63cf\u7b2c\u4e00\u5f20\u89d2\u8272\u5361\u540e\uff0c\u53ef\u4ee5\u5c06\u5b83\u7ed1\u5b9a\u4e3a\u521d\u59cb\u5df1\u65b9\u89d2\u8272\u3002";
        }

        string text = "\u5df2\u62e5\u6709\u89d2\u8272\n\n";
        foreach (int id in ownedCharacterIds)
        {
            CharacterData data;
            string label = knownCharacters.TryGetValue(id, out data) && data != null
                ? data.characterName + " Lv." + GetLevel(data) + " EXP " + GetExperience(data) + "/" + GetExpToNextLevel(GetLevel(data))
                : "\u89d2\u8272 ID " + id;
            text += "- " + label + "\n";
        }

        text += "\n\u53ef\u5728\u8be6\u7ec6\u9875\u66f4\u6362\u6280\u80fd\u6216\u653e\u751f\u89d2\u8272\u3002";
        return text;
    }

    public void RegisterKnownCharacter(CharacterData data)
    {
        if (data == null)
        {
            return;
        }

        knownCharacters[data.characterID] = data;
    }

    private void LoadOwnedIds()
    {
        string csv = PlayerPrefs.GetString(OwnedIdsKey, string.Empty);
        if (string.IsNullOrEmpty(csv))
        {
            return;
        }

        string[] parts = csv.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            int id;
            if (int.TryParse(parts[i], out id))
            {
                ownedCharacterIds.Add(id);
            }
        }
    }

    private void SaveOwnedIds()
    {
        List<int> ids = new List<int>(ownedCharacterIds);
        ids.Sort();
        PlayerPrefs.SetString(OwnedIdsKey, string.Join(",", ids));
    }

    private string GetOwnedKey(int characterId)
    {
        return OwnedPrefix + characterId;
    }

    private string GetLevelKey(int characterId)
    {
        return LevelPrefix + characterId;
    }

    private string GetExpKey(int characterId)
    {
        return ExpPrefix + characterId;
    }

    private string GetEquippedKey(int characterId)
    {
        return EquippedPrefix + characterId;
    }
}
