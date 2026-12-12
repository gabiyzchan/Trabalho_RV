# Plano Técnico: Edição Completa de Plantas em Runtime e Móveis em Superfícies (Chão, Blocos/Ilhas e Paredes)

## Decisões confirmadas

- `Undo/Redo` funcionará somente durante a sessão atual. Nenhum histórico será salvo no JSON.
- A aba `Construir` usará estruturas fixas no catálogo. Antes de colocar uma estrutura, o usuário informará comprimento, largura e altura.
- Cada estrutura exibirá uma prévia de contorno durante o arraste, com confirmação ao soltar o gatilho.
- O sistema será preparado para móveis verticais, mesmo que os modelos de quadros, TVs, espelhos e arandelas ainda não estejam disponíveis.


Este plano detalha as alterações necessárias no projeto **Trabalho_RV** (Unity 6000.6.11f1, Built-in Render Pipeline, OpenXR + XR Interaction Toolkit 3.7.0) para permitir que o jogador, durante a execução em VR:

1. **Coloque, altere e delete todos os elementos da planta**: paredes (`solid`, `half_wall`, `glass_wall`), aberturas (`door`, `window`), pilares/blocos (`column` e blocos/ilhas), pisos/tetos/vãos (`floor`, `ceiling`, `void`) e escadas/rampas/patamares (`straight`, `ramp`, `landing`).
2. **Posicione móveis em superfícies horizontais e verticais**: chão, **blocos/ilhas** (ex.: `w_t_ilha_cozinha`, `g_kitchen_island`, bancadas, muretas) e **paredes** (ex.: quadros, espelhos, TVs, arandelas), com uma propriedade de orientação (`Horizontal` / `Vertical`) tanto nos objetos da planta quanto nos móveis.
3. **Exclusão em cascata consistente**: ao remover uma parede, ilha ou laje da planta, todos os móveis apoiados ou presos nela são removidos juntos (com suporte a `Undo`).

---

## 1. Diagnóstico do Código Atual e Lacunas Identificadas

Após a leitura dos scripts em `Assets/Scripts/Planta/`, `Assets/Scripts/Catalog/`, `Assets/Scripts/`, `Assets/Editor/` e dos JSONs em `Assets/StreamingAssets/`:

1. **Blocos e ilhas existentes nos JSONs NÃO aceitam móveis hoje**
   - Nos JSONs do projeto (`Assets/StreamingAssets/casa_moderna_duplex_vr.json`, `mansao_contemporanea_3_niveis.json` e `villa_contemporanea_3_niveis.json`), ilhas de cozinha (`w_t_ilha_cozinha`, `w_ter_ilha_cozinha`, `g_kitchen_island`) são modeladas como `WallData` do tipo `half_wall` (ex.: `height: 1.05`, `thickness: 0.6` ou `0.7`), e pilares/blocos são do tipo `column`.
   - Em `PlantaBuilder.cs` e `PlantaGeometry.cs`, `CreateWallSegment()` e `CreateBox()` criam cubos **sem** `PlantaPlacementSurface`. Apenas `CreateSlab()` (pisos e patamares) recebe `PlantaPlacementSurface`.
   - Portanto, hoje **nenhum bloco, ilha, meia-parede, pilar ou parede aceita móveis** — nem em cima (horizontal), nem presos na lateral (vertical).
2. **Modelo de dados descartado após o build (`PlantaBuilder.cs`)**
   - `PlantaBuilder.BuildFromJson()` desserializa `PlantaRoot` (`PlantaSchema.cs`), gera os `GameObject`s e descarta o objeto de dados. Não há vínculo vivo entre a cena e `WallData`, `FloorData` ou `StairData`.
3. **Hierarquia fragmentada e escala não uniforme (`PlantaGeometry.cs`)**
   - `CreateWallWithOpening()` cria `_left`, `_right`, `_sill` e `_lintel` como irmãos soltos sob `Walls`, sem um pai lógico único.
   - `CreateWallSegment()` aplica `localScale = new Vector3(thickness, height, length)` direto no `GameObject` da parede. Parentear um móvel diretamente a esse cubo causaria distorção de escala.
   - `CreateStraightStair()` e `CreateRamp()` também geram objetos visuais e colliders de rampa separados sem um identificador único consistente.
4. **Móveis acoplados à lógica de chão**
   - `FurnitureData.cs` não possui propriedade indicando orientação de superfície (`Horizontal` / `Vertical`).
   - `FurniturePlacementController.cs` sempre alinha `bounds.min.y` ao `hit.point.y`, rotaciona apenas no eixo Y e executa `Physics.OverlapBox` com `Quaternion.identity` sem checar se toda a base (ou os 4 cantos na parede) está realmente apoiada na superfície.
   - `FloorSnapConstraint.cs` força gravidade ligada, trava rotações X/Z e puxa o objeto para um `floorY` fixo (padrão `0`) ao soltar (`SelectExited`).
