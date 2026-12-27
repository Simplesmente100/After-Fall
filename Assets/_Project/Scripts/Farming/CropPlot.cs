using System;
using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;
using Afterfall.Resources;
using Afterfall.Weather;

namespace Afterfall.Farming
{
    /// <summary>
    /// Interactive agricultural plot supporting planting, watering, automatic rain irrigation,
    /// visual growth stages, harvesting, and offline elapsed-time simulation.
    /// </summary>
    public sealed class CropPlot : MonoBehaviour, ICropPlot, IInteractable
    {
        [SerializeField] private string plotId = "plot_1";
        [SerializeField] private List<CropDefinitionSO> availableCrops = new List<CropDefinitionSO>();
        [SerializeField] private Transform cropVisual;
        [SerializeField] private DynamicWeatherManager weatherManager;

        private FarmingModel _model;
        private CropPlotRecord _record;
        private Renderer _cropRenderer;
        private CropStage _lastVisualStage = (CropStage)(-1);

        public string PlotId => plotId;
        public bool IsPlanted => _record != null && _record.IsPlanted;
        public float GrowthProgress => _record != null ? _record.GrowthProgress : 0f;
        public float HydrationLevel => _record != null ? _record.HydrationLevel : 0f;

        public string InteractionPrompt
        {
            get
            {
                EnsureInitialized();
                var stage = FarmingModel.GetStage(_record);
                return stage switch
                {
                    CropStage.Empty => "Solo Preparado — Plantar Semente",
                    CropStage.Wilted => "Planta Murcha — Limpar Canteiro",
                    CropStage.Mature => "Colher Plantação (Pronta!)",
                    _ => $"Plantação ({Mathf.RoundToInt(_record.GrowthProgress * 100f)}% | Água {Mathf.RoundToInt(_record.HydrationLevel * 100f)}%) — Regar"
                };
            }
        }

        private void Awake()
        {
            EnsureInitialized();
            if (cropVisual != null) _cropRenderer = cropVisual.GetComponent<Renderer>();
            if (weatherManager == null) weatherManager = FindFirstObjectByType<DynamicWeatherManager>();
            UpdateVisual();
        }

        public void Configure(string id, List<CropDefinitionSO> crops, Transform visual, DynamicWeatherManager weather)
        {
            plotId = id;
            availableCrops = crops ?? new List<CropDefinitionSO>();
            cropVisual = visual;
            weatherManager = weather;
            if (cropVisual != null) _cropRenderer = cropVisual.GetComponent<Renderer>();
            _model = null;
            EnsureInitialized();
            UpdateVisual();
        }

        public void EnsureInitialized()
        {
            if (_model == null)
            {
                _model = new FarmingModel();
                for (int i = 0; i < availableCrops.Count; i++)
                {
                    if (availableCrops[i] != null) _model.RegisterCrop(availableCrops[i].ToData());
                }
            }

            if (_record == null)
            {
                Vector3 p = transform.position;
                _record = new CropPlotRecord
                {
                    PlotId = plotId,
                    CropId = string.Empty,
                    IsPlanted = false,
                    GrowthProgress = 0f,
                    HydrationLevel = 0.2f,
                    IsWilted = false,
                    LastSimulatedUtcTicks = DateTime.UtcNow.Ticks,
                    Position = new Vector3Dto(p.x, p.y, p.z)
                };
            }
        }

        private void Update()
        {
            EnsureInitialized();
            bool isRaining = weatherManager != null && weatherManager.IsRaining;
            if (_record.IsPlanted || isRaining)
            {
                _model.SimulateElapsedSeconds(_record, Time.deltaTime, isRaining, DateTime.UtcNow.Ticks);
                UpdateVisual();
            }
        }

        public void SimulateElapsedSeconds(float elapsedSeconds)
        {
            EnsureInitialized();
            bool isRaining = weatherManager != null && weatherManager.IsRaining;
            _model.SimulateElapsedSeconds(_record, elapsedSeconds, isRaining, DateTime.UtcNow.Ticks);
            UpdateVisual();
        }

        public CropPlotRecord CaptureSnapshot()
        {
            EnsureInitialized();
            return new CropPlotRecord
            {
                PlotId = _record.PlotId,
                CropId = _record.CropId,
                IsPlanted = _record.IsPlanted,
                GrowthProgress = _record.GrowthProgress,
                HydrationLevel = _record.HydrationLevel,
                IsWilted = _record.IsWilted,
                LastSimulatedUtcTicks = DateTime.UtcNow.Ticks,
                Position = new Vector3Dto(transform.position.x, transform.position.y, transform.position.z)
            };
        }

