# AFTERFALL — Servidor Dedicado Autoritativo (Etapa 4)

Backend independente em **ASP.NET Core (.NET 8 LTS)** + **PostgreSQL 16** + **Redis 7**, mantido fora da pasta `Assets/` do Unity para nunca interferir na compilação mobile.

## Arquitetura
- **Tick Rate Autoritativo:** 20 Hz (`AuthoritativeGameLoopService`) com `PeriodicTimer`.
- **Limite por Servidor:** Até **20 jogadores simultâneos** por instância (`ServerInstance.MaxPlayersCap = 20`).
- **Otimização Mobile:** Filtragem por proximidade espacial (`InterestRadiusMeters = 85m`) para reduzir consumo de banda 4G/5G.
- **Anti-Cheat:** Validação autoritativa de velocidade máxima (`18 m/s`), clamping de dano e verificação de fogo amigo por modo e aliança.
- **Modos Suportados:**
  - `SoloLastSurvivor` (offline no cliente + backup em nuvem opcional em `POST /api/backups/solo`)
  - `CompetitiveLawOfSurvival` (PvP até 20 jogadores, saque, alianças temporárias, permadeath)
  - `CooperativeNewHope` (PvE até 20 jogadores, zero fogo amigo, bases compartilhadas)

## Como Rodar Localmente (Docker)
```bash
cd Backend
cp .env.example .env   # edite os valores antes de subir
docker compose up --build
```
Verifique a saúde do servidor:
```bash
curl http://127.0.0.1:8080/api/health
curl http://127.0.0.1:8080/api/servers
```
