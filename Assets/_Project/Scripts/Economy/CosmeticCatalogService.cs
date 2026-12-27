using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;

namespace Afterfall.Economy
{
    /// <summary>
    /// Strictly cosmetic (zero pay-to-win) locker & real-time survivor visual customizer.
    /// </summary>
    public sealed class CosmeticCatalogService : MonoBehaviour, ICosmeticCatalog
    {
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private Renderer backpackRenderer;

        private EconomyModel _model;
        private Material _runtimeBodyMat;
        private Material _runtimePackMat;

        public EconomyModel Model => _model ??= new EconomyModel();

        public void Configure(Renderer body, Renderer backpack)
        {
            bodyRenderer = body;
            backpackRenderer = backpack;
            ApplyEquippedVisuals();
        }

        private void Awake()
        {
            _model ??= new EconomyModel();
            ServiceLocator.Register<ICosmeticCatalog>(this);
            ServiceLocator.Register(this);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<TimeOfDayChangedEvent>(OnTimeOfDayChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<TimeOfDayChangedEvent>(OnTimeOfDayChanged);
        }

        private void OnDestroy()
        {
            if (_runtimeBodyMat != null) Destroy(_runtimeBodyMat);
            if (_runtimePackMat != null) Destroy(_runtimePackMat);
        }

        private int _lastRewardedDay = 1;
        private void OnTimeOfDayChanged(TimeOfDayChangedEvent evt)
        {
            if (evt.DayNumber > _lastRewardedDay)
            {
                _lastRewardedDay = evt.DayNumber;
                Model.GrantMilestoneTokens(25);
            }
        }

        public bool IsCosmeticOwned(string cosmeticId) => Model.IsOwned(cosmeticId);

        public bool PurchaseAndEquip(string cosmeticId, out string message)
        {
            if (Model.IsOwned(cosmeticId))
            {
                bool eq = Model.TryEquip(cosmeticId);
                ApplyEquippedVisuals();
                message = eq ? "Cosmético equipado!" : "Falha ao equipar.";
                if (eq && Model.TryGetDefinition(cosmeticId, out var def))
                    EventBus.Publish(new CosmeticEquippedEvent(cosmeticId, def.DisplayNamePtBr));
                return eq;
            }

            if (Model.TryPurchase(cosmeticId, out message))
            {
                Model.TryEquip(cosmeticId);
                ApplyEquippedVisuals();
                if (Model.TryGetDefinition(cosmeticId, out var def))
                    EventBus.Publish(new CosmeticEquippedEvent(cosmeticId, def.DisplayNamePtBr));
                return true;
            }
            return false;
        }

        public void ApplyEquippedVisuals()
        {
            if (bodyRenderer != null && Model.TryGetDefinition(Model.EquippedOutfitId, out var outfit))
            {
                if (_runtimeBodyMat == null)
                {
                    _runtimeBodyMat = new Material(bodyRenderer.sharedMaterial);
                    bodyRenderer.sharedMaterial = _runtimeBodyMat;
                }
                SetColor(_runtimeBodyMat, new Color(outfit.ColorR, outfit.ColorG, outfit.ColorB));
            }

            if (backpackRenderer != null && Model.TryGetDefinition(Model.EquippedAccentId, out var pack))
            {
                if (_runtimePackMat == null)
                {
                    _runtimePackMat = new Material(backpackRenderer.sharedMaterial);
                    backpackRenderer.sharedMaterial = _runtimePackMat;
                }
                SetColor(_runtimePackMat, new Color(pack.ColorR, pack.ColorG, pack.ColorB));
            }
        }

        public void RestoreFromSave(List<string> owned, string outfitId, string accentId, int tokens)
        {
            Model.RestoreSnapshot(owned, outfitId, accentId, tokens);
            ApplyEquippedVisuals();
        }

        private static void SetColor(Material mat, Color c)
        {
            if (mat == null) return;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
        }
    }
}