        public void RestoreSnapshot(CropPlotRecord saved, float offlineElapsedSeconds)
        {
            EnsureInitialized();
            if (saved == null) return;
            _record = saved;
            if (offlineElapsedSeconds > 0f)
            {
                SimulateElapsedSeconds(offlineElapsedSeconds);
            }
            UpdateVisual();
        }

        public bool CanInteract(GameObject interactor)
        {
            return interactor != null && interactor.GetComponent<InventoryController>() != null;
        }

        public void Interact(GameObject interactor)
        {
            EnsureInitialized();
            var inv = interactor.GetComponent<InventoryController>();
            if (inv == null) return;

            var stage = FarmingModel.GetStage(_record);
            if (stage == CropStage.Empty)
            {
                // Find first crop whose seed the player owns.
                for (int i = 0; i < availableCrops.Count; i++)
                {
                    var def = availableCrops[i];
                    if (def == null || def.seedItem == null) continue;
                    if (_model.TryPlant(_record, def.cropId, inv.Model, DateTime.UtcNow.Ticks))
                    {
                        EventBus.Publish(new CropStateChangedEvent(plotId, $"Plantado: {def.displayName}"));
                        UpdateVisual();
                        return;
                    }
                }
                EventBus.Publish(new CropStateChangedEvent(plotId, "Sem sementes na mochila."));
                return;
            }

            if (stage == CropStage.Mature || stage == CropStage.Wilted)
            {
                var def = FindCropDefinition(_record.CropId);
                ItemData harvestData = def != null && def.harvestItem != null ? def.harvestItem.ToItemData() : null;
                ItemData seedData = def != null && def.seedItem != null ? def.seedItem.ToItemData() : null;

                if (_model.TryHarvest(_record, inv.Model, harvestData, seedData, out int harvested))
                {
                    string msg = stage == CropStage.Wilted
                        ? "Canteiro limpo."
                        : $"Colhido: +{harvested} {(def != null ? def.displayName : "Colheita")}";
                    EventBus.Publish(new CropStateChangedEvent(plotId, msg));
                    UpdateVisual();
                }
                return;
            }

            // Growing stage: water using clean or dirty water, or light manual watering.
            bool usedWaterItem = inv.Model.TryRemoveItem("dirty_water", 1) || inv.Model.TryRemoveItem("clean_water", 1);
            _model.WaterPlot(_record, usedWaterItem ? 0.8f : 0.25f);
            EventBus.Publish(new CropStateChangedEvent(plotId, usedWaterItem ? "Plantação irrigada!" : "Solo umedecido."));
            UpdateVisual();
        }

        private CropDefinitionSO FindCropDefinition(string cropId)
        {
            for (int i = 0; i < availableCrops.Count; i++)
            {
                if (availableCrops[i] != null && availableCrops[i].cropId == cropId)
                {
                    return availableCrops[i];
                }
            }
            return null;
        }

        private void UpdateVisual()
        {
            if (cropVisual == null || _record == null) return;

            var stage = FarmingModel.GetStage(_record);
            if (stage == _lastVisualStage) return;
            _lastVisualStage = stage;
            cropVisual.gameObject.SetActive(stage != CropStage.Empty);
            if (stage == CropStage.Empty) return;

            float heightScale = stage switch
            {
                CropStage.Seeded => 0.2f,
                CropStage.Sprout => 0.45f,
                CropStage.Growing => 0.8f,
                CropStage.Mature => 1.25f,
                CropStage.Wilted => 0.5f,
                _ => 0.2f
            };
            cropVisual.localScale = new Vector3(0.45f, heightScale, 0.45f);
            cropVisual.localPosition = new Vector3(0f, heightScale * 0.5f + 0.1f, 0f);

            if (_cropRenderer != null && _cropRenderer.sharedMaterial != null)
            {
                var def = FindCropDefinition(_record.CropId);
                Color c = stage switch
                {
                    CropStage.Wilted => new Color(0.42f, 0.34f, 0.18f),
                    CropStage.Mature => def != null ? def.matureColor : new Color(0.85f, 0.75f, 0.2f),
                    _ => new Color(0.24f, 0.58f, 0.22f)
                };
                var mat = _cropRenderer.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            }
        }
    }
}