5. **Catálogo sem ferramentas de construção/edição em runtime (`CatalogMenuController.cs`)**
   - O menu atual possui apenas as abas `Furniture` e `Blueprints`, sem criação avulsa de elementos de planta nem modos de seleção, edição de propriedades ou exclusão.

---

## 2. Arquitetura Proposta

```text
CatalogMenuController (Furniture, Blueprints, Construir, Editar)
├── FurniturePlacementController  --> compara PlacementOrientationFlags (Horizontal / Vertical)
│                                     com PlantaPlacementSurface
│                                     instancia móvel com SurfaceSnapConstraint + SurfaceMountedAttachment
├── BlueprintPlacementController  --> BlueprintRuntimeController --> PlantaEditableDocument
├── PlantaElementPlacementController --> adiciona WallData / FloorData / StairData no PlantaEditableDocument
└── PlantaElementEditorController    --> altera / deleta em cascata (+ Undo/Redo)

PlantaEditableDocument (PlantaRoot vivo)
└── PlantaElementHandle (localScale = 1,1,1)
    ├── Filhos visuais + colliders (PlantaGeometry + PlantaPlacementSurface)
    └── Lista de SurfaceMountedAttachment (móveis apoiados em cima ou presos nas faces)
```

---

## 3. Parte A — Propriedade Horizontal / Vertical para Superfícies da Planta e Móveis

### 3.1. Enums Unificados (`PlacementOrientationFlags` e `PlantaElementType`)

Hoje o `PlantaSchema.cs` usa `string type` soltas (`"solid"`, `"door"`, `"window"`, `"half_wall"`, `"glass_wall"`, `"column"`, `"floor"`, `"ceiling"`, `"void"`, `"straight"`, `"ramp"`, `"landing"`), sem nenhum `enum` no código. Criar dois enums centrais no namespace `Planta` elimina strings mágicas na criação, validação, edição e UI:

1. **`PlacementOrientationFlags`** (compartilhado entre objetos da planta e `FurnitureData`):

```csharp
[System.Flags]
public enum PlacementOrientationFlags
{
    None       = 0,
    Horizontal = 1 << 0, // Faces superiores horizontais (chão, patamar, tampo de ilha/bloco)
    Vertical   = 1 << 1, // Faces laterais verticais (paredes, laterais de pilares/blocos)
    Both       = Horizontal | Vertical
}
```

2. **`PlantaElementType`** (identifica todos os elementos arquitetônicos criáveis/editáveis da planta):

```csharp
public enum PlantaElementType
{
    // Paredes e blocos (WallData)
    SolidWall,      // "solid"
    DoorWall,       // "door"
    WindowWall,     // "window"
    HalfWall,       // "half_wall"
    Island,         // "island" (bloco/ilha de cozinha ou bancada; também aceita "block")
    GlassWall,      // "glass_wall"
    Column,         // "column" (pilar / bloco pontual)

    // Pisos, tetos e vãos (FloorData)
    Floor,          // "floor"
    Ceiling,        // "ceiling"
    Void,           // "void"

    // Circulação vertical (StairData)
    StraightStair,  // "straight"
    Ramp,           // "ramp"
    Landing         // "landing"
}
```

Com um helper `PlantaElementTypeUtility` centralizado para:
- Converter bidirecionalmente entre `PlantaElementType` e o campo `string type` do JSON (mantendo retrocompatibilidade total com `"half_wall"` usado como ilha nos JSONs existentes e adicionando `"island"` como tipo próprio no builder).
- Resolver a categoria (`Wall`, `Floor`, `Stair`), o modo de criação (`SinglePoint`, `TwoPointsLine`, `TwoCornersRect`) e a orientação padrão de superfície (`GetDefaultPlacementSurface(type)`).

### 3.2. Propriedade nos Objetos da Planta (`PlantaSchema.cs` e `PlantaPlacementSurface.cs`)

1. **No schema JSON (`WallData`, `FloorData`, `StairData`)**:
   - Adicionar `public string placement_surface;` (aceitando `"none"`, `"horizontal"`, `"vertical"`, `"both"` — vazio/omitido usa o padrão inteligente por tipo, preservando 100% dos JSONs atuais):
     - `floor` e `landing`: padrão **`Horizontal`** (aceita móveis em cima + blueprints).
     - `ceiling`, `void`, `straight` (escada) e `ramp`: padrão **`None`**.
     - `solid`, `door`, `window`: padrão **`Vertical`** (aceita quadros/itens presos nas faces laterais).
     - `half_wall`, `island` e `column` (inclui ilhas, bancadas e blocos): `island` tem padrão **`Both`** (ou `Horizontal`), e `half_wall`/`column` têm padrão **`Both`** quando espessura/largura e profundidade `>= 0.30m` (aceita móveis **em cima** no tampo horizontal **e** nas faces verticais), sempre configurável explicitamente no JSON/Editor/Runtime para **`Horizontal`**, **`Vertical`**, **`Both`** ou **`None`**.
     - `glass_wall`: padrão **`None`** (editável em runtime se o jogador quiser liberar).
