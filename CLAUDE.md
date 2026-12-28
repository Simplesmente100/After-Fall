# AFTERFALL — regras do projeto

- Unity 6 (C# 9, URP, Input System), Android IL2CPP/ARM64. Backend .NET 8 em `Backend/`.
- `Assets/_Project/Scripts/Core` não usa UnityEngine (asmdef `noEngineReferences`).
- Textos para o jogador em português (Brasil).
- Trabalhar em branch próprio; não enviar direto para `main`.
- Nunca afirmar que algo compila ou funciona sem ter compilado/testado.
- A cena é gerada pelo menu `Afterfall > 2`; mudanças de cena vão no `AfterfallPrototypeSceneBuilder`.
- Plano e pendências: `Docs/ROADMAP.md`.
