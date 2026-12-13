# Documentação Técnica e Guia do Projeto — Trabalho RV

> Este documento resume **tudo o que já foi configurado e implementado no projeto** e **como isso aparece e funciona dentro do Unity Editor**, para que qualquer membro da equipe (e a IA no Antigravity IDE de outro computador) possa continuar o trabalho sem perder contexto.

---

## 1. Visão Geral e Configuração do Unity
- **Versão do Unity:** `6000.6.11f1` (Unity 6)
- **Render Pipeline:** Built-in Render Pipeline (materiais usam shader `Standard`)
- **Cena Principal:** `Assets/Scenes/SampleScene.unity`
- **Pacotes VR instalados (`Packages/manifest.json`):**
  - `com.unity.xr.management` (`4.7.0`)
  - `com.unity.xr.openxr` (`1.19.0`)
  - `com.unity.xr.interaction.toolkit` (`3.7.0`) — com samples `Starter Assets` e `XR Device Simulator` importados em `Assets/Samples/`
- **Configuração para Meta Quest & PC:**
  - `Edit > Project Settings > XR Plug-in Management`: `OpenXR` habilitado (com `Oculus Touch Controller Profile` em *Enabled Interaction Profiles*).
  - Player Settings para Android/Quest: `Linear` Color Space, `IL2CPP`, `ARM64`, `Minimum API Level: Android 12 (API 32)`.
  - `XR Device Simulator` incluído na cena para testar tudo no PC com mouse e teclado sem precisar dos óculos conectados.

---

## 2. Como cada funcionalidade se reflete no Unity Editor

### A. Menu Automático `Trabalho RV` (`Assets/Editor/VRAutoSetup.cs`)
Na barra superior do Unity Editor existe o menu **`Trabalho RV`** com 6 comandos prontos:

1. **`1. Configurar Quest e Cena Inicial`**
   - Aplica as configurações de build do Meta Quest (`Linear`, `IL2CPP`, `ARM64`, API 32).
   - Cria ou amplia `Piso_Ambiente` com `TeleportationArea` e `PlantaPlacementSurface`.
   - Cria o `XR Interaction Manager` e o `FurnitureInfoCanvas` (painel flutuante 3D).
2. **`2. Adicionar XR Origin, Simulador e Cadeira`**
   - Adiciona `XR Origin (XR Rig)` e `XR Device Simulator` na cena, removendo a `Main Camera` duplicada.
3. **`3. Transformar Selecionado em Móvel Interativo`**
   - Ao selecionar qualquer modelo `.fbx` colocado na `Hierarchy`, ele automaticamente:
     - Adiciona `BoxCollider` ajustado ao tamanho do modelo.
     - Adiciona `Rigidbody` (`useGravity = true`, `CollisionDetectionMode.ContinuousDynamic`, rotação X e Z travadas para não tombar).
     - Adiciona `XRGrabInteractable` configurado em `VelocityTracking` e `throwOnDetach = false` (impede que o móvel atravesse paredes ou saia voando ao soltar).
     - Adiciona `FurnitureData` (calculando dimensões em cm automaticamente) e `FloorSnapConstraint`.
     - Extrai texturas embutidas (inclusive de `.fbx` convertidos pelo *ImageToStl*) e materiais para `Assets/Materials/<Modelo>/`.
     - Salva como Prefab em `Assets/Prefabs/Furniture/` e cadastra automaticamente em `Assets/Catalog/CatalogDefinition.asset`.
4. **`4. Criar Sala Modelo (Paredes, Materiais e Luz)`**
   - Cria paredes simples (`Ambiente_Paredes`), materiais editáveis em `Assets/Materials/`, luz interna e `ReflectionProbe_Sala`.
5. **`5. Montar Cozinha (Piso, Paredes e Porta)`**
   - Usa os arquivos em `Assets/Models/Cozinha/` (`cozinha - piso.fbx`, `cozinha - paredes.fbx`, `cozinha - porta fechada.fbx`, `cozinha - porta aberta.fbx`).
   - Desativa `Use File Scale` (corrigindo a escala 100x menor do SketchUp para `1:1` em metros) e centraliza a cozinha em `(0, 0, 0)`.
   - Reduz as texturas grandes das paredes para `Max Size: 1024` (otimização para Quest), extrai materiais e conecta automaticamente as texturas das pastas `cozinha - piso/` e `cozinha - paredes/`.
   - Cria `Cozinha_Ambiente` com:
     - `Cozinha_Piso`: `MeshCollider`, `TeleportationArea` e `PlantaPlacementSurface`.
     - `Cozinha_Paredes`: `MeshCollider` estático sólido.
     - `Cozinha_Porta_Interativa`: contém `Porta_Fechada` (ativa) e `Porta_Aberta` (inativa), ambas com `MeshCollider` e `XRSimpleInteractable` ligados ao `DoorToggle.ToggleDoor()` para abrir e fechar ao clicar.