2. **Em `PlantaPlacementSurface`**:
   - Adicionar `public PlacementOrientationFlags supportedOrientations = PlacementOrientationFlags.Horizontal;`
   - Manter `public bool acceptsFurniture = true;` e `public bool acceptsBlueprints = true;`.
   - Implementar resolução pela normal do raycast:
     - `ResolveHitOrientation(Vector3 hitNormal)`:
       - Se `Vector3.Dot(hitNormal, Vector3.up) > 0.85f` → face **`Horizontal`** (topo).
       - Se `Mathf.Abs(hitNormal.y) < 0.25f` → face **`Vertical`** (parede/lateral).
       - Caso contrário (face inferior ou rampa inclinada) → `None`.
     - `AcceptsFurniture(PlacementOrientationFlags furnitureAllowed, Vector3 hitNormal, out PlacementOrientationFlags resolvedFace)`:
       - Verifica se `acceptsFurniture` está ativo, se `resolvedFace != None`, se `(supportedOrientations & resolvedFace) != 0` **e** se `(furnitureAllowed & resolvedFace) != 0`.
3. **Em `PlantaGeometry.cs` e `PlantaBuilder.cs`**:
   - `CreateWallSegment()` e `CreateBox()` passam a aceitar `PlacementOrientationFlags surfaceOrientations` e `bool acceptsFurniture`, adicionando `PlantaPlacementSurface` configurado em todos os blocos, ilhas, colunas e paredes gerados.
   - Em `VRAutoSetup.cs` (`CreateWall`), marcar também as paredes da sala modelo com `PlantaPlacementSurface` (`Vertical`).

### 3.3. Propriedade no Móvel (`FurnitureData.cs`)

Adicionar ao `FurnitureData`:
- `public PlacementOrientationFlags placementSurface = PlacementOrientationFlags.Horizontal;`
  - Exemplo: `Cadeira_Jantar` e `cama` → `Horizontal` (chão ou topo de plataforma grande);
  - `Quadro`, `Espelho`, `TV_Parede`, `Arandela` → `Vertical` (paredes e laterais de blocos);
  - `Luminaria_Versatil` / `Suporte` → `Both` (vai no topo de ilha/chão ou preso na parede conforme onde o jogador mirar).
- `public float surfaceOffset = 0.004f;` (folga contra z-fighting).
- `public Vector3 wallLocalForward = Vector3.forward;` (eixo local do prefab que deve ficar voltado **para fora** da parede).
- `public bool allowWallRollRotation = false;` (permite girar no plano da parede quando `true`; por padrão mantém o quadro nivelado com `Vector3.up`).
- Exibir um indicador no card do catálogo (`"Chão / Topo"`, `"Parede"` ou `"Chão e Parede"`) em `CatalogMenuController.CreateFurnitureCard()`.

### 3.4. Posicionamento e Validação de Prévia (`FurniturePlacementController.cs`)

Refatorar `UpdatePreview()` para usar `surface.AcceptsFurniture(data.placementSurface, hit.normal, out var activeFace)`:

1. **Quando `activeFace == PlacementOrientationFlags.Horizontal`** (chão, laje, patamar, **topo de ilha/bloco**):
   - Rotação no eixo Y (`Quaternion.Euler(0f, _rotationY, 0f)`).
   - Alinha `bounds.min.y` para `hit.point.y + surfaceOffset`.
   - **Validação de apoio nos 4 cantos da base**: além de checar `PlantaPlacementSurface`, lançar 4 raycasts curtos para baixo a partir dos 4 cantos inferiores do `BoxCollider`/bounds rotacionado (`maxDist = 0.05m`). Todos os 4 cantos devem atingir uma superfície `Horizontal` na mesma altura (`hit.point.y ± 0.02m`). Isso impede que um objeto grande fique pendurado para fora da borda de uma ilha ou bancada, enquanto objetos menores apoiam perfeitamente em cima da ilha.
2. **Quando `activeFace == PlacementOrientationFlags.Vertical`** (paredes, laterais de blocos/pilares):
   - Orientação alinhada à normal da face: `Quaternion.LookRotation(hit.normal, Vector3.up) * Quaternion.FromToRotation(data.wallLocalForward, Vector3.forward)`.
   - Se `allowWallRollRotation` for `true`, o thumbstick gira no plano da parede (em torno de `hit.normal`); caso contrário, mantém o objeto alinhado com `Vector3.up`.
   - **Alinhamento rente à parede**: projetar os 8 cantos dos bounds locais transformados sobre `hit.normal`, obter a menor projeção `minDepth` e deslocar ao longo de `hit.normal` por `(surfaceOffset - minDepth)`. Funciona para paredes/ilhas em qualquer ângulo (inclusive diagonais).
   - **Validação dos 4 cantos na face vertical**: lançar 4 raycasts curtos dos 4 cantos da projeção do móvel em direção a `-hit.normal`. Todos os 4 devem atingir uma superfície `Vertical` coplanar, impedindo que um quadro ultrapasse a quina da parede ou invada um vão de porta/janela.
