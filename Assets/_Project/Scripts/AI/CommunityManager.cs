using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;

namespace Afterfall.AI
{
    /// <summary>
    /// Manages survivor factions, reputation scores, and NPC barter trades.
    /// </summary>
    public sealed class CommunityManager : MonoBehaviour
    {
        private readonly CommunityModel _model = new CommunityModel();
        private readonly List<TradeOfferData> _defaultOffers = new List<TradeOfferData>();

        public CommunityModel Model => _model;
        public IReadOnlyList<TradeOfferData> DefaultOffers => _defaultOffers;

        private void Awake()
        {
            InitializeDefaults();
            ServiceLocator.Register(this);
        }

        public void InitializeDefaults()
        {
            _model.RegisterFaction("traders_guild", "Caravana Nova Esperança", 10);
            _model.RegisterFaction("scavengers", "Catadores da Rodovia", -5);

            if (_defaultOffers.Count == 0)
            {
                _defaultOffers.Add(new TradeOfferData { OfferId = "trade_fuel", GiveItemId = "wood", GiveQuantity = 4, ReceiveItemId = "fuel_can", ReceiveQuantity = 1 });
                _defaultOffers.Add(new TradeOfferData { OfferId = "trade_wire", GiveItemId = "scrap", GiveQuantity = 2, ReceiveItemId = "copper_wire", ReceiveQuantity = 2 });
                _defaultOffers.Add(new TradeOfferData { OfferId = "trade_elec", GiveItemId = "cooked_meat", GiveQuantity = 2, ReceiveItemId = "electronic_parts", ReceiveQuantity = 1 });
                _defaultOffers.Add(new TradeOfferData { OfferId = "trade_battery", GiveItemId = "scrap", GiveQuantity = 3, ReceiveItemId = "battery_cell", ReceiveQuantity = 1 });
                _defaultOffers.Add(new TradeOfferData { OfferId = "trade_antibiotics", GiveItemId = "berries", GiveQuantity = 3, ReceiveItemId = "antibiotics", ReceiveQuantity = 1 });
            }
        }

        public void ModifyReputation(string factionId, int delta)
        {
            int rep = _model.ModifyReputation(factionId, delta);
            EventBus.Publish(new FactionReputationChangedEvent(factionId, rep, _model.GetStance(factionId)));
        }

        public bool TryTrade(string factionId, TradeOfferData offer, InventoryController playerInventory)
        {
            if (offer == null || playerInventory == null || playerInventory.Database == null) return false;
            if (!playerInventory.Database.TryGetDefinition(offer.ReceiveItemId, out var receiveDef)) return false;

            bool ok = _model.TryExecuteTrade(factionId, offer, playerInventory.Model, receiveDef.ToItemData());
            if (ok)
            {
                int rep = _model.GetReputation(factionId);
                EventBus.Publish(new FactionReputationChangedEvent(factionId, rep, _model.GetStance(factionId)));
                EventBus.Publish(new ItemCollectedEvent(receiveDef.itemId, $"Troca: {receiveDef.displayName}", offer.ReceiveQuantity));
            }
            return ok;
        }

        public List<FactionRecord> CaptureSnapshot() => _model.CaptureSnapshot();
        public void RestoreSnapshot(IEnumerable<FactionRecord> saved) => _model.RestoreSnapshot(saved);
    }
}
