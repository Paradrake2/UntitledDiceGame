using System;
using UnityEngine;

public class ShopManager : MonoBehaviour
{
    public static Action<Card> OnCardPurchased;
    public static Action<Card> OnCardSold;
    public static Action<Card> OnCardUpgradeRequested;
    public static Action<Card> OnCardUpgraded;
    public static Action<bool> OnShopOpened;
    public static Action<bool, Card> CardSuccessfullyPurchased;
    public static Action OnShopClosed;
    [SerializeField] private ShopUI shopUI;
    [SerializeField] private Player player;
    private static ShopManager instance;
    public static ShopManager Instance => instance;
    void OnEnable()
    {
        OnShopOpened += RunShop;
        OnCardUpgradeRequested += UpgradeCard;
        OnCardPurchased += PurchaseCard;
    }
    void OnDisable()
    {
        OnShopOpened -= RunShop;
        OnCardUpgradeRequested -= UpgradeCard;
        OnCardPurchased -= PurchaseCard;
    }
    public void OpenShop()
    {
        OnShopOpened?.Invoke(true);
    }
    public void CloseShop()
    {
        OnShopOpened?.Invoke(false);
    }
    public void RunShop(bool isOpened)
    {
        //shopUI.gameObject.SetActive(isOpened);
        if (!isOpened && CombatManager.Instance != null &&
            CombatManager.Instance.IsInShop && !CombatManager.Instance.HasRunEnded)
        {
            // Shop is closing, finalize card selection
            OnShopClosed?.Invoke();
            CombatManager.Instance?.StartNextBattle();
        }
    }
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
        }
        else
        {
            instance = this;
        }
    }
    private void UpgradeCard(Card card)
    {
        if (card == null)
        {
            Debug.LogError("Cannot upgrade a null card.");
            return;
        }

        if (!card.CanUpgrade()) return;

        int upgradeCost = card.GetUpgradeCost();
        if (player.Coins >= upgradeCost)
        {
            player.SpendCoins(upgradeCost);
            card.UpgradeCard();
            OnCardUpgraded?.Invoke(card);
            Debug.Log($"Upgraded card: {card.name}. New level: {card.UpgradeLevel}. Coins left: {player.Coins}");
            shopUI?.PopulateCardItems();
        }
        else
        {
            Debug.LogWarning($"Not enough coins to upgrade {card.name}. Required: {upgradeCost}, Available: {player.Coins}");
        }
    }
    private void PurchaseCard(Card card)
    {
        if (card == null)
        {
            Debug.LogError("Cannot purchase a null card.");
            return;
        }

        int purchaseCost = card.GetShopCost();
        if (player.Coins >= purchaseCost)
        {
            player.SpendCoins(purchaseCost);
            BattleCardManager.Instance.AddCardToRunCards(card); // Ensure card is added before refreshing UI
            shopUI?.PopulateCardItems(); // Refresh the card items in the shop UI
            Debug.Log($"Purchased card: {card.name}. Coins left: {player.Coins}");
            CardSuccessfullyPurchased?.Invoke(true, card);
        }
        else
        {
            Debug.LogWarning($"Not enough coins to purchase {card.name}. Required: {purchaseCost}, Available: {player.Coins}");
            CardSuccessfullyPurchased?.Invoke(false, card);
        }
    }
    public Card[] GetUpgradeItems(int numberOfItems)
    {
        Debug.Log("GetUpgradeItems called");
        
        // Safety check: ensure BattleCardManager is initialized
        if (BattleCardManager.Instance == null)
        {
            Debug.LogError("BattleCardManager.Instance is not initialized. Returning empty array.");
            return new Card[0];
        }
        
        Card[] availableCards = BattleCardManager.Instance.GetRunCards(); // Get the cards the player has this run
        
        // If there are no cards available, return empty array
        if (availableCards == null || availableCards.Length == 0)
        {
            Debug.LogWarning("No available cards for upgrades. Returning empty array.");
            return new Card[0];
        }
        // Limit numberOfItems to the number of available cards to avoid infinite loop
        int itemsToReturn = Mathf.Min(numberOfItems, availableCards.Length);
        Card[] returnedCards = new Card[itemsToReturn];
        
        for (int i = 0; i < itemsToReturn; i++)
        {
            int randomIndex = UnityEngine.Random.Range(0, availableCards.Length);
            Card randomCard = availableCards[randomIndex];
            int attempts = 0;
            
            // if random card has already been selected, choose another one (with attempt limit to avoid infinite loop)
            while (System.Array.Exists(returnedCards, card => card == randomCard) && attempts < 100)
            {
                randomIndex = UnityEngine.Random.Range(0, availableCards.Length);
                randomCard = availableCards[randomIndex];
                attempts++;
            }
            returnedCards[i] = randomCard;
        }
        return returnedCards;
    }
    public Card[] GetPurchaseItems(int numberOfItems)
    {
        // Implement logic to get purchase items, similar to GetUpgradeItems
        Card[] cardsOwned = BattleCardManager.Instance.GetRunCards(); // Get the cards the player already owns this run
        Card[] cardsUnlocked = CardManager.Instance.unlockedCards; // Get all unlocked cards
        // Filter out the cards that the player already owns
        Card[] availableCards = System.Array.FindAll(cardsUnlocked, card => card != null &&
            !System.Array.Exists(cardsOwned, ownedCard => ownedCard != null && ownedCard.name == card.name));
        for (int i = 0; i < availableCards.Length; i++)
        {
            // if there is still available cards, add them to the list of purchase items
            if (availableCards.Length > 0)
            {
                // Limit numberOfItems to the number of available cards to avoid infinite loop
                int itemsToReturn = Mathf.Min(numberOfItems, availableCards.Length);
                Card[] returnedCards = new Card[itemsToReturn];
                for (int j = 0; j < itemsToReturn; j++)
                {
                    int randomIndex = UnityEngine.Random.Range(0, availableCards.Length);
                    Card randomCard = availableCards[randomIndex];
                    int attempts = 0;
                    // if random card has already been selected, choose another one (with attempt limit to avoid infinite loop)
                    while (System.Array.Exists(returnedCards, card => card == randomCard) && attempts < 100)
                    {
                        randomIndex = UnityEngine.Random.Range(0, availableCards.Length);
                        randomCard = availableCards[randomIndex];
                        attempts++;
                    }
                    returnedCards[j] = randomCard;
                }
                return returnedCards;
            }
        }
        
        return new Card[0]; // Return an empty array if no cards are available for purchase
    }
    // CombatManager opens the initial shop after run initialization or save loading.
}