3. **Correção de `HasBlockingOverlap()`**:
   - Usar a **rotação real** (`_preview.transform.rotation`) e as dimensões locais do `BoxCollider` (ou bounds não rotacionados) no `Physics.OverlapBox`, em vez de `Quaternion.identity`.
   - Ignorar apenas o `PlantaPlacementSurface` de apoio na folga superficial, mas bloquear colisão com outros móveis e com paredes/blocos adjacentes.
4. **Vínculo ao confirmar (`CommitPreview`)**:
   - Se a superfície de apoio pertencer a um `PlantaElementHandle` (parede, ilha, pilar, piso, patamar), anexar/registrar um componente `SurfaceMountedAttachment` no móvel apontando para o `PlantaElementHandle` pai (sem parentear ao cubo escalado, para não distorcer a escala).

### 3.5. Comportamento ao Agarrar e Soltar em VR (`SurfaceSnapConstraint`)

Evoluir `FloorSnapConstraint.cs` para `SurfaceSnapConstraint` (mantendo compatibilidade com prefabs que já usam `FloorSnapConstraint`):

- **Apoiado em `Horizontal`** (chão, 2º andar ou topo de ilha):
  - `useGravity = true`, `FreezeRotationX | FreezeRotationZ`.
  - Ao soltar (`SelectExited`), fazer raycast para baixo para detectar dinamicamente o novo `surfaceY` (piso do térreo, 2º andar ou tampo da ilha) antes de ajustar `bounds.min.y`. Atualiza o vínculo `SurfaceMountedAttachment` para o novo `PlantaElementHandle` abaixo do móvel.
- **Preso em `Vertical`** (parede ou lateral de bloco):
  - `useGravity = false`, `isKinematic = true` enquanto fixado (durante o grab, o `XRGrabInteractable` controla o movimento).
  - Ao soltar (`SelectExited`), lançar `SphereCast`/`Raycast` curto (`~0.45m`) buscando a face `Vertical` válida mais próxima; se encontrar, encaixa na normal e atualiza o `SurfaceMountedAttachment`; se soltar no vazio, retorna para a última posição válida na parede com feedback ao jogador.
- **Móvel `Both`**:
  - Muda dinamicamente entre comportamento `Horizontal` (no tampo/chão) e `Vertical` (na parede) conforme a superfície encontrada ao soltar.
- **Ajuste em `FurnitureInfoUI.cs`**:
  - Quando o móvel estiver preso em uma face `Vertical`, deslocar o painel de ficha técnica para fora da parede (ao longo da normal) e evitar elevação excessiva contra o teto.

---

## 4. Parte B — Edição Completa de Plantas em Runtime (Colocar, Alterar e Deletar Tudo)

### 4.1. Documento Vivo e Unidade por Elemento (`PlantaEditableDocument` + `PlantaElementHandle`)

1. **`PlantaElementHandle` (`Assets/Scripts/Planta/PlantaElementHandle.cs`)**:
   - Cada elemento do JSON ganha um objeto contêiner próprio com `localScale = Vector3.one`:
     - `Walls`: `Wall_<type>_<id>` (contém o segmento único ou `_left`, `_right`, `_sill`, `_lintel` de `door`/`window`)
     - `Floors`: `Floor_<type>_<id>` (para `floor`, `ceiling`, e marcador lógico para `void`)
     - `Stairs`: `Stair_<type>_<id>` (contém os degraus + `_collisionRamp`, ou rampa + `_collisionSurface`, ou laje de `landing`)
   - Armazena:
     - `ElementCategory` (`Wall`, `Floor`, `Stair`), `PlantaElementType elementType` e `elementId`.
     - Referência aos dados vivos (`WallData` / `FloorData` / `StairData`) e ao `PlantaEditableDocument`.
     - Lista de `SurfaceMountedAttachment` (todos os móveis apoiados em cima ou presos nas faces deste elemento).
   - Método `RebuildElement()` que destrói os filhos visuais/colliders antigos, reconstrói via `PlantaGeometry`, reaplica `PlantaPlacementSurface`, colliders, `Rigidbody` cinemático e `Physics.SyncTransforms()`.
   - Se um `void` for criado, alterado ou removido, o `PlantaEditableDocument` identifica os `floor`/`ceiling` na mesma elevação e chama `RebuildElement()` neles para atualizar o recorte automaticamente.

