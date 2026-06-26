using UnityEngine;

public class WildMonsterController : MonoBehaviour
{
    public CharacterData data;
    public int level = 1;
    public float lifeSeconds = 60f;

    private WildMonsterSpawner spawner;
    private float lifeTimer;

    public void Initialize(WildMonsterSpawner owner, CharacterData character, int monsterLevel, float lifetime)
    {
        spawner = owner;
        data = character;
        level = monsterLevel;
        lifeSeconds = lifetime;
        lifeTimer = 0f;
    }

    private void Update()
    {
        lifeTimer += Time.deltaTime;
        if (lifeTimer >= lifeSeconds)
        {
            RemoveFromWorld();
        }
    }

    private void OnMouseDown()
    {
        TryStartBattle();
    }

    public void TryStartBattle()
    {
        if (UIManager.Instance == null)
        {
            return;
        }

        UIManager.Instance.ShowWildBattlePrompt(this);
    }

    public void RemoveFromWorld()
    {
        if (spawner != null)
        {
            spawner.NotifyWildMonsterRemoved(this);
        }

        Destroy(gameObject);
    }
}
