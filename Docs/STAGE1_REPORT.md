# Relatório da Etapa 0 + Etapa 1 — AFTERFALL

## 1. Funcionalidades Implementadas
- **Configuração Unity 6 LTS + URP + Android**: `ProjectVersion.txt`, `Packages/manifest.json`, `.gitignore`, `.gitattributes`, 4 `Assembly Definitions` e ferramenta `AfterfallProjectSetup` (Landscape, IL2CPP, ARM64, API 24+, URP mobile).
- **Personagem e Câmera em Terceira Pessoa**: movimentação relativa à câmera, corrida com gasto de energia, agachamento, salto, colisão de câmera e alternância preparada para 1ª/3ª pessoa.
- **Controles e HUD Android**: joystick virtual, câmera por arrasto, botões de ação/utilidade, barras de sobrevivência, alertas médicos/radiação, notificações, tela de inventário, tela de crafting, tela de morte permanente e seletor de perfis gráficos (Baixo/Médio/Alto).
- **Sobrevivência Interligada**: Saúde, Fome, Sede, Energia, Sono, Temperatura Corporal, Radiação, Condições Médicas e Morte Permanente com preservação de vestígios no mundo.
- **Mundo 3D, Coleta, Água, Clima e Radiação**: gerador automático de cena jogável 3D (`AfterfallPrototypeSceneBuilder`) com árvores, rochas, frutas, caixas de suprimentos, lago contaminado, zona radioativa industrial, ciclo dia/noite e 7 estados climáticos.
- **Inventário, Crafting e Persistência Local**: controle de peso/slots, consumo de itens, 4 receitas iniciais e salvamento/carregamento local em JSON com auto-save no Android.
- **Builder de APK em 1 Clique**: `AfterfallAndroidBuildTool` gera `Builds/Android/Afterfall_Prototype.apk`.

## 2. Arquivos Criados
Ver árvore completa em `Assets/_Project/Scripts/`, `Assets/_Project/Tests/EditMode/`, `Packages/`, `ProjectSettings/` e `Docs/`.

## 3. Testes Executados
- **Testes Unitários Automatizados escritos (NUnit / Unity EditMode)**:
  - `SurvivalModelTests.cs` (decaimento, desidratação com morte permanente, exposição radioativa e cura com Anti-Rad)
  - `InventoryModelTests.cs` (empilhamento, limite de peso e consumo integrado à sobrevivência)
  - `CraftingModelTests.cs` (consumo de ingredientes, geração do item e rejeição por falta de materiais)
  - `SaveDataTests.cs` (serialização JSON com marcadores de morte permanente)
- **Auditoria Estática executada neste ambiente Linux**: validação de sintaxe estrutural (balanceamento de chaves/parênteses), validação de `manifest.json` e todos os `.asmdef`, checagem de namespaces e ausência de APIs Unity obsoletas.

## 4. Problemas Encontrados e Limitações do Ambiente
- Este servidor Linux não possui **Unity 6 LTS Editor**, **Android SDK/NDK** nem **.NET SDK** instalados; portanto, a compilação final do binário `.apk` e a execução do *Unity Test Runner* precisam ser feitas no computador do usuário com Unity 6 LTS instalado.
- Todas as barreiras de importação/configuração foram mitigadas com os 3 menus de automação em `Afterfall > 1 / 2 / 3`.

## 5. Pendências
- Abrir o projeto no **Unity 6 LTS** com *Android Build Support*, executar os 3 menus `Afterfall > 1, 2 e 3`, rodar os testes no *Unity Test Runner (EditMode)* e testar o APK `Afterfall_Prototype.apk` em um aparelho Android real.

## 6. Próxima Etapa (Etapa 2 — Sobrevivência Expandida)
- Sistema modular de construção de abrigos (posicionamento, rotação, encaixe, consumo de materiais e durabilidade).
- Agricultura com preparo de solo, plantio, irrigação e crescimento offline.
- Criaturas selvagens e mutantes com máquina de estados (IA) usando `com.unity.ai.navigation`.
- Combate básico e expansão do sistema médico (cortes, fraturas, infecções e tratamentos).