2. **`PlantaEditableDocument` (`Assets/Scripts/Planta/PlantaEditableDocument.cs`)**:
   - Anexado ao `PlantaGerada` criado pelo `PlantaBuilder`.
   - Mantém `ProjectInfo`, `List<WallData>`, `List<FloorData>`, `List<StairData>` e `Dictionary<string, PlantaElementHandle>`.
   - **Conversão World ↔ Local da Planta**:
     - Como `BlueprintRuntimeController` posiciona e gira o `PlantaGerada` no mundo, todas as leituras e gravações usam `_root.InverseTransformPoint` / `_root.TransformPoint` para coordenadas `[x, z]` e `elevation` consistentes.
   - **CRUD Completo**:
     - `AddWall`, `AddFloor`, `AddStair` (com geração automática de `id` único).
     - `UpdateWall`, `UpdateFloor`, `UpdateStair` (reconstrução incremental apenas do elemento alterado + lajes afetadas por `void`).
     - **`DeleteElement(string id)` com exclusão em cascata**:
       - Coleta todos os `SurfaceMountedAttachment` registrados no `PlantaElementHandle` (móveis presos na parede **e** móveis apoiados sobre o bloco/ilha/piso).
       - Destrói os móveis vinculados (armazenando um snapshot no comando `Undo` para poder restaurá-los caso o jogador desfaça a ação).
       - Destrói o `PlantaElementHandle`, remove o item da lista do documento e chama `Physics.SyncTransforms()`.
   - **Exportação JSON**:
     - `ExportToJson()` reconstrói `PlantaRoot` convertendo `polygon_flat` de volta para `"polygon": [[x,z],...]` para salvar/recarregar plantas editadas pelo usuário.

3. **Integração com `BlueprintRuntimeController.cs`**:
   - Se o jogador começar a construir sem ter carregado uma planta prévia, `EnsureActiveDocument()` cria automaticamente uma `PlantaGerada` vazia com `PlantaEditableDocument` pronto para receber elementos.

---

### 4.2. Catálogo de Construção e Ferramentas no Menu VR

Expandir `CatalogDefinition.cs` e `CatalogMenuController.cs`:

1. **Novas entradas em `CatalogDefinition` (`StructureCatalogEntry[] structures`) usando `PlantaElementType`**:
   - **Estruturas Verticais / Blocos**:
     - `PlantaElementType.SolidWall` (Parede Sólida, padrão `Vertical`)
     - `PlantaElementType.DoorWall` (Parede com Porta, padrão `Vertical`)
     - `PlantaElementType.WindowWall` (Parede com Janela, padrão `Vertical`)
     - `PlantaElementType.HalfWall` (Meia-Parede, padrão `Vertical` ou `Both`)
     - `PlantaElementType.Island` (**Ilha / Bancada / Bloco**, padrão `Both` ou `Horizontal`, ex.: `height = 1.05f`, `thickness = 0.65f`)
     - `PlantaElementType.GlassWall` (Parede de Vidro, padrão `None`)
     - `PlantaElementType.Column` (Pilar / Coluna, padrão `Both` ou `Vertical`)
   - **Pisos, Tetos e Vãos**:
     - `PlantaElementType.Floor` (Piso / Laje, padrão `Horizontal`)
     - `PlantaElementType.Ceiling` (Teto / Forro, padrão `None`)
     - `PlantaElementType.Void` (Vão / Abertura em Laje, padrão `None`)
   - **Circulação Vertical**:
     - `PlantaElementType.StraightStair` (Escada Reta, padrão `None`)
     - `PlantaElementType.Ramp` (Rampa, padrão `None`)
     - `PlantaElementType.Landing` (Patamar, padrão `Horizontal`)

   Em `StructureCatalogEntry`, o campo `public PlantaElementType elementType;` substitui a necessidade de criar um enum duplicado só para o catálogo, permitindo inicializar o `WallData`/`FloorData`/`StairData` com um único método fábrica `CreateDefaultData(StructureCatalogEntry)`.
2. **Novas Abas e Barra de Ferramentas no `CatalogMenuController`**:
   - Abas: `Móveis` (`Furniture`), `Plantas` (`Blueprints`), **`Construir`** (`Structures`) e **`Editar`** (`Edit Tools`).
   - Controles globais de construção:
     - **Modo**: `Selecionar / Editar` | `Deletar`
     - **Snap de Grade**: `Off` / `0.10m` / `0.25m` / `0.50m`
     - **Snap Angular**: `Livre` / `45°` / `90°`
     - **Desfazer (`Undo`) / Refazer (`Redo`)**

---

### 4.3. Fluxo de Colocação de Todos os Elementos (`PlantaElementPlacementController`)

1. **Pilares / Colunas (`column`, 1 etapa)**: prévia segue o piso/superfície + thumbstick gira `rotation_y`; clique/soltura confirma.
2. **Paredes, Portas, Janelas, Meias-paredes, Vidro, Ilhas, Escadas e Rampas (2 pontos `start -> end`)**:
   - Etapa 1: define `start` no piso com snap de grade e snap magnético a cantos/vértices existentes (`~0.20m`).
   - Etapa 2: estica prévia 3D até `end`, exibindo medida em metros e validando dimensões mínimas; segundo clique confirma.
   - **Atalho útil**: ao escolher `DoorWall` ou `WindowWall` e clicar diretamente sobre uma parede `solid` existente, oferece conversão direta `solid` → `door`/`window` calculando `offset` pelo ponto de impacto ao longo da parede.
3. **Pisos, Tetos, Vãos e Patamares (retângulo 2 cantos `A -> C`)**:
   - Etapa 1 fixa o primeiro canto (com escolha/herança de elevação); Etapa 2 exibe a área retangular (`m²`) e confirma os 4 vértices do polígono.

