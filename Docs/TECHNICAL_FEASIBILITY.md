# Análise de Viabilidade Técnica — AFTERFALL

## 1. Auditoria do Ambiente Disponível (Box Linux de Desenvolvimento)

Durante a verificação inicial do ambiente de execução onde o código-fonte foi desenvolvido:

| Ferramenta / SDK | Status | Observação |
|---|---|---|
| `git` (2.47.3) | Disponível | Versionamento completo no GitHub |
| `gh` CLI | Disponível | Autenticado em `Simplesmente100/After-Fall` |
| `python3` / `node` | Disponível | Utilizados para auditoria estática de C#, JSON e estrutura |
| Unity 6 LTS Editor | **Não disponível neste servidor** | Compilação de cena binária e APK deve ser feita no PC do usuário com Unity 6 LTS |
| Android SDK / NDK / OpenJDK | **Não disponível neste servidor** | Instalado automaticamente via módulo *Android Build Support* no Unity Hub |
| `.NET SDK / dotnet` | **Não disponível neste servidor** | Testes unitários NUnit foram escritos para o *Unity Test Framework (EditMode)* |

### Estratégia Viável Adotada
Para eliminar qualquer bloqueio na máquina do usuário:
- Todo o código-fonte C#, `Assembly Definitions`, `manifest.json`, `ProjectVersion.txt`, testes NUnit e documentação foram criados com compatibilidade estrita com **Unity 6 LTS (6000.0.x)**.
- Em vez de escrever arquivos YAML binários/frágeis à mão sujeitos a erro de GUID, criamos **3 ferramentas de automação no Unity Editor** (`AfterfallProjectSetup`, `AfterfallPrototypeSceneBuilder`, `AfterfallAndroidBuildTool`) que configuram URP/Android, geram todos os `ScriptableObjects`, materiais e a cena jogável 3D nativa, e compilam o APK em 3 cliques.

---

## 2. Versões e Dependências Oficiais Confirmadas

| Componente | Versão Alvo | Motivo Técnico |
|---|---|---|
| Unity Engine | `6000.0.32f1` (Unity 6.0 LTS) | Suporte LTS, URP 17 otimizado para mobile, GPU Resident Drawer / Instancing |
| Universal Render Pipeline (URP) | `17.0.3` | Pipeline mobile leve, suporte a `renderScale` adaptativo e perfis gráficos |
| Unity Input System | `1.11.2` | Suporte moderno a multi-touch Android + fallback para Editor |
| Unity uGUI | `2.0.0` | Interface touch leve com `CanvasScaler` para diferentes proporções de tela |
| AI Navigation | `2.0.5` | Base preparada para NavMesh de criaturas e NPCs na Etapa 2/3 |
| Unity Test Framework | `1.4.5` | Execução automatizada dos testes unitários `Afterfall.Tests.EditMode` |
| Android Scripting Backend | **IL2CPP + ARM64** | Requisito obrigatório da Google Play e melhor desempenho C# em celulares intermediários |
| Android API mínima | **API 24 (Android 7.0)** | Amplo alcance em aparelhos intermediários e mínimo oficial do Unity 6 |

### Dependências Futuras (Etapa 4 — Multiplayer)
- `com.unity.netcode.gameobjects` + `com.unity.transport` (cliente-servidor autoritativo, 20 jogadores/servidor, tick rate 20 Hz).
- Backend independente em **ASP.NET Core + PostgreSQL + Redis + Docker** em servidores Linux dedicados.
- Mantidos fora do `manifest.json` na Etapa 1 conforme Regra de Qualidade nº 10 (não introduzir complexidade multiplayer antes de consolidar a base de sobrevivência).

---

## 3. Viabilidade e Otimização para Android Intermediário

- **Meta de desempenho:** 30 FPS estáveis em aparelhos intermediários (Snapdragon 6xx/7xx, 4–6 GB RAM) e 60 FPS em aparelhos avançados.
- **Perfis gráficos implementados já na Etapa 1 (`GraphicsSettingsUI`):**
  - **Baixo:** 30 FPS, `renderScale = 0.75`, `lodBias = 0.7`, distância de sombras `20 m`.
  - **Médio:** 30 FPS, `renderScale = 0.90`, `lodBias = 1.0`, distância de sombras `40 m`.
  - **Alto:** 60 FPS, `renderScale = 1.00`, `lodBias = 1.4`, distância de sombras `70 m`.
- **Arquitetura de memória e CPU:**
  - Lógica de domínio desacoplada em `Afterfall.Core` (C# puro, zero alocações desnecessárias em `Update`).
  - `Physics.OverlapSphereNonAlloc` no detector de interações (`PlayerInteractor`) para evitar lixo de Garbage Collection por frame.
  - Sistema de chunks em 3 níveis de simulação (`WorldChunkManager`) preparado para mundo de 2×2 km expansível para 8×8 km+.
