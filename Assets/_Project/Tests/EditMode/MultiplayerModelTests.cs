using System;
using System.Collections.Generic;
using NUnit.Framework;
using Afterfall.Core;

namespace Afterfall.Tests.EditMode
{
    public sealed class MultiplayerModelTests
    {
        [Test]
        public void CanPlayerJoin_Enforces20PlayerCap()
        {
            Assert.IsTrue(MultiplayerRulesEngine.CanPlayerJoin(19, 20));
            Assert.IsFalse(MultiplayerRulesEngine.CanPlayerJoin(20, 20));
            Assert.IsFalse(MultiplayerRulesEngine.CanPlayerJoin(25, 20));
        }

        [Test]
        public void CanDamagePlayer_RespectsPvpPveAndAlliances()
        {
            // Cooperative: zero friendly fire
            Assert.IsFalse(MultiplayerRulesEngine.CanDamagePlayer(
                GameMode.CooperativeNewHope, "p1", "p2", "", ""));

            // Competitive: non-allies can fight
            Assert.IsTrue(MultiplayerRulesEngine.CanDamagePlayer(
                GameMode.CompetitiveLawOfSurvival, "p1", "p2", "allyA", "allyB"));

            // Competitive: same alliance protected from friendly fire
            Assert.IsFalse(MultiplayerRulesEngine.CanDamagePlayer(
                GameMode.CompetitiveLawOfSurvival, "p1", "p2", "allyA", "allyA"));

            // Self-damage blocked
            Assert.IsFalse(MultiplayerRulesEngine.CanDamagePlayer(
                GameMode.CompetitiveLawOfSurvival, "p1", "p1", "", ""));
        }

        [Test]
        public void CanAccessSharedStructure_AllowsCoopAndAllies()
        {
            Assert.IsTrue(MultiplayerRulesEngine.CanAccessSharedStructure(
                GameMode.CooperativeNewHope, "owner", "other", "", ""));
            Assert.IsTrue(MultiplayerRulesEngine.CanAccessSharedStructure(
                GameMode.CompetitiveLawOfSurvival, "owner", "ally", "clan1", "clan1"));
            Assert.IsFalse(MultiplayerRulesEngine.CanAccessSharedStructure(
                GameMode.CompetitiveLawOfSurvival, "owner", "raider", "clan1", "clan2"));
        }

        [Test]
        public void OfflineBaseProtection_ProtectsRecentOfflineOwnersInCompetitive()
        {
            long now = DateTime.UtcNow.Ticks;
            long tenMinAgo = now - TimeSpan.FromMinutes(10).Ticks;
            long twoHoursAgo = now - TimeSpan.FromHours(2).Ticks;

            Assert.IsTrue(MultiplayerRulesEngine.IsBaseRaidProtected(
                GameMode.CompetitiveLawOfSurvival, ownerOnline: false, tenMinAgo, now, 30));
            Assert.IsFalse(MultiplayerRulesEngine.IsBaseRaidProtected(
                GameMode.CompetitiveLawOfSurvival, ownerOnline: false, twoHoursAgo, now, 30));
            Assert.IsFalse(MultiplayerRulesEngine.IsBaseRaidProtected(
                GameMode.SoloLastSurvivor, ownerOnline: false, tenMinAgo, now, 30));
        }

        [Test]
        public void AntiCheat_ValidateMovementDelta_ClampsTeleport()
        {
            var prev = new Vector3Dto(0f, 0f, 0f);
            var teleport = new Vector3Dto(200f, 0f, 0f);

            bool valid = MultiplayerRulesEngine.ValidateMovementDelta(prev, teleport, 0.5f, out var corrected);
            Assert.IsFalse(valid);
            Assert.Less(corrected.X, 15f);
        }

        [Test]
        public void ProximityInterestManager_FiltersOutDistantPlayers()
        {
            var players = new List<PlayerSnapshotDto>
            {
                new PlayerSnapshotDto { PlayerId = "self", Position = new Vector3Dto(0, 0, 0) },
                new PlayerSnapshotDto { PlayerId = "near", Position = new Vector3Dto(25, 0, 10) },
                new PlayerSnapshotDto { PlayerId = "far", Position = new Vector3Dto(250, 0, 250) }
            };

            var nearby = ProximityInterestManager.FilterNearbyPlayers(new Vector3Dto(0, 0, 0), "self", players, 85f);
            Assert.AreEqual(1, nearby.Count);
            Assert.AreEqual("near", nearby[0].PlayerId);
        }
    }
}
