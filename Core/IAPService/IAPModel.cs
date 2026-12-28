namespace ThirdPartyService.Core.IAPService
{
    public class IAPModel
    {
        public string      Id          { get; set; }
        public ProductType ProductType { get; set; }

        // The pack's authored price (a single USD-equivalent number), used as the "revenue" event's
        // price. It is not the store's localized charge; it stays with the catalog so the IAP layer
        // can report revenue for in-session and recovered purchases alike.
        public double      DefaultPrice { get; set; }

        public IAPModel(string id, ProductType productType, double defaultPrice = 0d)
        {
            this.Id           = id;
            this.ProductType  = productType;
            this.DefaultPrice = defaultPrice;
        }
    }

    public enum ProductType
    {
        Consumable,
        NonConsumable,
        Subscription
    }
}