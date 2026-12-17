using UnityEngine;
using UnityEngine.UI;

public class ShopBuyCard : MonoBehaviour
{
    [SerializeField] private Card card;
    void OnEnable()
    {
        ShopManager.CardSuccessfullyPurchased += OnCardSuccessfullyPurchased;
    }

    void OnDisable()
    {
        ShopManager.CardSuccessfullyPurchased -= OnCardSuccessfullyPurchased;
    }

    private void OnCardSuccessfullyPurchased(bool success, Card purchasedCard)
    {
        if (success && purchasedCard == card)
        {
            this.gameObject.SetActive(false); // Hide the purchase item after successful purchase
        }
    }
    public void OnPurchaseClicked()
    {
        ShopManager.OnCardPurchased?.Invoke(card);
    }
    public void SetCard(Card card)
    {
        this.card = card;
    }
}
