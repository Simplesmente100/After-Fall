# AFTERFALL — Sobreviva ao Fim | Relatório da Etapa 4 (Multiplayer)

**Data:** 27 de dezembro de 2026  
**Escopo:** Core Multiplayer (3 Modos), Cliente Autoritativo Unity 6 LTS (IL2CPP-safe), Servidor Dedicado ASP.NET Core (.NET 8 + PostgreSQL 16 + Redis 7 + Docker), Proteção Offline de Base, SaveData v4 e Auditoria Redobrada (Etapas 1 + 2 + 3 + 4).

## 1. O que foi construído
- **Core Multiplayer Puro (`Assets/_Project/Scripts/Core/MultiplayerModel.cs` — `noEngineReferences: true`):**
  - Suporte completo aos 3 modos oficiais: `SoloLastSurvivor` (offline + backup em nuvem opcional), `CompetitiveLawOfSurvival` (PvP até 20 jogadores, saque, alianças temporárias, permadeath) e `CooperativeNewHope` (PvE até 20 jogadores, zero fogo amigo, estruturas compartilhadas).
  - `MultiplayerRulesEngine`: limite rígido de 20 jogadores/servidor, tick rate 20 Hz, validação anti-cheat de velocidade máxima (`18 m/s`), regras de fogo amigo/alianças e janela de proteção de base offline (`30 min` padrão).
  - `ProximityInterestManager`: filtragem espacial por raio de interesse (`85 m`) para economia de banda mobile.
  - DTOs de rede compatíveis simultaneamente com `JsonUtility` (Unity IL2CPP) e `System.Text.Json` (`IncludeFields = true`).
- **Cliente Autoritativo Unity (`Assets/_Project/Scripts/Multiplayer/`, `Building/`, `UI/`):**
  - `IMultiplayerService` expandido (100% retrocompatível com `OfflineMultiplayerService`).
  - `AuthoritativeMultiplayerService`: `UnityWebRequest` (REST) + `ClientWebSocket` com `CancellationTokenSource`, fila thread-safe `ConcurrentQueue<WorldStateSnapshotDto>` despachada na main thread, reconexão com backoff exponencial e limpeza limpa em `Dispose()`/`OnDestroy()`/`OnApplicationQuit()`.
  - `RemotePlayerAvatar` + `MultiplayerSessionController`: pooling de avatares remotos com interpolação suave, roteamento de dano via `IDamageable` respeitando `MultiplayerRulesEngine.CanDamagePlayer`, e envio de snapshots a 20 Hz.
  - `OfflineBaseProtectionBridge` integrado a `BuildablePiece.ApplyDamage` sem afetar o modo Solo.
  - `MultiplayerUI`: overlay mobile com seletor de modos, navegador de servidores (`X/20`), gerenciamento de aliança e botão de Backup em Nuvem (Solo), integrado ao `MobileHudBinder`, `SurvivalHUD` e `AfterfallPrototypeSceneBuilder`.
- **Servidor Dedicado Independente (`Backend/` — fora de `Assets/`):**
  - `Backend/Afterfall.Server/` (.NET 8 LTS, `Npgsql 8.0.5`, `StackExchange.Redis 2.8.16`, `Microsoft.AspNetCore.Authentication.JwtBearer 8.0.11`).
  - REST API (`/api/health`, `/api/auth/register`, `/api/auth/login`, `/api/servers`, `/api/matchmaking/join`, `/api/seasons/leaderboard`, `/api/backups/solo`) + WebSocket `/ws/game/{serverId}`.
  - `AuthoritativeGameLoopService` (20 Hz `PeriodicTimer`), `AuthService` (PBKDF2 SHA-256 + JWT), `ServerRegistryService`, `CloudBackupService`.
  - `Backend/Database/init.sql` (PostgreSQL 16), `Backend/Dockerfile`, `Backend/docker-compose.yml` (API + PostgreSQL 16 + Redis 7) e `Backend/README.md`.
- **Persistência v4 & Testes:**
  - `SaveData` atualizado para `SchemaVersion = 4` (retrocompatível com v1/v2/v3) adicionando `LastServerId`, `AllianceId` e `LastCloudBackupUtcTicks`.
  - `MultiplayerModelTests.cs` (6 testes NUnit EditMode) + `SaveDataTests.cs` atualizado para v4.

## 2. Auditoria Redobrada (Etapas 1 + 2 + 3 + 4 + Backend)
- **105 arquivos C# Unity + 6 arquivos C# Backend + 5 JSON/.asmdef** auditados.
- **Problemas detectados e corrigidos durante a auditoria:**
  1. `SurvivalHUD.cs`, `GameManager.cs` e `AfterfallPrototypeSceneBuilder.cs` tiveram truncamento detectado pelo balanceador de chaves (`brace=2/3`) durante o patch inicial — restaurados integralmente do `HEAD` e repatchados sobre os arquivos completos (212, 317 e 847 linhas).
  2. Parâmetro `persistence` em `GameManager.ConfigureReferences` alinhado exatamente entre definição e chamada (14/14 argumentos).
  3. `Mode =` duplicado no inicializador de `SaveData` em `GameManager.SaveCurrentWorld` eliminado antes da escrita.
- **Resultado final:** **0 erros, 0 avisos**, 35/35 pares simétricos de `EventBus.Subscribe/Unsubscribe`, 100% isolamento entre `Backend/` e `Assets/`.
