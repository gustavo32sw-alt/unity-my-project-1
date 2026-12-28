# Capítulo I: estado da implementação

Unity 6000.7.1f1 (6.7 LTS), URP 17.7, Input System (novo), C#.

## Como abrir e testar
1. Abra `Assets/_Game/Scenes/Eldren_Overworld.unity` e aperte Play.
2. WASD move, Shift corre, Espaço pula, mouse gira a câmera, roda dá zoom, clique ataca, Ctrl esquiva, E interage,
   J diário, I bolsa, M mapa (depois de Q01), Esc menu com salvar e novo jogo. No controle: X ataca, B esquiva, Y interage.
3. Menu **Eldren > Verificar caminhos** mede inclinação e bloqueios e grava `stage-b-check.txt`.
4. Menu **Eldren > Testar jogador em Play** anda, corre e pula sozinho e grava `play-check.txt`.
5. Menu **Eldren > Refazer expansão** recria só o grupo `Expansão` (prédios extras, pedras, arbustos), a grama do terreno
   e o modelo do jogador. Edições manuais dentro desse grupo e na grama se perdem; a cena é copiada para `Backup` antes.
6. Menu **Eldren > Testar missões Q01–Q05 em Play** joga a linha inteira com teclado e controle simulados (cerca de 70 s)
   e grava `quest-check.txt`. Usa saves próprios (`teste*`), não o do jogador.
7. Menu **Eldren > Refazer Etapa C** recria o grupo `Etapa C` (NPCs, recursos, pistas, inimigos), o NavMesh e a foto do mapa.
   Rode depois de mudar construções ou terreno. Edições manuais dentro do grupo se perdem; há cópia em `Backup`.

Missões, falas e itens são assets editáveis em `Assets/_Game/Data`; os geradores só criam os que faltam.
O save fica em `%USERPROFILE%/AppData/LocalLow/DefaultCompany/My project (1)/save.json`.

A cena vem de `Scripts/Editor/BlockoutBuilder.cs`. Se o arquivo da cena for apagado, ela é gerada de novo,
sem as edições manuais. Cópias de segurança ficam em `Assets/_Game/Backup`; a cena copiada
ainda aponta para o terreno atual, então restaure também o `EldrenTerrain.asset` da mesma pasta.

## Etapa A: auditoria
- [x] Versão, pipeline, input e pacotes levantados (projeto era o template vazio)
- [ ] Build local: não executada

## Etapa B: blockout do vale
- [x] Terreno 900 x 900 m, limites, rio, 5 anchors e caminhos
- [x] Valebruma com casas modulares; taverna e ferraria abertas, demais marcadas "em breve"
- [x] Floresta, rochas e plantas; grama, flores e seixos como detalhes do terreno (desenhados até 90 m)
- [x] Cinco biomas (vila, mercado, floresta, mina, ruínas) com árvores, plantas, grama, chão e vento próprios; menu "Eldren/Refazer biomas", código em `BlockoutBiomes.cs`
- [ ] Parcial: Tharok com esqueleto, 5 animações e combate de uma fase (menu "Tools/MMORPG/Criaturas"); faltam as 3 fases e a Q09
- [x] Moinho, serraria, estalagem, torre, estábulo, casas, barracas e adereços (fachadas "em breve")
- [x] Jogador humanoide animado: parado, andando, correndo, no ar
- [x] Jogador, câmera com colisão, nome da região no HUD
- [ ] Parcial: mina, ruínas e mercado têm só fachada
- [ ] Parcial: forja, bancadas, lanternas e portão ainda são primitivas; o jogador é um manequim sem roupa
- [ ] Parcial: caminhada adaptada de `Walk_Carry_Loop`; a corrida é a mesma animação acelerada (a biblioteca 2 não traz as duas)

## Etapa C: floresta e primeiro ciclo
- [x] Mira, Borin, Lyra e Eldric com diálogo por estado de missão
- [x] Q01 a Q05; Q02 aceita ervas, madeira ou treino, com a mesma recompensa
- [x] Coleta com renascimento, bolsa, moedas, diário, mapa e marcadores de objetivo
- [x] 6 inimigos em 2 variantes: patrulha, perseguição, golpe com preparo, retorno, fragmentos; não entram na vila
- [x] Ataque, esquiva com proteção; derrota devolve à caravana sem perder nada
- [x] Save local com versão; arquivo ilegível é guardado à parte, não sobrescrito
- [ ] Parcial: NPCs e inimigos são manequins coloridos (placeholder); interface em IMGUI
- [ ] Parcial: moedas e minério superficial ainda não têm onde ser usados
- [ ] Parcial: escolha de Essência, som e tecla configurável em menu não existem

## Pendente
- [ ] Etapa D: mina e profissão
- [ ] Etapa E: ruínas e Tharok

## Decisões de história
- **Tharok é um guardião de madeira viva e pedra**, e não só de pedra como no documento original (decidido em 23/12/2026). Raízes e musgo cresceram sobre a armadura de pedra enquanto ele guardava o primeiro selo; as runas e o cristal do peito são a Essência que o mantém. Vale para diálogos, diário e Q09. As 3 fases do combate não mudam.
- [ ] Etapa F: mercado, áudio, acessibilidade, otimização (sem LOD até agora)
