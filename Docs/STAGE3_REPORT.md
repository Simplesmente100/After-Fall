# Relatório da Etapa 3 — Mundo Avançado (AFTERFALL)

## 1. Funcionalidades Implementadas
- **Energia Elétrica e Árvore Tecnológica (`Electricity/`, `Core/ElectricityModel.cs`, `Core/TechTreeModel.cs`):**
  - `PowerGridModel` (C# puro): geradores a combustível, painéis solares escalados por `DayNightCycle.SunlightFactor` e cobertura de nuvens do `DynamicWeatherManager`, bancos de baterias (carga/descarga) e corte de carga por prioridade (*priority load shedding*).
  - `PowerNode` (`IPowerNode` + `IInteractable`) e `PowerGridManager` controlando equipamentos energizados (ex.: Holofote da Base e Purificador Elétrico).
  - `TechTreeModel`, `TechTreeController` e `TechTreeUI`: progressão em 4 níveis (Primitivo → Sucata/Mecânica → Energia Elétrica → Sobrevivência Avançada), mantendo receitas/estruturas das Etapas 1 e 2 desbloqueadas por padrão.
- **Veículos (`Vehicles/`, `Core/VehicleModel.cs`):**
  - `VehicleDefinitionSO`, `VehicleModel` e `DrivableVehicle` (`IVehicle` + `IDamageable` + `IInteractable`): caminhonete abandonada reparável com Sucata, abastecível com Galão de Combustível e dirigível via `VirtualJoystick` + `TouchCameraPad`.
  - Transição limpa entre Jogador ↔ Veículo ↔ Câmera ↔ Morte Permanente com saída segura por raycast no terreno e bloqueio automático de Combate e Modo Construção enquanto dirige.
- **NPCs, Comunidades e Eventos Mundiais (`AI/CommunityManager.cs`, `AI/SurvivorNpcAI.cs`, `Events/`, `UI/TradeUI.cs`):**
  - `CommunityModel`: reputação por facção (-100 a +100), 5 posturas (`Hostile`, `Suspicious`, `Neutral`, `Friendly`, `Allied`) e preços ajustados por postura.
  - `SurvivorNpcAI` (Mercador Elias): abre `TradeUI` quando neutro/amigável e retalia reduzindo reputação se atacado.
  - `WorldEventManager` + `WorldEventSite` (`IWorldEvent`): eventos dinâmicos periódicos (Queda de Helicóptero, Suprimento Militar, Comboio Abandonado, Transmissão de Rádio) com alertas no HUD e espólios raros.
- **Biomas Procedurais e Chunks (`World/BiomeGenerator.cs`, `Core/BiomeModel.cs`, `World/WorldChunkManager.cs`):**
  - Atribuição determinística por semente de 6 biomas (Floresta Morta, Zona Rural, Cidade Abandonada, Ruínas Industriais, Ermo Árido, Pântano Irradiado) com temperatura e radiação de base isoladas em `SurvivalController`.
- **Persistência v3 (`SaveData` SchemaVersion 3):**
  - Salva e restaura nós elétricos, tecnologias desbloqueadas, veículos, reputação de facções e eventos mundiais ativos mantendo retrocompatibilidade com saves v1/v2.

## 2. Revisão Redobrada de Todo o Código (Etapas 1 + 2 + 3)
Auditoria integral em **98 arquivos C#**, **4 `.asmdef`** e **`Packages/manifest.json`** (159 tipos):
- **0 erros e 0 avisos** após correções.
- **Bugs/interferências detectados e corrigidos preventivamente:**
  1. **Conflito de `ConsumeInteract()` entre `PlayerInteractor` (Etapa 1) e `DrivableVehicle` (Etapa 3):** `PlayerInteractor.Update` agora cede imediatamente quando `DrivableVehicle.ActiveDrivenVehicle != null`, evitando que interações com recursos próximos impeçam a saída do veículo.
  2. **Isolamento térmico/radioativo de Biomas vs Clima vs Zona vs Fogueira:** `SurvivalController` soma `_biomeTemperatureOffsetCelsius` e `_biomeRadiationExposure` em canais independentes.
  3. **Bloqueio de Combate e Construção ao dirigir:** `PlayerCombatController`, `BuildingPlacementController` e `MobileHudBinder` verificam `DrivableVehicle.ActiveDrivenVehicle != null`.
  4. **Fechamento seguro de `TradeUI` na Morte Permanente:** assinatura simétrica de `PlayerDiedEvent` fecha a tela de comércio automaticamente.
  5. **Higiene de GPU Android:** cache de `_beaconMaterial` em `WorldEventManager` com descarte em `OnDestroy`.
