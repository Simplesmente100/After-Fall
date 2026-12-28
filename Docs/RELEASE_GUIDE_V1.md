# AFTERFALL — Sobreviva ao Fim | Guia Definitivo de Compilação & Release v1.0

Este guia explica passo a passo como abrir o projeto no **Unity 6 LTS** no seu PC, validar o projeto, rodar os testes unitários, gerar o **APK/AAB Android** e (opcionalmente) subir o servidor dedicado multiplayer.

## Pré-requisitos
1. **Unity Hub** + **Unity 6 LTS (`6000.0.32f1` ou superior da linha `6000.0.x`)** com o módulo **Android Build Support** (Android SDK & NDK Tools + OpenJDK) instalado.
2. *(Opcional para Multiplayer Online)* **Docker Desktop** para subir o servidor dedicado em `Backend/`.

---

## Passo 1 — Clonar e Abrir no Unity 6 LTS
```bash
git clone https://github.com/Simplesmente100/After-Fall.git
```
1. Abra o **Unity Hub** → clique em **Add > Add project from disk** e selecione a pasta `After-Fall`.
2. Abra o projeto no **Unity 6 LTS** e aguarde a importação inicial dos pacotes URP e Input System.

---

## Passo 2 — Executar os Menus de Automação (`Afterfall > 1 -> 2 -> 0`)
No menu superior do Unity Editor:
1. **`Afterfall > 1. Create Prototype Assets & Configure Android URP`**  
   Configura o URP mobile, define Android **IL2CPP + ARM64 + Landscape + API 24+** e gera todos os ScriptableObjects de itens, receitas e construções.
2. **`Afterfall > 2. Generate Playable Prototype Scene & Assets`**  
   Gera e registra a cena completa v1.0 (`Assets/_Project/Scenes/Prototype_Sandbox.unity`) com todos os sistemas das Etapas 1 a 5 conectados.
3. **`Afterfall > 0. Validate Project Health (Pre-Build)`**  
   Confirma URP, Android IL2CPP/ARM64, cena em Build Settings e **0 Missing Scripts**.

---

## Passo 3 — Rodar os 29 Testes Unitários (EditMode)
1. No Unity Editor, abra **`Window > General > Test Runner`**.
2. Selecione a aba **EditMode** e clique em **Run All**.
3. Todos os **29 testes** (`SurvivalModel`, `Inventory`, `Crafting`, `Building`, `Farming`, `Combat`, `Electricity`, `TechTree`, `Vehicle`, `Community`, `WorldEvents`, `Biomes`, `Multiplayer`, `Economy`, `Performance`, `ObjectPool` e `SaveData v5`) devem passar em verde.

---

## Passo 4 — Testar no Editor ou Gerar Build Android (APK / AAB)
- **Testar no Unity Editor:** pressione **Play** — o Menu Principal (**AFTERFALL — SOBREVIVA AO FIM**) abrirá automaticamente. Controles desktop de teste: `WASD` (mover), `Mouse Direito` (câmera), `E` (interagir/dirigir/negociar), `F` (atacar).
- **Gerar APK Android para testar no celular:**  
  Execute **`Afterfall > 3. Build Android APK (Debug / Prototype)`** → gera `Builds/Android/Afterfall_v1.0_Debug.apk`.
- **Gerar AAB Release para Google Play:**  
  Execute **`Afterfall > 4. Build Android AAB (Google Play Release)`** → gera `Builds/Android/Afterfall_v1.0_Release.aab`.

---

## Passo 5 — *(Opcional)* Rodar o Servidor Dedicado Multiplayer
```bash
cd Backend
cp .env.example .env   # edite os valores antes de subir
docker compose up --build
```
Verifique se o servidor está online:
```bash
curl http://127.0.0.1:8080/api/health
curl http://127.0.0.1:8080/api/servers
```
Dentro do jogo, abra **MULTI** no HUD (ou **MULTIPLAYER** no Menu Principal) e conecte-se ao modo **Competitivo PvP** ou **Cooperativo PvE** (até 20 jogadores/servidor a 20 Hz).