6. **`6. Importar Todos os Móveis e Objetos da Cozinha`**
   - Varre todos os `.fbx` dentro de `Assets/Models/Cozinha/Itens/` (35 modelos separados de móveis e objetos com prefixos `cozinha - moveis -`, `cozinha - movel -` e `cozinha - obj -`).
   - Corrige escala (`Use File Scale = false`), otimiza texturas (1024px), extrai materiais e conecta as texturas das subpastas.
   - Posiciona todos montados nos lugares exatos dentro de `Cozinha_Ambiente/Cozinha_Itens/`, mas centralizando o pivô de cada Prefab na base do objeto (para que também possam ser arrastados pelo Catálogo VR na posição do cursor).
   - Configura física, colisão, `FurnitureData`, `FloorSnapConstraint`, salva os Prefabs em `Assets/Prefabs/Furniture/` e cadastra todos na aba `FURNITURE` de `Assets/Catalog/CatalogDefinition.asset`.

---

### B. Scripts Principais (`Assets/Scripts/`)

| Script | Onde fica na cena / Prefab | Função |
| :--- | :--- | :--- |
| `FurnitureData.cs` | Em cada móvel interativo / Prefab | Guarda `furnitureName`, `brand`, `dimensions`, `price`, `description` e opções de superfície. `OpenInfoCard()` aciona `FurnitureInfoUI.Instance`. |
| `FurnitureInfoUI.cs` | No objeto `FurnitureInfoCanvas` | Exibe o card compacto flutuante acima do móvel clicado com **`Ver Informações`**, **`Apagar Objeto`** e **`Fechar`**, acompanhando o móvel se ele for movido. Garante `EventSystem` com `XRUIInputModule`. |
| `FloorSnapConstraint.cs` | Em cada móvel interativo / Prefab | Mantém o móvel em pé (trava X/Z), força `VelocityTracking` no `XRGrabInteractable` (para colidir com paredes) e apoia no nível `floorY` ao soltar (`SnapToFloor()`). |
| `DoorToggle.cs` | Em `Cozinha_Porta_Interativa` | Alterna entre `closedDoor` e `openDoor` ao clicar (`ToggleDoor()`). |

---

### C. Integração com o Catálogo VR (`Assets/Scripts/Catalog/`)
Além das abas originais (`FURNITURE`, `BLUEPRINTS`, `CONSTRUIR`, `EDITAR`), foram feitas 3 melhorias de usabilidade em `CatalogMenuController.cs` e `FurniturePlacementController.cs`:
1. **Botão `"i"` nos cards do Catálogo:** Cada móvel na aba `FURNITURE` tem um botão azul `i` para abrir sua ficha técnica direto no Catálogo antes mesmo de colocá-lo na cena.
2. **Tela de Detalhes Unificada (`DetailsPanel`):** Ao clicar em `Ver Informações` no móvel (ou no `i` do card), o Catálogo abre exibindo Nome, Marca, Dimensões, Valor e Descrição, com botão `← Voltar ao Catálogo`.
3. **Posicionamento flexível e cancelamento com `ESC`:**
   - Clicar em um card enquanto o raio aponta para uma parede ou menu mantém o preview ativo até o usuário mirar no chão e clicar novamente para confirmar.
   - Apertar **`ESC`** cancela a colocação e reabre o menu.

---

## 3. Controles para Testar no PC (Play Mode)
- **Olhar em volta:** Segurar botão direito do mouse + mover o mouse
- **Andar:** `W` `A` `S` `D`
- **Controlar mão direita:** Segurar `Shift` + mover o mouse (`R` alterna entre mover e girar o controle)
- **Pegar móvel / Abrir porta:** Apontar para o objeto e apertar `G`
- **Clicar em botões da UI (`CATÁLOGO`, `i`, `Ver Informações`, `Apagar Objeto`, `Fechar`):** Botão esquerdo do mouse ou `T`
- **Cancelar colocação de item do catálogo:** `ESC`

---

## 4. O que já está pronto vs. Próximos Passos Sugeridos

### Já funcionando
- Ambiente completo da cozinha importado do SketchUp (piso com teletransporte, paredes sólidas com texturas, porta que abre e fecha ao clicar, e 35 móveis/objetos separados e interativos).
- Cadastro automático de novos móveis no Catálogo VR.
- Ficha técnica unificada no Catálogo + botão de apagar objeto da cena.

### Próximos passos pendentes
1. **Preencher marca, preço e descrição reais** no componente `FurnitureData` dos Prefabs em `Assets/Prefabs/Furniture/` (atualmente os itens da cozinha estão com `"Projeto Cozinha"` e `"A definir"`).
2. **Adicionar imagens de preview (thumbnails)** em `Assets/UI/Previews/Furniture/` e vincular no `CatalogDefinition.asset` para os cards do catálogo exibirem fotos dos móveis.
3. **Otimização para rodar direto no Meta Quest (APK):**
   - Alguns objetos vindos do SketchUp têm arquivos `.fbx` pesados (ex: `Cozinha - obj - fogao bancada alta.fbx` com ~27,6 MB e `Cozinha - obj - torneira 2.fbx` com ~16,1 MB). Caso o FPS caia nos óculos, simplificar essas malhas ou ativar `Mesh Compression` no Inspector do `.fbx`.
4. **Gerar Build Android (`.apk`) para Meta Quest** via `File > Build Profiles > Android` e testar conforto/escala direto nos óculos.
5. **Expansões futuras (visão do projeto):** troca de materiais/cores nos móveis, trena virtual, modo Realidade Mista (*Passthrough*) sobre ambiente real e pipeline automatizado de `.skp`/planta com IA.
