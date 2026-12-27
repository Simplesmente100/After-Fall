using System.Collections.Generic;
using UnityEngine;

namespace Afterfall.Building
{
    [CreateAssetMenu(fileName = "BuildingDatabase", menuName = "Afterfall/Building/Building Database")]
    public sealed class BuildingDatabaseSO : ScriptableObject
    {
        public List<BuildingPieceDefinitionSO> pieces = new List<BuildingPieceDefinitionSO>();

        private Dictionary<string, BuildingPieceDefinitionSO> _lookup;

        public void RebuildLookup()
        {
            _lookup = new Dictionary<string, BuildingPieceDefinitionSO>();
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = pieces[i];
                if (p != null && !string.IsNullOrWhiteSpace(p.pieceId))
                {
                    _lookup[p.pieceId] = p;
                }
            }
        }

        public bool TryGetPiece(string pieceId, out BuildingPieceDefinitionSO piece)
        {
            if (_lookup == null) RebuildLookup();
            return _lookup.TryGetValue(pieceId, out piece);
        }
    }
}
