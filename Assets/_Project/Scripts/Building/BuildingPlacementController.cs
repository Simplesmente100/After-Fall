using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;
using Afterfall.Inventory;
using Afterfall.Vehicles;

namespace Afterfall.Building
{
    /// <summary>
    /// Handles ghost preview, free/grid-snapped placement, rotation, validation, material consumption, and save/load restoration.
    /// </summary>
    public sealed class BuildingPlacementController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BuildingDatabaseSO buildingDatabase;
        [SerializeField] private InventoryController inventoryController;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform placedStructuresRoot;

        [Header("Placement Settings")]
        [SerializeField] private float placementDistance = 4.5f;
        [SerializeField] private bool snapToGrid = true;
        [SerializeField] private LayerMask groundLayerMask = ~0;

        private BuildingModel _model;
        private BuildingPieceDefinitionSO _selectedPiece;
        private GameObject _ghostObject;
        private Material _ghostValidMat;
        private Material _ghostInvalidMat;
        private float _currentYaw;
        private bool _isBuildMode;
        private bool _isCurrentPlacementValid;
        private Vector3 _currentPreviewPosition;
        private int _currentLifeNumber = 1;

        private readonly Dictionary<string, GameObject> _spawnedObjects = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Material> _pieceMaterials = new Dictionary<string, Material>();

        public bool IsBuildMode => _isBuildMode;
        public bool SnapToGrid => snapToGrid;
        public BuildingDatabaseSO Database => buildingDatabase;
        public BuildingPieceDefinitionSO SelectedPiece => _selectedPiece;

        public BuildingModel Model
        {
            get
            {
                EnsureInitialized();
                return _model;
            }
        }

        private void Awake()
        {
            EnsureInitialized();
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            if (inventoryController == null) inventoryController = GetComponent<InventoryController>();
            CreateGhostMaterials();
            ServiceLocator.Register(this);
        }

        private void OnDestroy()
        {
            DestroyGhost();
            if (_ghostValidMat != null) Destroy(_ghostValidMat);
            if (_ghostInvalidMat != null) Destroy(_ghostInvalidMat);
            foreach (var kv in _pieceMaterials) { if (kv.Value != null) Destroy(kv.Value); }
            _pieceMaterials.Clear();
        }

        public void Configure(BuildingDatabaseSO db, InventoryController inventory, Transform cam, Transform structuresRoot)
        {
            buildingDatabase = db;
            inventoryController = inventory;
            cameraTransform = cam;
            placedStructuresRoot = structuresRoot;
            _model = null;
            EnsureInitialized();
        }

        public void SetCurrentLifeNumber(int lifeNumber)
        {
            _currentLifeNumber = Mathf.Max(1, lifeNumber);
        }

        public void EnsureInitialized()
        {
            if (_model != null) return;
            _model = new BuildingModel();
            if (buildingDatabase != null)
            {
                for (int i = 0; i < buildingDatabase.pieces.Count; i++)
                {
                    if (buildingDatabase.pieces[i] != null)
                    {
                        _model.RegisterPiece(buildingDatabase.pieces[i].ToData());
                    }
                }
            }
        }

        public void EnterBuildMode(BuildingPieceDefinitionSO piece = null)
        {
            if (DrivableVehicle.ActiveDrivenVehicle != null) return;
            EnsureInitialized();
            if (piece != null) _selectedPiece = piece;
            else if (_selectedPiece == null && buildingDatabase != null && buildingDatabase.pieces.Count > 0)
            {
                _selectedPiece = buildingDatabase.pieces[0];
            }

            if (_selectedPiece == null) return;

            _isBuildMode = true;
            RebuildGhost();
            EventBus.Publish(new BuildingModeChangedEvent(true, _selectedPiece.displayName));
        }

        public void ExitBuildMode()
        {
            _isBuildMode = false;
            DestroyGhost();
            EventBus.Publish(new BuildingModeChangedEvent(false, string.Empty));
        }

