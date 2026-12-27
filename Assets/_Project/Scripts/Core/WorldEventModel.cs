using System;
using System.Collections.Generic;

namespace Afterfall.Core
{
    public enum WorldEventType
    {
        HelicopterCrash = 0,
        MilitarySupplyDrop = 1,
        AbandonedConvoy = 2,
        EmergencyRadioBroadcast = 3
    }

    [Serializable]
    public sealed class WorldEventRecord
    {
        public string EventId;
        public WorldEventType EventType;
        public string Title;
        public string RadioMessage;
        public Vector3Dto Position;
        public float RemainingSeconds = 300f;
        public bool IsActive = true;
        public bool IsLooted;
    }

    /// <summary>
    /// Pure C# dynamic world event scheduler & expiration tracker.
    /// </summary>
    public sealed class WorldEventModel
    {
        private readonly List<WorldEventRecord> _events = new List<WorldEventRecord>();

        public IReadOnlyList<WorldEventRecord> Events => _events;

        public WorldEventRecord TriggerEvent(WorldEventType type, Vector3Dto position, float durationSeconds = 300f)
        {
            string title;
            string radio;
            switch (type)
            {
                case WorldEventType.HelicopterCrash:
                    title = "Queda de Helicóptero";
                    radio = "RÁDIO: Helicóptero militar caiu nas proximidades! Suprimentos de alto valor detectados.";
                    break;
                case WorldEventType.MilitarySupplyDrop:
                    title = "Suprimento Militar";
                    radio = "RÁDIO: Cápsula de suprimentos militares pousou no setor.";
                    break;
                case WorldEventType.AbandonedConvoy:
                    title = "Comboio Abandonado";
                    radio = "RÁDIO: Comboio de evacuação avistado com combustível e eletrônicos.";
                    break;
                default:
                    title = "Transmissão de Emergência";
                    radio = "RÁDIO: Sinal de emergência ativo — coordenadas enviadas ao sobrevivente.";
                    break;
            }

            var rec = new WorldEventRecord
            {
                EventId = Guid.NewGuid().ToString("N"),
                EventType = type,
                Title = title,
                RadioMessage = radio,
                Position = position,
                RemainingSeconds = Math.Max(30f, durationSeconds),
                IsActive = true,
                IsLooted = false
            };

            _events.Add(rec);
            return rec;
        }

        public List<string> Tick(float deltaSeconds)
        {
            var expired = new List<string>();
            if (deltaSeconds <= 0f) return expired;

            for (int i = _events.Count - 1; i >= 0; i--)
            {
                var e = _events[i];
                if (!e.IsActive) continue;
                e.RemainingSeconds -= deltaSeconds;
                if (e.RemainingSeconds <= 0f)
                {
                    e.IsActive = false;
                    expired.Add(e.EventId);
                    _events.RemoveAt(i);
                }
            }
            return expired;
        }

        public bool MarkLooted(string eventId)
        {
            for (int i = 0; i < _events.Count; i++)
            {
                if (_events[i].EventId == eventId)
                {
                    _events[i].IsLooted = true;
                    _events[i].IsActive = false;
                    return true;
                }
            }
            return false;
        }

        public List<WorldEventRecord> CaptureSnapshot()
        {
            var copy = new List<WorldEventRecord>(_events.Count);
            for (int i = 0; i < _events.Count; i++)
            {
                var e = _events[i];
                if (!e.IsActive) continue;
                copy.Add(new WorldEventRecord
                {
                    EventId = e.EventId,
                    EventType = e.EventType,
                    Title = e.Title,
                    RadioMessage = e.RadioMessage,
                    Position = e.Position,
                    RemainingSeconds = e.RemainingSeconds,
                    IsActive = e.IsActive,
                    IsLooted = e.IsLooted
                });
            }
            return copy;
        }

        public void RestoreSnapshot(IEnumerable<WorldEventRecord> saved)
        {
            _events.Clear();
            if (saved == null) return;
            foreach (var e in saved)
            {
                if (e != null && e.IsActive && e.RemainingSeconds > 0f) _events.Add(e);
            }
        }
    }
}
