# Relatório da Etapa 2 — Sobrevivência Expandida (AFTERFALL)

## 1. Funcionalidades Implementadas
- **Construção Modular de Abrigos (`BuildingModel`, `BuildingPlacementController`, `BuildablePiece`):**
  - 8 estruturas configuráveis via `BuildingPieceDefinitionSO`: Barraca, Fundação, Parede, Entrada com Portal, Teto, Fogueira, Baú de Suprimentos e Muro Defensivo.
  - Pré-visualização fantasma (*ghost preview*) verde/vermelha, alternância entre encaixe em grade e posicionamento livre, rotação de 45°, validação e consumo de materiais, durabilidade/decaimento/reparo e preservação como vestígio na morte permanente.
  - **Fogueira (`CampfireInteractable`):** cozinha Carne Crua/Peixe Cru, purifica Água Contaminada e irradia calor (+14°C) combatendo hipotermia.
  - **Baú de Suprimentos (`StorageCrateInteractable`):** armazenamento persistente entre saves e vidas.
- **Agricultura (`FarmingModel`, `CropDefinitionSO`, `CropPlot`):**
  - Plantio (Milho e Erva Medicinal), irrigação manual e **irrigação automática por chuva** (`DynamicWeatherManager.IsRaining`), 6 estágios visuais de crescimento, murchamento por seca prolongada, colheita com retorno de sementes e **simulação de crescimento offline** por timestamp UTC ao carregar o save.
- **Criaturas, IA e Combate (`CombatModel`, `CreatureAI`, `PlayerCombatController`, `LootDropInteractable`):**
  - 3 arquétipos: **Cervo Selvagem** (caça com fuga), **Infectado** (hostil, risco de Infecção) e **Mutante Irradiado** (hostil resistente, risco de Hemorragia, drop de Anti-Rad).
  - Máquina de 7 estados (`Idle`, `Patrol`, `Investigate`, `Chase`, `Attack`, `Flee`, `Dead`) com `NavMeshAgent` + fallback seguro sem NavMesh, reação a ruídos de combate (`NoiseEmittedEvent`) e drop de espólios coletáveis.
  - Combate corpo a corpo e à distância (Punhos, Machado de Pedra, Lança de Pedra) com gasto de energia e modificadores por fadiga/fratura.
- **Caça e Pesca (`FishingSpot`):**
  - Caça via animais selvagens com drop de Carne Crua e Couro; pesca no deck do lago exigindo Vara de Pesca ou Lança de Pedra, rendendo Peixe Cru para assar na fogueira.
- **Sistema Médico Expandido (`MedicalSystem` + `SurvivalModel`):**
  - Cortes/Hemorragia, Fraturas (penalidade de movimento e bloqueio de corrida), Infecções (febre + drenagem gradual de saúde), Queimaduras e Intoxicação, com tratamentos dedicados (Bandagem, Tala Improvisada, Antibióticos, Pomada para Queimaduras, Erva Medicinal, Pílula Anti-Rad) e dicas de tratamento no HUD.
- **UI, Coordenação de Inputs e Persistência v2 (`SaveData` SchemaVersion 2):**
  - `BuildingUI` + botões `ATACAR` e `CONSTRUIR`, coordenação de painéis modais em `MobileInputState` / `TouchCameraPad` e salvamento completo de construções, baús, plantações e timestamp UTC.

## 2. Revisão Completa do Código (Etapa 1 + Etapa 2)
Todos os **76 arquivos C#**, **4 `.asmdef`** e **`Packages/manifest.json`** foram auditados em conjunto:
- Verificada integridade de namespaces, tipos únicos (118 tipos), pureza do `Afterfall.Core` (`noEngineReferences: true`), ausência de vazamento de `UnityEditor` no runtime, compatibilidade Unity 6 LTS / IL2CPP e simetria 100% entre `EventBus.Subscribe` e `EventBus.Unsubscribe`.
- **Correções de interferência entre Etapa 1 e Etapa 2 aplicadas durante a revisão:**
  1. **Radiação de Zona vs Clima:** separado `_zoneRadiationExposure` de `_weatherRadiationExposure` em `SurvivalController` para sair de uma `RadiationZone` não zerar radiação de `RadiationStorm` ou `AcidRain`.
  2. **Aura de Calor da Fogueira vs Temperatura Climática:** adicionado `_externalWarmthOffsetCelsius` independente em `SurvivalController`, evitando sobrescrita pelo `DynamicWeatherManager`.
  3. **Colisor de Calor da Fogueira vs `PlayerInteractor`:** adicionada checagem de distância `<= 3.2m` em `CampfireInteractable.CanInteract` para o trigger de calor de 5.5m não disparar interação de longe.
  4. **Bloqueio de Input Modal após Morte Permanente:** `GameManager.StartNewLifeAfterPermadeath` garante `SetModalBlocked(false)` ao iniciar nova vida.
  5. **Desempenho Mobile Android:** cache de `_lastVisualStage` em `CropPlot` e cache de materiais por `pieceId` em `BuildingPlacementController`.
