using System.Collections.Generic;
using UnityEngine;
using Afterfall.Core;

namespace Afterfall.Events
{
    /// <summary>
    /// Periodically triggers dynamic world events and spawns interactive WorldEventSites with radio alerts.
    /// </summary>
    public sealed class WorldEventManager : MonoBehaviour
    {
        [SerializeField] private float eventIntervalSeconds = 240f;
        [SerializeField] private float spawnRadiusMeters = 32f;
        [SerializeField] private Transform playerTransform;

        private readonly WorldEventModel _model = new WorldEventModel();
        private readonly Dictionary<string, GameObject> _spawnedSites = new Dictionary<string, GameObject>();
        private Material _beaconMaterial;
        private float _timer;
        private int _nextEventIndex;

        public WorldEventModel Model => _model;

        public void Configure(Transform player)
        {
            playerTransform = player;
        }

        private void Awake()
        {
            ServiceLocator.Register(this);
        }

        private void OnDestroy()
        {
            if (_beaconMaterial != null) Destroy(_beaconMaterial);
        }

        private void Update()
        {
            var expired = _model.Tick(Time.deltaTime);
            for (int i = 0; i < expired.Count; i++)
            {
                if (_spawnedSites.TryGetValue(expired[i], out var go))
                {
                    if (go != null) Destroy(go);
                    _spawnedSites.Remove(expired[i]);
                }
            }

            _timer += Time.deltaTime;
            if (_timer >= eventIntervalSeconds)
            {
                _timer = 0f;
                TriggerNextDynamicEvent();
            }
        }

        public void TriggerNextDynamicEvent()
        {
            WorldEventType type = (WorldEventType)(_nextEventIndex % 4);
            _nextEventIndex++;

            Vector3 origin = playerTransform != null ? playerTransform.position : Vector3.zero;
            Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(14f, spawnRadiusMeters);
            Vector3 spawnPos = new Vector3(origin.x + offset.x, 0.6f, origin.z + offset.y);

            var record = _model.TriggerEvent(type, new Vector3Dto(spawnPos.x, spawnPos.y, spawnPos.z), 300f);
            SpawnEventSite(record);
            EventBus.Publish(new WorldEventTriggeredEvent(record.Title, record.RadioMessage));
        }

        public List<WorldEventRecord> CaptureSnapshot() => _model.CaptureSnapshot();

        public void RestoreSnapshot(IEnumerable<WorldEventRecord> saved)
        {
            foreach (var kv in _spawnedSites)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            _spawnedSites.Clear();

            _model.RestoreSnapshot(saved);
            for (int i = 0; i < _model.Events.Count; i++)
            {
                SpawnEventSite(_model.Events[i]);
            }
        }

        private void SpawnEventSite(WorldEventRecord record)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = $"WorldEvent_{record.EventType}";
            go.transform.position = new Vector3(record.Position.X, record.Position.Y, record.Position.Z);
            go.transform.localScale = new Vector3(2.2f, 1.2f, 2.2f);
            go.GetComponent<Collider>().isTrigger = true;

            if (_beaconMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _beaconMaterial = new Material(shader);
                Color beaconColor = new Color(0.88f, 0.36f, 0.14f);
                if (_beaconMaterial.HasProperty("_BaseColor")) _beaconMaterial.SetColor("_BaseColor", beaconColor);
                if (_beaconMaterial.HasProperty("_Color")) _beaconMaterial.SetColor("_Color", beaconColor);
            }
            go.GetComponent<Renderer>().sharedMaterial = _beaconMaterial;

            var site = go.AddComponent<WorldEventSite>();
            site.Initialize(_model, record);
            _spawnedSites[record.EventId] = go;
        }
    }
}
