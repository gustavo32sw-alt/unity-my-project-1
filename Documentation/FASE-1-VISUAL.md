# Fase 1 — Estilo visual anime: guia curto

Projeto: Unity 6000.7.1f1, URP 17.7, renderer de PC em Forward+, *Input System Package* (novo).

## Gerar de novo

**Tools > MMORPG > Setup Estilo Visual** recria os 7 materiais de `Assets/Materials/Toon`, a rampa, o mapa facial,
o perfil de pós-processamento e a `VisualTestScene`. Ajustes manuais **nesses** arquivos voltam ao padrão: duplique
o material antes de personalizar. Os presets de céu existentes não são tocados. O menu oferece salvar a cena aberta
e volta para ela no fim.

## Passos manuais

1. **Skybox em outra cena:** Window > Rendering > Lighting > Environment > Skybox Material =
   `Assets/Materials/Sky/M_StylizedSkybox`. Em *Sun Source*, a Directional Light. Na cena do vale já está feito.
2. **Layer `Enemy`:** Edit > Project Settings > Tags and Layers > primeira *User Layer* livre. Só será usada na Fase 3.
   O contorno **não** precisa de layer: é um passe do próprio shader, ligado em *Ativar Outline*.
3. **Cenário:** use `ToonStylized` com *Modo Environment* ligado e *Ativar Outline* desligado.
4. **Personagem:** `ToonAnimeCharacter`, um material por parte (*Body*, *Face*, *Hair*). Coloque
   `FaceLightDirection` no personagem, arraste o osso da cabeça para *Head* e os renderers de rosto e cabelo para
   *Renderers*. Se a sombra vier do lado errado, ajuste *Forward Axis* e *Up Axis* (ossos do Blender costumam usar
   outros eixos).
5. **Mapa do rosto (SDF):** cinza, importado com *sRGB desligado*. U cresce para a direita do personagem. Cada pixel
   guarda até que ângulo da luz ele segue iluminado (0 = de frente, 1 = de trás), com a luz vindo da direita dele; o
   outro lado é espelhado. `FaceShadow_Default.png` é um rosto liso, sem nariz, só para começar.
6. **Normais das árvores (Blender):** crie uma esfera em volta da copa; na copa, adicione *Data Transfer* > Source =
   esfera > *Face Corner Data* > *Custom Normals* > *Nearest Face Interpolated*; aplique e exporte o FBX com
   *Smoothing: Face*. No Unity, na aba Model do FBX, *Normals = Import*.
7. **Contorno quebrado em quinas:** grave normais suavizadas no 4º canal de UV (UV3) e ligue *Usar Normais Suavizadas*.
   Só para malhas sem esqueleto.