---

### 4.4. Fluxo de Alteração e Exclusão (`PlantaElementEditorController` + `PlantaElementInspectorUI`)

1. **Hover e Seleção**:
   - O ray procura `GetComponentInParent<PlantaElementHandle>()`.
   - Destaca todas as malhas do elemento (ciano/verde em `Editar`, vermelho em `Deletar`).
2. **Modo `Deletar`**:
   - Um clique do gatilho chama `PlantaEditableDocument.DeleteElement(handle.elementId)`:
     - Remove o elemento da planta **e todos os móveis vinculados a ele (`SurfaceMountedAttachment`)**.
     - Empilha um `DeleteElementCommand` no histórico de `Undo/Redo` (guardando o dado arquitetônico + snapshots dos móveis removidos para restauração integral ao desfazer).
3. **Modo `Editar`**:
   - **Alças 3D de manipulação direta**:
     - **Paredes / Ilhas / Escadas / Rampas**: alças nos pontos `start` e `end` (para esticar/rotacionar) e alça central (para mover mantendo comprimento e ângulo).
     - **Pilares (`column`)**: arrastar no plano do piso.
     - **Pisos / Tetos / Vãos / Patamares**: alças nos cantos ou bordas do polígono para redimensionar retângulos e mover elevação.
   - **Painel Contextual (`PlantaElementInspectorUI`)** ao lado do elemento selecionado:
     - **Tipo**: converter entre `solid`, `half_wall`, `glass_wall`, `door`, `window` (para paredes) ou `straight`/`ramp` (para escadas).
     - **Dimensões e Cota**: `height`, `thickness`, `elevation`, `width`/`depth` (`column`), `steps` (`straight`), `start_elevation` / `end_elevation` (`stair`/`ramp`).
     - **Aberturas (`door`/`window`)**: `opening_width`, `opening_height`, `sill_height`, `offset` (com clamp automático).
     - **Superfície para Móveis (`placement_surface`)**: seletor direto `Nenhum` | `Horizontal (Em cima)` | `Vertical (Na lateral)` | `Ambos`. Permite ao jogador decidir na hora se uma ilha, pilar ou mureta aceita móveis em cima, dos lados, em ambos ou em nenhum.
     - **Aparência**: seletor de `material` (presets do `PlantaMaterialLibrary.cs`) e `opacity` (`glass_wall`).
     - **Ações**: `Duplicar` e `Deletar`.
   - **Sincronização de móveis vinculados ao editar**:
     - Quando uma parede/ilha é movida, redimensionada ou tem sua espessura alterada, os móveis em `SurfaceMountedAttachment` são reposicionados/re-projetados na superfície atualizada; se a nova área não comportar mais o móvel (ou a propriedade `placement_surface` passar a rejeitá-lo, ou abrir uma porta onde havia um quadro), os móveis incompatíveis são removidos junto com registro no `Undo`.

---

### 4.5. Evoluções Essenciais de Geometria, Raycast e Conforto VR

1. **Pausar Locomoção / Giro do XR Origin durante ajustes com Thumbstick**:
   - Hoje `FurniturePlacementController` e `BlueprintPlacementController` usam os thumbsticks (`LeftHand`/`RightHand`) para rotacionar a prévia, o que concorre com o movimento/giro do próprio jogador no `XR Origin`.
   - Criar um coordenador leve (`XRLocomotionLock` ou integração no `CatalogMenuController` / controladores de colocação e edição) que desabilita temporariamente os providers de `SnapTurn` / `ContinuousTurn` / `ContinuousMove` durante o arraste/rotação ativa de móveis, plantas, elementos ou alças, restaurando-os imediatamente ao soltar ou cancelar.
2. **Triangulação Real (Ear Clipping) e Múltiplos `void`s por Laje**:
   - Substituir a triangulação em leque (*fan*) de `PlantaGeometry.BuildPrismMesh()` e `BuildSurfaceMesh()` por **Ear Clipping**, garantindo suporte a pisos, tetos, patamares e vãos côncavos (em formato "L", "T" ou "U") sem faces invertidas.
   - Refatorar `PlantaBuilder.BuildSurfaceWithVoids()` (que hoje para no primeiro `void` encontrado e exige retângulos alinhados aos eixos) para suportar **múltiplos `void`s** na mesma laje (por subdivisão de grade 2D de retângulos ou algoritmo booleano/recorte em polígonos).
3. **Ray Visual de Construção, `LayerMask` Seguro e Validação Anti-Aprisionamento**:
   - Evoluir `CatalogPlacementRay.cs`:
     - Ignorar automaticamente o collider/layer do jogador (`CharacterController` / `XR Origin`) e prévias temporárias no `Physics.Raycast` (em vez de usar `~0` irrestrito).
     - Exibir um feixe (`LineRenderer`) + retícula de impacto no `hit.point` sempre que o menu estiver minimizado em modo de colocação, edição ou exclusão, facilitando mirar em alças e superfícies pequenas em VR.
   - Adicionar **validação anti-aprisionamento** no `PlantaElementPlacementController` e `PlantaElementEditorController`: ao colocar ou mover paredes, ilhas e pilares, verificar sobreposição com a cápsula do `CharacterController` do jogador (exibindo prévia inválida/vermelha e impedindo confirmar enquanto o jogador estiver dentro do volume da parede).

