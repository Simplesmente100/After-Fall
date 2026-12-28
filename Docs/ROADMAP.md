# AFTERFALL — Roadmap

Atualizado em 27/12/2026. Uma fase só termina quando os critérios de aceite forem cumpridos em aparelho Android real.

## Estado atual
Verificado em 28/12/2026 com .NET SDK 8 (fora do Unity):
- `Core` compila (C# 9) e 28 dos 29 testes passam. `SaveDataTests` depende do Unity e não foi executado.
- Servidor compila usando substitutos para JwtBearer/Npgsql; `AuthService` e `CloudBackupService` ficaram de fora.

Scripts que dependem do Unity **não foram compilados**: a Fase 0 é obrigatória.

## Fase 0 — Compilar e validar (agora)
- [ ] Instalar o Unity 6000.0.x mais recente (mínimo 6000.0.58f2, por causa da CVE-2025-59489) com Android Build Support e SDK 36.
- [ ] Abrir o projeto: Console sem erros. Rodar os menus 1, 2 e 0.
- [ ] Test Runner > EditMode: todos os testes verdes.
- [ ] Compilar o servidor: `cd Backend && docker compose up --build` (exige `.env`, veja `.env.example`).
- [ ] Commitar os arquivos `.meta`, `Packages/packages-lock.json` e `ProjectSettings/` gerados pelo Unity.
- [ ] Gerar o APK e testar no celular o checklist abaixo.

Checklist no aparelho:
- [ ] Menu e pausa congelam o mundo; o botão Voltar fecha painéis.
- [ ] Todos os painéis têm como fechar.
- [ ] "Novo jogo" pede confirmação e começa um mundo limpo.
- [ ] Fechar o jogo na tela de morte e reabrir: a tela volta.
- [ ] Criaturas andam sem atravessar árvores e pedras.
- [ ] Não dá para construir em cima de objetos nem empilhar a mesma peça.
- [ ] Presets gráficos permanecem após alguns minutos.

## Fase 1 — Base estável para publicar
- [ ] Migrar para Unity 6.3 LTS (o suporte padrão da 6.0 terminou em outubro de 2026), em branch próprio.
- [ ] Confirmar páginas de memória de 16 KB (exigência da Google Play para atualizações a partir de 01/02/2027).
- [ ] Target API 36, keystore próprio, `versionCode` crescente.
- [ ] Ícone, splash, política de privacidade, Safe Area (notch).
- [ ] CI de testes (servidor e Core).
Aceite: AAB aceito na faixa de teste interno da Play.

## Fase 2 — Jogabilidade e apresentação
- [ ] Tutorial nos primeiros 5 minutos.
- [ ] Persistir recursos coletados, caixas abertas e criaturas mortas.
- [ ] Modelos 3D, animações e sons de passos.
- [ ] Dormir (barraca/fogueira), durabilidade de armas e ferramentas.
- [ ] Controles reposicionáveis e sensibilidade de câmera.
Aceite: 30 minutos de jogo sem bloqueios, 30 FPS em aparelho intermediário.

## Fase 3 — Conteúdo
- [ ] Hordas noturnas e eventos mundiais com efeito visível.
- [ ] Diário das vidas anteriores (usa os vestígios já salvos).
- [ ] Novas missões dos NPCs, receitas e biomas.
- [ ] Inglês e espanhol.

## Fase 4 — Multiplayer de verdade
- [ ] Tela de login; token no WebSocket (hoje o `playerId` é aceito sem autenticação).
- [ ] Backup em nuvem (depende do login).
- [ ] HTTPS/WSS e endereço de servidor configurável.
- [ ] Vida, inventário e dano calculados no servidor (hoje o cliente informa a própria vida).
- [ ] Persistência de bases no PostgreSQL; usar ou remover o Redis.
- [ ] Testes de carga com 20 jogadores.
Aceite: dois aparelhos em redes diferentes jogando juntos sem trapaça trivial.
