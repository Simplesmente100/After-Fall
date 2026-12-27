namespace Afterfall.Economy
{
    /// <summary>Stage 5 contract for strictly cosmetic monetization (zero pay-to-win).</summary>
    public interface ICosmeticCatalog
    {
        bool IsCosmeticOwned(string cosmeticId);
    }
}