        public void SelectPiece(BuildingPieceDefinitionSO piece)
        {
            if (piece == null) return;
            _selectedPiece = piece;
            if (_isBuildMode)
            {
                RebuildGhost();
                EventBus.Publish(new BuildingModeChangedEvent(true, _selectedPiece.displayName));
            }
        }

        public void RotatePreview(float degrees = 45f)
        {
            _currentYaw = Mathf.Repeat(_currentYaw + degrees, 360f);
        }

        public void ToggleGridSnap()
        {
            snapToGrid = !snapToGrid;
        }

        public bool CanAfford(BuildingPieceDefinitionSO piece)
        {
            if (piece == null || inventoryController == null) return false;
            EnsureInitialized();
            return _model.CanBuild(piece.pieceId, inventoryController.Model);
        }

        public bool TryConfirmPlacement()
        {
            if (!_isBuildMode || _selectedPiece == null || inventoryController == null || !_isCurrentPlacementValid)
            {
                return false;
            }

            EnsureInitialized();
            var posDto = new Vector3Dto(_currentPreviewPosition.x, _currentPreviewPosition.y, _currentPreviewPosition.z);
            if (!_model.TryPlaceBuilding(_selectedPiece.pieceId, posDto, _currentYaw, _currentLifeNumber, inventoryController.Model, out var record))
            {
                return false;
            }

            SpawnStructureVisual(_selectedPiece, record);
            EventBus.Publish(new StructurePlacedEvent(_selectedPiece.pieceId, _selectedPiece.displayName));
            return true;
        }

        public List<PlacedBuildingRecord> CaptureSnapshot()
        {
            EnsureInitialized();
            return _model.CaptureSnapshot();
        }

        public void RestoreSnapshot(IEnumerable<PlacedBuildingRecord> records)
        {
            EnsureInitialized();
            ClearSpawnedVisuals();
            _model.RestoreSnapshot(records);

            if (buildingDatabase == null) return;
            var list = _model.PlacedBuildings;
            for (int i = 0; i < list.Count; i++)
            {
                var rec = list[i];
                if (buildingDatabase.TryGetPiece(rec.PieceId, out var def))
                {
                    SpawnStructureVisual(def, rec);
                }
            }
        }

        public void MarkAllAsLegacyOnPermadeath()
        {
            EnsureInitialized();
            _model.MarkAllAsLegacyOnPermadeath();
        }

        private void Update()
        {
            if (!_isBuildMode || _selectedPiece == null || _ghostObject == null) return;

            Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();

            Vector3 target = transform.position + forward * placementDistance;
            if (Physics.Raycast(target + Vector3.up * 6f, Vector3.down, out RaycastHit hit, 14f, groundLayerMask, QueryTriggerInteraction.Ignore))
            {
                target.y = hit.point.y;
            }
            else
            {
                target.y = 0f;
            }

            if (snapToGrid && _selectedPiece.snapGridSize > 0.1f)
            {
                float g = _selectedPiece.snapGridSize;
                target.x = Mathf.Round(target.x / g) * g;
                target.z = Mathf.Round(target.z / g) * g;
            }

            _currentPreviewPosition = target;
            _ghostObject.transform.position = target + _selectedPiece.visualOffset;
            _ghostObject.transform.rotation = Quaternion.Euler(0f, _currentYaw, 0f);

            bool hasMaterials = CanAfford(_selectedPiece);
            _isCurrentPlacementValid = hasMaterials && !IsSpotOccupied(target);

            if (_ghostObject.TryGetComponent<Renderer>(out var r))
            {
                r.sharedMaterial = _isCurrentPlacementValid ? _ghostValidMat : _ghostInvalidMat;
            }
        }

        private readonly Collider[] _overlapBuffer = new Collider[16];

