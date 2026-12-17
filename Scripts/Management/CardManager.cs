using System;
using System.Collections.Generic;
using UnityEngine;

// Manages the player's collection of unlocked cards.
public class CardManager : MonoBehaviour
{
    public static event Action<Card> OnCardUnlocked; // Event triggered when a card is unlocked.
    void OnEnable()
    {
        OnCardUnlocked += UnlockCard;
    }
    void OnDisable()
    {
        OnCardUnlocked -= UnlockCard;
    }

    public static CardManager Instance { get; private set; }
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
            LoadCollection();
        }
    }
    public Card[] unlockedCards; // Array of cards that the player has unlocked.
    public Card[] defaultCards;
    public Card[] AllCards; // Array of all available cards in the game.

    private readonly Dictionary<Card, Card> runtimeCardCache = new Dictionary<Card, Card>();
    private const string UnlocksKey = "UnlockedCards";

    [Serializable]
    private class CardUnlockSave { public string[] names; }

    private void LoadCollection()
    {
        var all = new List<Card>(AllCards ?? new Card[0]);
        foreach (Card card in Resources.LoadAll<Card>("Cards"))
            if (!all.Exists(c => c != null && c.name == card.name)) all.Add(card);
        AllCards = all.ToArray();
        var unlocked = new List<Card>(unlockedCards ?? new Card[0]);
        foreach (Card card in AllCards)
            if (card != null && card.IsUnlockedByDefault && !unlocked.Exists(c => c != null && c.name == card.name))
                unlocked.Add(card);
        unlockedCards = unlocked.ToArray();
        if (!PlayerPrefs.HasKey(UnlocksKey)) return;
        CardUnlockSave saved = JsonUtility.FromJson<CardUnlockSave>(PlayerPrefs.GetString(UnlocksKey));
        if (saved?.names == null) return;
        foreach (string name in saved.names)
        {
            Card card = Array.Find(AllCards, c => c != null && c.name == name);
            if (card != null && !unlocked.Exists(c => c != null && c.name == name)) unlocked.Add(card);
        }
        unlockedCards = unlocked.ToArray();
    }

    private void SaveUnlocks()
    {
        PlayerPrefs.SetString(UnlocksKey, JsonUtility.ToJson(new CardUnlockSave
        {
            names = Array.ConvertAll(unlockedCards, c => c != null ? c.name : string.Empty)
        }));
        PlayerPrefs.Save();
    }

    public Card CreateRuntimeCard(Card template)
    {
        if (template == null) return null;
        if (template.IsRuntimeCard) return template;
        if (runtimeCardCache.TryGetValue(template, out Card existingRuntimeCard))
            return existingRuntimeCard;

        Card runtimeCard = template.CloneCard();
        runtimeCardCache[template] = runtimeCard;
        return runtimeCard;
    }
    public void UnlockCard(Card card)
    {
        if (card == null) return;
        if (unlockedCards == null) unlockedCards = new Card[0];
        // Check if the card is already unlocked
        foreach (var unlockedCard in unlockedCards)
        {
            if (unlockedCard != null && unlockedCard.name == card.name)
            {
                Debug.Log("Card already unlocked: " + card.name);
                return; // Card is already unlocked, exit the method
            }
        }

        // Add the card to the unlocked cards array
        int newSize = unlockedCards.Length + 1;
        Card[] newUnlockedCards = new Card[newSize];
        for (int i = 0; i < unlockedCards.Length; i++)
        {
            newUnlockedCards[i] = unlockedCards[i];
        }
        newUnlockedCards[newSize - 1] = card;
        unlockedCards = newUnlockedCards;
        SaveUnlocks();

        Debug.Log("Card unlocked: " + card.name);
    }
}
