# AFTERFALL — Sobreviva ao Fim

Jogo 3D de sobrevivência pós-apocalíptica em mundo aberto para **Android**, desenvolvido em **Unity 6 LTS (C# + URP)** com arquitetura modular preparada para três modos oficiais:

1. **Solo — Último Sobrevivente** (mundo persistente individual com morte permanente)
2. **Competitivo — Lei da Sobrevivência** (PvP até 20 jogadores, Etapa 4)
3. **Cooperativo — Nova Esperança** (comunidades até 20 jogadores, Etapa 4)

---

## Estado Atual — Etapas 0, 1, 2 e 3 (Mundo Avançado)

Este repositório contém a fundação completa do projeto Unity 6 LTS + URP e o código-fonte funcional do **Protótipo Jogável da Etapa 1**:

- **Personagem em terceira pessoa** (`ThirdPersonController`) com caminhada, corrida (consumo de energia), agachamento, salto e alternância preparada para 1ª/3ª pessoa (`ThirdPersonCamera`).
- **Controles Android (Landscape)**: joystick virtual (`VirtualJoystick`), câmera por arrasto na tela (`TouchCameraPad`), botões táteis (Correr, Agachar, Pular, Interagir, Mochila, Craft, Salvar, Gráficos, 1ª/3ª Pessoa) e suporte a teclado/mouse no Unity Editor.
- **Sobrevivência interligada**: Saúde, Fome, Sede, Energia, Sono, Temperatura Corporal, Radiação, Condições Médicas (Desidratação, Hipotermia, Hipertermia, Intoxicação Radioativa, Hemorragia) e **Morte Permanente** com preservação de vestígios no mundo.
- **Coleta de recursos e água**: árvores (Madeira), rochas (Pedra), arbustos (Frutas Silvestres), caixas abandonadas (Sucata, Bandagens, Água, Pílulas Anti-Rad) e fonte de água (`WaterSource`).
- **Inventário com limite de peso e slots** + consumo de alimentos, água e medicamentos.
- **Crafting inicial**: Machado de Pedra, Kit de Fogueira, Bandagem Improvisada e Purificação de Água.
- **Clima dinâmico, ciclo dia/noite e zona de radiação**.
- **Salvamento local em JSON** (`JsonSaveManager`) com auto-save ao pausar/sair no Android.
- **Perfis gráficos Android** (Baixo / Médio / Alto) com controle de FPS (30/60), `renderScale` URP, LOD e distância de sombras.
- **Automação no Unity Editor** em 3 cliques para configurar URP/Android, gerar a cena jogável 3D completa e compilar o **APK Android**.

---

## Pré-requisitos no seu Computador (para gerar o APK)

1. **Unity Hub** + **Unity 6 LTS** (`6000.0.32f1` ou qualquer patch `6000.0.x LTS`).
2. Módulo **Android Build Support** instalado junto com o Unity 6 LTS (incluindo **Android SDK & NDK Tools** e **OpenJDK** marcados no Unity Hub).
3. Git instalado para clonar o repositório.

---

## Como Abrir, Testar e Compilar o APK Android (Passo a Passo)

1. **Clone o repositório:**
   ```bash
   git clone https://github.com/Simplesmente100/After-Fall.git
   ```
2. **Abra no Unity Hub:**
   - Clique em **Add → Add project from disk** e selecione a pasta `After-Fall`.
   - Abra o projeto com **Unity 6 LTS** e aguarde a importação inicial dos pacotes URP e Input System.
3. **Configure URP e Android (1 clique):**
   - No menu superior do Unity, clique em:
     `Afterfall > 1. Configure Project & URP for Android`
   - Isso cria e vincula o pipeline URP mobile, define orientação **Landscape**, backend **IL2CPP**, arquitetura **ARM64** e **Android API 24+**.
4. **Gere a Cena Jogável 3D e os Assets (1 clique):**
   - Clique em:
     `Afterfall > 2. Generate Playable Prototype Scene & Assets`
   - Isso cria todos os `ScriptableObjects` (10 itens, 4 receitas, configuração de sobrevivência), materiais URP, a cena `Assets/_Project/Scenes/Prototype_Sandbox.unity` e a adiciona ao Build Settings.
5. **Teste no Unity Editor (opcional):**
   - Pressione **Play**.
   - Controles no Editor: `WASD` movimentação, `Shift` corrida, `C` agachar, `Espaço` pular, `Botão Direito + Mouse` câmera, `E` interagir/coletar (ou clique diretamente nos controles touch na tela).
6. **Execute os Testes Unitários (opcional):**
   - Abra `Window > General > Test Runner > EditMode` e clique em **Run All**.
7. **Compile o APK Android (1 clique):**
   - Clique em:
     `Afterfall > 3. Build Android APK (Prototype)`
   - O arquivo instalável será gerado em:
     `Builds/Android/Afterfall_Prototype.apk`
   - Transfira o APK para seu aparelho Android e instale.

---

## Documentação do Projeto

- [Roadmap e checklist de validação](Docs/ROADMAP.md)
- [Análise de Viabilidade Técnica e Ambiente](Docs/TECHNICAL_FEASIBILITY.md)
- [Arquitetura Modular e Roadmap](Docs/ARCHITECTURE.md)
- [Relatório da Etapa 0 + Etapa 1](Docs/STAGE1_REPORT.md)
- [Relatório da Etapa 2 (Sobrevivência Expandida)](Docs/STAGE2_REPORT.md)
- [Relatório da Etapa 3 (Mundo Avançado)](Docs/STAGE3_REPORT.md)

## Etapa 5 — Polimento & Release v1.0 (Concluída)
- **Áudio Procedural** (`AudioClip.Create`: vento, contador Geiger, coleta, construção, combate, alertas e UI) sem dependências externas.
- **Economia Cosmética 100% Visual (Zero Pay-to-Win)** com armário mobile e aplicação em tempo real no sobrevivente.
- **Guarda Térmica Adaptativa Android** (`MobilePerformanceManager` + `ObjectPool<T>`) + badge opcional de FPS/RAM.
- **Menu Principal & Menu de Pausa** com suspensão limpa do decaimento de sobrevivência.
- **Automação v1.0:** Validador Pré-Build (`Menu 0`) + Build **APK Debug** (`Menu 3`) e **AAB Google Play Release** (`Menu 4`).
- Guia completo de compilação: `Docs/RELEASE_GUIDE_V1.md` | Relatório: `Docs/STAGE5_REPORT.md`.
