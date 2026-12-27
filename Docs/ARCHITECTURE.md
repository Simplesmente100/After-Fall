# Arquitetura Modular — AFTERFALL

## 1. Visão Geral em Camadas (Assembly Definitions)

O projeto evita scripts monolíticos e dependências circulares separando o código em 4 assemblies Unity:

1. **`Afterfall.Core`** (`noEngineReferences: true`):
   - Modelos puros em C#, totalmente independentes da engine Unity.
   - Contém: `SurvivalModel`, `InventoryModel`, `CraftingModel`, `SaveData`, `EventBus`, `ServiceLocator`, `GameMode`, `ItemData`, `CoreEvents`.
   - 100% testável via testes unitários rápidos e reaproveitável em um futuro servidor autoritativo .NET.
2. **`Afterfall.Runtime`** (referencia `Afterfall.Core`, `UnityEngine.UI`, `Unity.InputSystem`, URP):
   - `MonoBehaviours`, `ScriptableObjects`, controles Android, HUD, mundo, clima, radiação e persistência JSON.
3. **`Afterfall.Editor`** (apenas Editor):
   - Automação de configuração Android/URP, geração da cena jogável 3D e compilação de APK.
4. **`Afterfall.Tests.EditMode`** (apenas Editor / NUnit):
   - Testes unitários automatizados dos sistemas de sobrevivência, inventário, crafting e persistência.

---

## 2. Organização dos 22 Módulos Oficiais (`Assets/_Project/Scripts/`)

| Módulo | Status Etapa 1 | Responsabilidade |
|---|---|---|
| `Core` | Implementado | Modelos puros, eventos, enums, ServiceLocator |
| `Bootstrap` | Implementado | `GameManager` (ciclo de vida, auto-save, morte permanente) |
| `Player` | Implementado | `ThirdPersonController`, `ThirdPersonCamera`, `MobileInputState`, `PlayerInteractor` |
| `Survival` | Implementado | `SurvivalConfigSO`, `SurvivalController` (Saúde, Fome, Sede, Energia, Sono, Temp., Radiação) |
| `Resources` | Implementado | `IInteractable`, `ResourceNode` (coleta + respawn), `WaterSource` |
| `Inventory` | Implementado | `ItemDefinitionSO`, `ItemDatabaseSO`, `InventoryController` (peso + slots + consumo) |
| `Crafting` | Implementado | `CraftingRecipeSO`, `CraftingController` |
| `World` | Implementado | `DayNightCycle`, `WorldChunkManager` (3 níveis de simulação) |
| `Weather` | Implementado | `DynamicWeatherManager` (7 estados climáticos afetando temp./neblina/radiação) |
| `Radiation` | Implementado | `RadiationZone` (exposição progressiva por área) |
| `Medical` | Implementado | `MedicalSystem` (condições médicas e tratamentos) |
| `Persistence` | Implementado | `JsonSaveManager` (salvamento local + marcadores de morte permanente) |
| `Multiplayer` | Contrato + Offline | `IMultiplayerService`, `OfflineMultiplayerService` (pronto para Netcode na Etapa 4) |
| `UI` | Implementado | `VirtualJoystick`, `TouchCameraPad`, `SurvivalHUD`, `InventoryUI`, `CraftingUI`, `DeathScreenUI`, `GraphicsSettingsUI`, `MobileHudBinder` |
| `Building` | Implementado (Etapa 2) | `BuildingModel`, `BuildingPlacementController`, `BuildablePiece`, `CampfireInteractable`, `StorageCrateInteractable` |
| `Farming` | Implementado (Etapa 2) | `FarmingModel`, `CropDefinitionSO`, `CropPlot` (crescimento offline + chuva) |
| `Electricity` | Implementado (Etapa 3) | `PowerGridModel`, `PowerGridManager`, `PowerNode`, `TechTreeModel`, `TechTreeController` |
| `AI` | Implementado (Etapa 2) | `CreatureDefinitionSO`, `CreatureAI` (máquina de 7 estados + NavMesh/fallback) |
| `Combat` | Implementado (Etapa 2) | `CombatModel`, `PlayerCombatController`, `LootDropInteractable` |
| `Vehicles` | Implementado (Etapa 3) | `VehicleModel`, `VehicleDefinitionSO`, `DrivableVehicle` (reparo, combustível, direção) |
| `Economy` | Contrato (Etapa 5) | `ICosmeticCatalog` (estritamente cosmético) |
| `Events` | Implementado (Etapa 3) | `WorldEventModel`, `WorldEventManager`, `WorldEventSite` (alertas de rádio) |
| `Audio` | Contrato (Etapa 2/5) | `IAudioService` |

---

## 3. Fluxo de Dados e Desacoplamento

- **Entrada (`MobileInputState`)** recebe toques do `VirtualJoystick`, `TouchCameraPad` e botões do HUD (ou teclado/mouse no Editor).
- **Simulação (`SurvivalModel` / `InventoryModel` / `CraftingModel`)** executa regras em C# puro e notifica mudanças via `EventBus`.
- **Interface (`SurvivalHUD`, `InventoryUI`, `CraftingUI`, `DeathScreenUI`)** apenas assina eventos do `EventBus` — zero acoplamento circular com lógica de jogo.
- **Morte Permanente (`GameManager` + `JsonSaveManager`)**: ao morrer, registra um `LegacyDeathMarker` no `SaveData`, instancia um marco visual no local da morte, limpa o inventário do personagem e inicia uma nova vida preservando o mundo.

---

## 4. Roadmap das 6 Etapas

- **Etapa 0 — Fundação:** Concluída.
- **Etapa 1 — Protótipo Jogável:** Concluída (código-fonte + gerador de cena 3D + builder de APK).
- **Etapa 2 — Sobrevivência Expandida:** Concluída. Construção modular de abrigos, agricultura com crescimento offline, caça/pesca, IA de criaturas (máquina de estados), combate corpo a corpo/distância e sistema médico completo.
- **Etapa 3 — Mundo Avançado:** Concluída. Geração procedural de biomas/cidades em chunks 2×2 km → 8×8 km, energia elétrica, árvore tecnológica, veículos reparáveis, NPCs/comunidades e eventos mundiais.
- **Etapa 4 — Multiplayer:** Servidor autoritativo (Unity Netcode + ASP.NET Core + PostgreSQL + Redis + Docker), modos Competitivo e Cooperativo (até 20 jogadores, 20 Hz).
- **Etapa 5 — Lançamento:** Otimização avançada (Addressables, GPU Instancing, Occlusion Culling), áudio completo, balanceamento, loja cosmética sem pay-to-win e testes em aparelhos Android reais.