---

## 5. Resumo dos Arquivos Afetados e Novos Scripts

### Arquivos Existentes a Modificar

| Arquivo | Alterações Principais |
|---|---|
| `Assets/Scripts/Planta/PlantaSchema.cs` | Adicionar `placement_surface` (`none`/`horizontal`/`vertical`/`both`) em `WallData`, `FloorData` e `StairData`, `rotation_y` opcional em `WallData` (colunas) e helpers de conversão com `PlantaElementType`. |
| `Assets/Scripts/Planta/PlantaPlacementSurface.cs` | Substituir/estender com `PlacementOrientationFlags` (`None`, `Horizontal`, `Vertical`, `Both`) e método `AcceptsFurniture(...)` baseado na normal de impacto. |
| `Assets/Scripts/Planta/PlantaGeometry.cs` | Anexar `PlantaPlacementSurface` com as flags corretas em paredes, blocos/ilhas, colunas, lajes e patamares; construir sob `PlantaElementHandle` com `scale = (1,1,1)`; substituir triangulação *fan* por Ear Clipping. |
| `Assets/Scripts/Planta/PlantaBuilder.cs` | Suportar `PlantaElementType` (incluindo `"island"`/`"block"`), suportar múltiplos `void`s por laje, gerar `PlantaEditableDocument` e `PlantaElementHandle` por elemento e expor construção/atualização física unitária. |
| `Assets/Scripts/FurnitureData.cs` | Adicionar `PlacementOrientationFlags placementSurface` (`Horizontal`, `Vertical`, `Both`), `surfaceOffset`, `wallLocalForward` e `allowWallRollRotation`. |
| `Assets/Scripts/FloorSnapConstraint.cs` | Evoluir para `SurfaceSnapConstraint` (suporte dinâmico a topo horizontal de piso/ilha e faces verticais de parede/bloco ao agarrar e soltar). |
| `Assets/Scripts/FurnitureInfoUI.cs` | Adaptar posição da ficha técnica para objetos presos em faces verticais. |
| `Assets/Scripts/Catalog/CatalogPlacementRay.cs` | Ignorar collider/layer do jogador, adicionar feixe visual (`LineRenderer`) e retícula de impacto durante colocação/edição/exclusão. |
| `Assets/Scripts/Catalog/CatalogDefinition.cs` | Adicionar `StructureCatalogEntry[] structures` cobrindo paredes, janelas, portas, ilhas/blocos, pilares, pisos, tetos, vãos, escadas, rampas e patamares. |
| `Assets/Scripts/Catalog/FurniturePlacementController.cs` | Validação unificada `Horizontal`/`Vertical`, alinhamento pela normal, teste dos 4 cantos (tanto no tampo de ilhas quanto em paredes), `OverlapBox` rotacionado correto, registro de `SurfaceMountedAttachment` e pausa do giro/locomoção XR durante rotação. |
| `Assets/Scripts/Catalog/BlueprintPlacementController.cs` | Pausar giro/locomoção XR enquanto rotaciona a prévia da planta com o thumbstick. |
| `Assets/Scripts/Catalog/BlueprintRuntimeController.cs` | Expor `PlantaEditableDocument` ativo e criar documento vazio sob demanda quando o usuário construir do zero. |
| `Assets/Scripts/Catalog/CatalogMenuController.cs` | Adicionar aba `Construir`, ferramentas `Editar`/`Deletar`, `Desfazer`/`Refazer` e opções de Snap. |
| `Assets/Scripts/Catalog/Editor/CatalogMenuSetupEditor.cs` & `Assets/Editor/VRAutoSetup.cs` | Configurar `placementSurface` nos prefabs de móveis e marcar paredes da sala modelo com `PlantaPlacementSurface(Vertical)`. |

### Novos Scripts Sugeridos

