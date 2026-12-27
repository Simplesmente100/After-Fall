# AFTERFALL — Sobreviva ao Fim | Relatório da Etapa 5 (Polimento, v1.0 & Release Android)

**Data:** 27 de dezembro de 2026  
**Marco:** Primeira Versão Completa **v1.0** pronta para compilação no Unity 6 LTS (`6000.0.32f1`) e geração de APK/AAB Android.

## 1. O que foi construído na Etapa 5
- **Áudio Procedural & Adaptativo (`Core/AudioModel.cs`, `Audio/IAudioService.cs`, `Audio/ProceduralAudioService.cs`):**
  - Síntese em tempo real via `AudioClip.Create` (vento ambiente em loop, contador Geiger escalado pela intensidade de radiação, coleta, construção, golpe de combate, clique de UI, alerta de evento mundial e som de morte) — zero arquivos `.wav`/`.ogg` ausentes.
  - Volumes Master / SFX / Ambiente e botão Mudo persistidos em `PlayerPrefs` e integrados à UI de Configurações.
  - Descarte completo dos `AudioClip`s criados em runtime dentro de `OnDestroy()`.
- **Economia Cosmética Híbrida Zero Pay-to-Win (`Core/EconomyModel.cs`, `Economy/CosmeticCatalogService.cs`, `UI/CosmeticStoreUI.cs`):**
  - Invariante arquitetural rígido `HasGameplayStatBonus == false` garantindo zero vantagem competitiva.
  - Tokens Cosméticos ganhos por marcos de sobrevivência (sobreviver novos dias) para desbloquear jaquetas e mochilas com aplicação visual imediata no personagem 3D e descarte de materiais clonados em `OnDestroy()`.
- **Otimização Mobile Android & Guarda Térmica (`Core/PerformanceModel.cs`, `Core/ObjectPool.cs`, `World/MobilePerformanceManager.cs`):**
  - `ObjectPool<T>` genérico puro C# para reduzir picos de GC no Android.
  - `PerformanceModel` com janela móvel de FPS e histerese (cooldown de 6 s) ajustando `renderScale` URP, distância de sombras, `lodBias` e `targetFrameRate` entre `BatterySaver / Low / Medium / High`, com badge opcional de FPS/Memória configurável na UI.
- **UI Final — Menu Principal & Menu de Pausa (`UI/MainMenuUI.cs`, `UI/PauseMenuUI.cs`, `SurvivalController.IsPaused`):**
  - Menu Principal pós-apocalíptico (**AFTERFALL — SOBREVIVA AO FIM**) com *Continuar*, *Novo Jogo — Solo*, *Multiplayer (PvP/PvE)*, *Cosméticos*, *Configurações* e *Sair*.
  - Menu de Pausa acessível pelo botão `MENU` no HUD (*Retomar*, *Salvar Agora*, *Cosméticos*, *Gráficos & Áudio*, *Menu Principal*).
  - Pausa limpa do decaimento de sobrevivência (`SurvivalController.IsPaused`) e bloqueio modal de entrada (`MobileInputState.SetModalBlocked`), sem congelar `Time.timeScale`.
- **SaveData v5 & Automação de Release v1.0:**
  - `SaveData` atualizado para `SchemaVersion = 5` (retrocompatível com v1–v4) persistindo `OwnedCosmeticIds`, `EquippedOutfitId`, `EquippedAccentId` e `CosmeticTokens`.
  - `AfterfallProjectValidator.cs`: menu **`Afterfall > 0. Validate Project Health (Pre-Build)`** verificando URP, Android IL2CPP + ARM64 + API 24+, cena em Build Settings e 0 *Missing Scripts*.
  - `AfterfallAndroidBuildTool.cs`: menus **`3. Build Android APK (Debug / Prototype)`** (`Afterfall_v1.0_Debug.apk`) e **`4. Build Android AAB (Google Play Release)`** (`Afterfall_v1.0_Release.aab`), usando exclusivamente `NamedBuildTarget.Android`.
- **Testes Unitários EditMode:**
  - `EconomyAndPerformanceTests.cs` (5 testes NUnit) + `SaveDataTests.cs` atualizado para v5 — total de **29 testes NUnit EditMode** no repositório.

## 2. Auditoria Final v1.0 (Etapas 1 + 2 + 3 + 4 + 5 + Backend)
- **117 arquivos C# Unity + 6 arquivos C# Backend + 5 JSON/.asmdef** auditados.
- **0 erros e 0 avisos.**
- **46/46** pares simétricos de `EventBus.Subscribe/Unsubscribe`.
- Aridade exata verificada: `GameManager.ConfigureReferences` (**15/15**), `MobileHudBinder.Configure` (**29/29**), `MainMenuUI.Configure` (**13/13**), `PauseMenuUI.Configure` (**12/12**).
- `Afterfall.Core` 100% livre de `UnityEngine`/`UnityEditor`; zero APIs obsoletas Unity 2022; zero `dynamic` (100% IL2CPP ARM64 safe); isolamento total de `Backend/` fora de `Assets/`.
