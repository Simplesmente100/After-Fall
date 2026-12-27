using System;
using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;

namespace Afterfall.Building
{
    [Serializable]
    public struct BuildingCostEntry
    {
        public ItemDefinitionSO item;
        [Min(1)] public int quantity;
    }

    [CreateAssetMenu(fileName = "NewBuildingPiece", menuName = "Afterfall/Building/Building Piece")]
    public sealed class BuildingPieceDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public string pieceId = "piece_id";
        public string displayName = "Estrutura";
        public BuildingPieceType pieceType = BuildingPieceType.WoodWall;

        [Header("Dimensions & Placement")]
        public Vector3 dimensions = new Vector3(2.5f, 2.4f, 0.3f);
        public Vector3 visualOffset = new Vector3(0f, 1.2f, 0f);
        public float snapGridSize = 2.5f;
        public bool allowsFreePlacement = true;
        public Color defaultColor = new Color(0.46f, 0.32f, 0.18f);

        [Header("Durability & Decay")]
        [Min(10f)] public float maxDurability = 150f;
        [Min(0f)] public float decayPerHour = 0.4f;

        [Header("Material Costs")]
        public List<BuildingCostEntry> costs = new List<BuildingCostEntry>();

        public BuildingPieceData ToData()
        {
            var data = new BuildingPieceData
            {
                PieceId = pieceId,
                DisplayName = displayName,
                PieceType = pieceType,
                MaxDurability = maxDurability,
                DecayPerHour = decayPerHour,
                SnapGridSize = snapGridSize,
                AllowsFreePlacement = allowsFreePlacement,
                Costs = new List<RecipeIngredient>(costs.Count)
            };

            for (int i = 0; i < costs.Count; i++)
            {
                if (costs[i].item == null) continue;
                data.Costs.Add(new RecipeIngredient
                {
                    ItemId = costs[i].item.itemId,
                    Quantity = Mathf.Max(1, costs[i].quantity)
                });
            }

            return data;
        }
    }
}
