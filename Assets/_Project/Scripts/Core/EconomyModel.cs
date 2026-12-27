using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    public enum CosmeticSlot
    {
        Outfit = 0,
        BackpackAccent = 1,
        CampBanner = 2,
        VehiclePaint = 3
    }

    [Serializable]
    public sealed class CosmeticItemDefinition
    {
        public string Id = string.Empty;
        public string DisplayNamePtBr = string.Empty;
        public CosmeticSlot Slot;
        public int TokenCost;
        public float ColorR;
        public float ColorG;
        public float ColorB;

        /// <summary>
        /// Hard architectural guarantee: AFTERFALL monetization is strictly cosmetic (zero pay-to-win).
        /// </summary>
        public bool HasGameplayStatBonus => false;
    }

    /// <summary>
    /// Pure C# non-pay-to-win cosmetic economy model.
    /// Players earn CosmeticTokens via survival milestones and unlock strictly visual items.
    /// </summary>
    public sealed class EconomyModel
    {
        private readonly Dictionary<string, CosmeticItemDefinition> _catalog = new Dictionary<string, CosmeticItemDefinition>();
        private readonly HashSet<string> _ownedIds = new HashSet<string>();

        public int CosmeticTokens { get; private set; }
        public string EquippedOutfitId { get; private set; } = "outfit_survivor_default";
        public string EquippedAccentId { get; private set; } = "accent_pack_default";

        public EconomyModel(int startingTokens = 150)
        {
            CosmeticTokens = Math.Max(0, startingTokens);
            RegisterDefaults();
            _ownedIds.Add("outfit_survivor_default");
            _ownedIds.Add("accent_pack_default");
        }

        private void RegisterDefaults()
        {
            Register(new CosmeticItemDefinition { Id = "outfit_survivor_default", DisplayNamePtBr = "Jaqueta Sobrevivente (Padrão)", Slot = CosmeticSlot.Outfit, TokenCost = 0, ColorR = 0.28f, ColorG = 0.42f, ColorB = 0.34f });
            Register(new CosmeticItemDefinition { Id = "outfit_wasteland_ranger", DisplayNamePtBr = "Casaco Patrulheiro das Cinzas", Slot = CosmeticSlot.Outfit, TokenCost = 100, ColorR = 0.56f, ColorG = 0.36f, ColorB = 0.22f });
            Register(new CosmeticItemDefinition { Id = "outfit_hazmat_amber", DisplayNamePtBr = "Traje de Contenção Âmbar", Slot = CosmeticSlot.Outfit, TokenCost = 150, ColorR = 0.78f, ColorG = 0.58f, ColorB = 0.14f });
            Register(new CosmeticItemDefinition { Id = "outfit_night_stalker", DisplayNamePtBr = "Jaqueta Sombra Noturna", Slot = CosmeticSlot.Outfit, TokenCost = 200, ColorR = 0.16f, ColorG = 0.20f, ColorB = 0.28f });

            Register(new CosmeticItemDefinition { Id = "accent_pack_default", DisplayNamePtBr = "Mochila Lona Militar (Padrão)", Slot = CosmeticSlot.BackpackAccent, TokenCost = 0, ColorR = 0.45f, ColorG = 0.34f, ColorB = 0.22f });
            Register(new CosmeticItemDefinition { Id = "accent_pack_crimson", DisplayNamePtBr = "Mochila Resgate Carmesim", Slot = CosmeticSlot.BackpackAccent, TokenCost = 80, ColorR = 0.68f, ColorG = 0.18f, ColorB = 0.18f });
            Register(new CosmeticItemDefinition { Id = "accent_pack_arctic", DisplayNamePtBr = "Mochila Expedição Ártica", Slot = CosmeticSlot.BackpackAccent, TokenCost = 120, ColorR = 0.74f, ColorG = 0.80f, ColorB = 0.84f });
        }

        public void Register(CosmeticItemDefinition def)
        {
            if (def == null || string.IsNullOrWhiteSpace(def.Id)) return;
            if (def.HasGameplayStatBonus)
                throw new InvalidOperationException($"Pay-to-win cosmetic rejected: {def.Id}");
            _catalog[def.Id] = def;
        }

        public IReadOnlyCollection<CosmeticItemDefinition> GetCatalog() => _catalog.Values;
        public bool IsOwned(string cosmeticId) => !string.IsNullOrEmpty(cosmeticId) && _ownedIds.Contains(cosmeticId);
        public bool TryGetDefinition(string cosmeticId, out CosmeticItemDefinition def) => _catalog.TryGetValue(cosmeticId, out def);

        public void GrantMilestoneTokens(int amount)
        {
            if (amount > 0) CosmeticTokens += amount;
        }

        public bool TryPurchase(string cosmeticId, out string message)
        {
            if (!_catalog.TryGetValue(cosmeticId, out var def))
            {
                message = "Cosmético não encontrado.";
                return false;
            }
            if (_ownedIds.Contains(cosmeticId))
            {
                message = "Você já possui este cosmético.";
                return false;
            }
            if (CosmeticTokens < def.TokenCost)
            {
                message = $"Tokens insuficientes ({CosmeticTokens}/{def.TokenCost}).";
                return false;
            }

            CosmeticTokens -= def.TokenCost;
            _ownedIds.Add(cosmeticId);
            message = $"Desbloqueado: {def.DisplayNamePtBr}";
            return true;
        }

        public bool TryEquip(string cosmeticId)
        {
            if (!_ownedIds.Contains(cosmeticId) || !_catalog.TryGetValue(cosmeticId, out var def))
                return false;

            if (def.Slot == CosmeticSlot.Outfit) EquippedOutfitId = cosmeticId;
            else if (def.Slot == CosmeticSlot.BackpackAccent) EquippedAccentId = cosmeticId;
            return true;
        }

        public List<string> CaptureOwnedIds() => new List<string>(_ownedIds);

        public void RestoreSnapshot(List<string> ownedIds, string outfitId, string accentId, int tokens)
        {
            CosmeticTokens = Math.Max(0, tokens);
            _ownedIds.Clear();
            _ownedIds.Add("outfit_survivor_default");
            _ownedIds.Add("accent_pack_default");

            if (ownedIds != null)
            {
                for (int i = 0; i < ownedIds.Count; i++)
                {
                    if (_catalog.ContainsKey(ownedIds[i])) _ownedIds.Add(ownedIds[i]);
                }
            }

            EquippedOutfitId = !string.IsNullOrEmpty(outfitId) && _ownedIds.Contains(outfitId) ? outfitId : "outfit_survivor_default";
            EquippedAccentId = !string.IsNullOrEmpty(accentId) && _ownedIds.Contains(accentId) ? accentId : "accent_pack_default";
        }
    }
}