1. `Assets/Scripts/Planta/PlacementOrientationFlags.cs` — Enum `[Flags]` compartilhado (`None`, `Horizontal`, `Vertical`, `Both`).
2. `Assets/Scripts/Planta/PlantaElementType.cs` — Enum unificado de elementos (`SolidWall`, `DoorWall`, `WindowWall`, `HalfWall`, `Island`, `GlassWall`, `Column`, `Floor`, `Ceiling`, `Void`, `StraightStair`, `Ramp`, `Landing`) e `PlantaElementTypeUtility`.
3. `Assets/Scripts/Planta/PlantaEditableDocument.cs` — Documento vivo (`PlantaRoot`), CRUD completo (paredes, blocos/ilhas, pisos, tetos, vãos, escadas, rampas, patamares), recorte dinâmico de `void`, exclusão em cascata e exportação JSON.
4. `Assets/Scripts/Planta/PlantaElementHandle.cs` — Contêiner por elemento (`scale = 1,1,1`), reconstrução unitária e registro de móveis dependentes.
5. `Assets/Scripts/SurfaceMountedAttachment.cs` — Vínculo de cada móvel ao `PlantaElementHandle` (parede, ilha, pilar ou piso) para movimentação sincronizada e remoção em cascata.
6. `Assets/Scripts/Catalog/XRLocomotionLock.cs` — Pausa e restaura com segurança providers de locomoção/giro do `XR Origin` durante rotação e manipulação com thumbstick.
7. `Assets/Scripts/Catalog/PlantaElementPlacementController.cs` — Colocação em runtime de todos os tipos (1 etapa, 2 pontos, retângulo 2 cantos, inserção de porta/janela em parede existente, snap de grade/vértices/ângulos e validação anti-aprisionamento).
8. `Assets/Scripts/Catalog/PlantaElementEditorController.cs` — Seleção, destaque, alças 3D, exclusão em cascata, validação anti-aprisionamento e pilha `Undo/Redo`.
9. `Assets/Scripts/Catalog/PlantaElementInspectorUI.cs` — Painel World Space para editar propriedades do elemento selecionado (incluindo seletor `Horizontal`/`Vertical`/`Ambos`/`Nenhum`).

---

## 6. Ordem Recomendada de Implementação

1. **Etapa 1 — Enums Base, Superfícies `Horizontal`/`Vertical`, Ilhas e Móveis de Parede**
   - Criar `PlacementOrientationFlags` e `PlantaElementType` (+ `PlantaElementTypeUtility`) e atualizar `PlantaSchema`, `PlantaPlacementSurface`, `PlantaGeometry` e `PlantaBuilder` para marcar pisos, **ilhas/blocos (`half_wall`, `island`, `column`)** e paredes.
   - Atualizar `FurnitureData`, `FurniturePlacementController` (checando `Horizontal` em cima de pisos/ilhas e `Vertical` em paredes/laterais), `SurfaceSnapConstraint`, `FurnitureInfoUI` e `CatalogPlacementRay` (feixe visual + filtro de collider do jogador) + `XRLocomotionLock`.
   - Testar no XR Device Simulator: cadeira/cama no chão, item decorativo **em cima da ilha da cozinha** (`w_t_ilha_cozinha`), e quadro na parede sem girar a câmera junto.
2. **Etapa 2 — Estrutura Editável da Planta (`PlantaEditableDocument`, Ear Clipping e Múltiplos Voids)**
   - Encapsular todos os elementos (`walls`, `floors`, `stairs`) em `PlantaElementHandle` (`scale = 1,1,1`), mantendo o `PlantaRoot` vivo.
   - Implementar triangulação por **Ear Clipping** no `PlantaGeometry` e suporte a **múltiplos `void`s** no `PlantaBuilder`, validando todos os JSONs em `Assets/StreamingAssets/`.
3. **Etapa 3 — Colocação Completa em Runtime (`Construir`)**
   - Estender `CatalogDefinition` e `CatalogMenuController` com a aba `Construir`.
   - Implementar `PlantaElementPlacementController` para paredes, portas, janelas, ilhas/blocos, pilares, pisos, tetos, vãos, escadas, rampas e patamares (com snap, feixe/retícula e bloqueio sobre o `CharacterController`).
4. **Etapa 4 — Edição, Exclusão em Cascata, Undo/Redo e Exportação JSON**
   - Implementar `PlantaElementEditorController`, alças 3D, `PlantaElementInspectorUI`, `SurfaceMountedAttachment` (remoção automática dos móveis ao deletar parede/ilha/piso + restauração no `Undo`) e `ExportToJson()`.

---

## 7. Riscos Técnicos e Cuidados em VR (Quest / OpenXR)

- **Escala de `Cube` em paredes**: como `CreateWallSegment()` usa `localScale` não uniforme no cubo, nunca parenteie móveis ou alças diretamente ao cubo da malha — use sempre o `PlantaElementHandle` pai com escala `(1, 1, 1)`.
- **CharacterController e física em runtime**: ao criar, mover ou deletar uma parede com o jogador dentro da cena, é obrigatório chamar `Physics.SyncTransforms()` e configurar o `Rigidbody` cinemático do novo `BoxCollider` (como `PlantaBuilder.EnsureCollisionBody()` já faz), além de evitar que o jogador crie uma parede exatamente sobre a própria cápsula do `CharacterController`.
- **Conforto e precisão do Ray em VR**: mãos tremem levemente em VR; sem snap de grade (ex: `0.10m`) e snap de cantos/ângulos ortogonais, fechar duas paredes perfeitamente a 90° seria frustrante. O snap deve ser ativo por padrão com opção de desativar.
- **Múltiplos andares (`elevation`)**: móveis de chão e novas paredes devem capturar a elevação do piso atingido pelo ray (`hit.point.y` ou `FloorData.elevation + thickness` do `PlantaElementHandle` atingido), permitindo editar tanto o térreo quanto andares superiores.
