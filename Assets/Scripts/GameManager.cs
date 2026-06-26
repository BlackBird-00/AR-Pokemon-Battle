using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public readonly List<CardController> activeCards = new List<CardController>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public void RegisterCard(CardController card)
    {
        if (card == null || activeCards.Contains(card))
        {
            return;
        }

        activeCards.Add(card);
        Debug.Log("AR card registered: " + GetCardName(card) + ". Active cards: " + activeCards.Count);
        RefreshGameState();
    }

    public void UnregisterCard(CardController card)
    {
        if (card == null || !activeCards.Contains(card))
        {
            return;
        }

        activeCards.Remove(card);
        Debug.Log("AR card unregistered: " + GetCardName(card) + ". Active cards: " + activeCards.Count);
        RefreshGameState();
    }

    public void RefreshGameState()
    {
        if (BattleManager.Instance != null && BattleManager.Instance.IsBattleActive)
        {
            return;
        }

        if (activeCards.Count == 0)
        {
            UIManager.Instance.HideAllPanels();
            return;
        }

        if (activeCards.Count == 1)
        {
            CardController card = activeCards[0];
            UIManager.Instance.ShowDetailPanel(card, PlayerRoster.Instance.IsOwned(card.data));
            return;
        }

        CardController playerCard;
        CardController enemyCard;
        if (TryFindBattlePair(out playerCard, out enemyCard))
        {
            UIManager.Instance.ShowBattlePrompt(playerCard, enemyCard);
        }
        else
        {
            UIManager.Instance.ShowMessage("\u9700\u8981\u540c\u65f6\u51fa\u73b0 1 \u5f20\u5df1\u65b9\u5361\u548c 1 \u5f20\u672a\u62e5\u6709\u5361\u624d\u80fd\u5bf9\u6218\u3002");
        }
    }

    public bool TryFindBattlePair(out CardController playerCard, out CardController enemyCard)
    {
        playerCard = null;
        enemyCard = null;

        int ownedCount = 0;
        for (int i = 0; i < activeCards.Count; i++)
        {
            CardController card = activeCards[i];
            if (card != null && PlayerRoster.Instance.IsOwned(card.data))
            {
                ownedCount++;
                playerCard = card;
            }
        }

        if (ownedCount != 1 || playerCard == null)
        {
            return false;
        }

        for (int i = 0; i < activeCards.Count; i++)
        {
            CardController card = activeCards[i];
            if (card != null && card != playerCard && !PlayerRoster.Instance.IsOwned(card.data))
            {
                enemyCard = card;
                return true;
            }
        }

        return false;
    }

    private string GetCardName(CardController card)
    {
        if (card == null || card.data == null)
        {
            return "Unknown";
        }

        return card.data.characterName;
    }
}