        private bool IsSpotOccupied(Vector3 basePosition)
        {
            // The same piece cannot be stacked on itself.
            var placed = _model.PlacedBuildings;
            for (int i = 0; i < placed.Count; i++)
            {
                var r = placed[i];
                if (r.PieceId != _selectedPiece.pieceId) continue;
                var other = new Vector3(r.Position.X, r.Position.Y, r.Position.Z);
                if ((other - basePosition).sqrMagnitude < 0.25f && Mathf.Abs(Mathf.DeltaAngle(r.Yaw, _currentYaw)) < 1f)
                    return true;
            }

            // Solid world objects (trees, rocks, crates, vehicles, NPCs) block the spot; built pieces may touch.
            Vector3 half = _selectedPiece.dimensions * 0.4f;
            Vector3 center = basePosition + _selectedPiece.visualOffset + Vector3.up * 0.2f;
            int hits = Physics.OverlapBoxNonAlloc(center, half, _overlapBuffer,
                Quaternion.Euler(0f, _currentYaw, 0f), ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                var col = _overlapBuffer[i];
                if (col.gameObject == _ghostObject || col.transform.IsChildOf(transform)) continue;
                if (col.GetComponentInParent<BuildablePiece>() != null) continue;
                if (col.GetComponentInParent<Afterfall.Resources.IInteractable>() != null) return true;
            }
            return false;
        }

        private void SpawnStructureVisual(BuildingPieceDefinitionSO def, PlacedBuildingRecord record)
        {
            var go = GameObject.CreatePrimitive(def.pieceType == BuildingPieceType.Campfire ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            go.name = $"Built_{def.pieceId}_{record.InstanceId.Substring(0, Mathf.Min(6, record.InstanceId.Length))}";
            if (placedStructuresRoot != null) go.transform.SetParent(placedStructuresRoot);

            Vector3 basePos = new Vector3(record.Position.X, record.Position.Y, record.Position.Z);
            go.transform.position = basePos + def.visualOffset;
            go.transform.rotation = Quaternion.Euler(0f, record.Yaw, 0f);
            go.transform.localScale = def.dimensions;

            if (!_pieceMaterials.TryGetValue(def.pieceId, out var mat) || mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                SetMatColor(mat, def.defaultColor);
                _pieceMaterials[def.pieceId] = mat;
            }
            go.GetComponent<Renderer>().sharedMaterial = mat;

            var buildable = go.AddComponent<BuildablePiece>();
            buildable.Initialize(_model, record);

            if (def.pieceType == BuildingPieceType.Campfire)
            {
                var lightGo = new GameObject("CampfireLight");
                lightGo.transform.SetParent(go.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.58f, 0.22f);
                light.range = 8f;
                light.intensity = 2.4f;

                var campfire = go.AddComponent<CampfireInteractable>();
                campfire.Configure(record, light);
            }
            else if (def.pieceType == BuildingPieceType.StorageCrate)
            {
                var crate = go.AddComponent<StorageCrateInteractable>();
                crate.Configure(record);
            }

            _spawnedObjects[record.InstanceId] = go;
        }

        private void RebuildGhost()
        {
            DestroyGhost();
            if (_selectedPiece == null) return;

            _ghostObject = GameObject.CreatePrimitive(_selectedPiece.pieceType == BuildingPieceType.Campfire ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            _ghostObject.name = "BuildingGhostPreview";
            _ghostObject.transform.localScale = _selectedPiece.dimensions;
            if (_ghostObject.TryGetComponent<Collider>(out var col)) Destroy(col);
            _ghostObject.GetComponent<Renderer>().sharedMaterial = _ghostValidMat;
        }

        private void DestroyGhost()
        {
            if (_ghostObject != null)
            {
                Destroy(_ghostObject);
                _ghostObject = null;
            }
        }

        private void ClearSpawnedVisuals()
        {
            foreach (var kv in _spawnedObjects)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            _spawnedObjects.Clear();
        }

        private void CreateGhostMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _ghostValidMat = new Material(shader);
            _ghostInvalidMat = new Material(shader);
            SetMatColor(_ghostValidMat, new Color(0.2f, 0.85f, 0.35f, 0.6f));
            SetMatColor(_ghostInvalidMat, new Color(0.9f, 0.2f, 0.2f, 0.6f));
        }

        private static void SetMatColor(Material mat, Color color)
        {
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        }
    }
}
