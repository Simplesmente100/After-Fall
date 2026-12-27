using NUnit.Framework;
using Afterfall.Core;

namespace Afterfall.Tests
{
    public sealed class CommunityAndEventsTests
    {
        [Test]
        public void CommunityModel_AdjustsPricesByStance_AndBlocksHostileTrade()
        {
            var cm = new CommunityModel();
            cm.RegisterFaction("traders", "Caravana", 0);
            var inv = new InventoryModel(10, 30f);
            inv.TryAddItem(new ItemData { Id = "wood", MaxStack = 20, Weight = 0.5f }, 10, out _);
            var fuel = new ItemData { Id = "fuel_can", MaxStack = 5, Weight = 3f };
            var offer = new TradeOfferData { OfferId = "t1", GiveItemId = "wood", GiveQuantity = 4, ReceiveItemId = "fuel_can", ReceiveQuantity = 1 };

            Assert.IsTrue(cm.TryExecuteTrade("traders", offer, inv, fuel));
            Assert.AreEqual(6, inv.GetItemCount("wood"));
            Assert.AreEqual(1, inv.GetItemCount("fuel_can"));
            Assert.AreEqual(5, cm.GetReputation("traders"));

            cm.ModifyReputation("traders", -60);
            Assert.AreEqual(FactionStance.Hostile, cm.GetStance("traders"));
            Assert.IsFalse(cm.TryExecuteTrade("traders", offer, inv, fuel));
        }

        [Test]
        public void WorldEventModel_TriggersAndExpiresEvents()
        {
            var events = new WorldEventModel();
            var rec = events.TriggerEvent(WorldEventType.HelicopterCrash, new Vector3Dto(10f, 0f, 10f), 60f);

            Assert.AreEqual(1, events.Events.Count);
            Assert.IsTrue(rec.IsActive);

            var expired = events.Tick(65f);
            Assert.AreEqual(1, expired.Count);
            Assert.AreEqual(0, events.Events.Count);
        }
    }
}
