# Technical Design: Menu de Catálogo VR

## Status

- **Tipo:** Nova funcionalidade
- **Estado:** Aprovada e em implementação
- **Escopo inicial:** Uma planta JSON e vários móveis 3D
- **Plataforma:** Unity 6000.6.11f1, Built-in Render Pipeline
- **XR:** OpenXR + XR Interaction Toolkit 3.7.0 + Input System

## Objetivo

Criar um menu de catálogo fixo na visão do jogador, acessível por controles VR, que permita:

- abrir e fechar o menu pelo botão de menu do controle esquerdo ou pelo clique do thumbstick esquerdo;
- fechar o menu pelo botão `X` da interface;
- alternar entre as abas `Furniture` e `Blueprints`;
- arrastar móveis 3D do catálogo para o mundo;
- impedir a criação de móveis em posições inválidas e exibir uma mensagem ao jogador;
- selecionar uma planta JSON;
- visualizar a área ocupada pela planta como um contorno sobre o chão;
- mover e girar o contorno antes de confirmar;
- confirmar a planta pelo gatilho ou cancelar a colocação por um comando secundário;
- substituir a planta atualmente gerada após a confirmação.

## Decisões de produto

### Menu

- O menu será um Canvas `World Space` filho da câmera ou de um objeto `Camera Offset`.
- O botão de abertura permanecerá visível no canto inferior esquerdo da visão quando o painel estiver fechado.
- A janela ocupará a parte esquerda da visão e não ficará posicionada no mundo.
- O botão de menu do controle esquerdo e o clique do thumbstick esquerdo dispararão a mesma ação `ToggleCatalogMenu`.
- Um botão `X` fechará o painel.
- O menu não fechará automaticamente depois de adicionar um móvel ou confirmar uma operação.

### Móveis

- O arraste começa ao selecionar um card da aba `Furniture` com o ray do controle.
- Durante o arraste, o sistema exibirá uma prévia do móvel no mundo.
- A prévia seguirá o ponto atingido pelo ray em uma superfície válida.
- O móvel definitivo só será instanciado ao soltar em uma posição válida.
- Uma posição inválida não cria o objeto e exibe uma mensagem de erro.
- O prefab definitivo manterá `FurnitureData`, `FloorSnapConstraint`, `Rigidbody` e `XRGrabInteractable`.
- O catálogo poderá adicionar várias cópias do mesmo móvel.

### Planta

- A primeira entrada será `Assets/StreamingAssets/planta_teste.json`, referenciada no catálogo como `TextAsset`.
- O preview da planta será um `Sprite` separado em `Assets/UI/Previews/Blueprints/`.
- Selecionar a planta inicia um modo de posicionamento, sem remover a planta atual.
- O contorno seguirá o ray sobre o chão.
- O thumbstick girará o contorno no eixo Y.
- O gatilho confirmará a posição.
- Um comando secundário cancelará a operação.
- A planta atual só será removida depois da confirmação.
- A troca de planta não moverá o jogador para o `player_spawn` do JSON.

## Arquitetura

```text
CatalogMenuRoot
├── CatalogMenuController
├── CatalogInputController
├── MenuToggleButton
├── CatalogWindow
│   ├── Header
│   │   └── CloseButton
│   ├── TabBar
│   │   ├── FurnitureTabButton
│   │   └── BlueprintsTabButton
│   ├── FurniturePanel
│   │   └── FurnitureScrollView
│   │       └── FurnitureCatalogItem (instâncias)
│   ├── BlueprintsPanel
│   │   └── BlueprintScrollView
│   │       └── BlueprintCatalogItem (instâncias)
│   ├── FeedbackMessage
│   └── PlacementControls
│       ├── ConfirmButton
│       └── CancelButton
└── PlacementPreviewRoot
    ├── FurniturePreview (temporário)
    └── BlueprintFootprintPreview (temporário)

Furniture prefab
├── Visual model
├── Collider
├── Rigidbody
├── XRGrabInteractable
├── FurnitureData
└── FloorSnapConstraint

Runtime services
├── CatalogDefinition
├── FurniturePlacementController
├── BlueprintPlacementController
├── PlacementSurfaceRegistry
└── BlueprintRuntimeController
```

## Componentes e responsabilidades

### `CatalogDefinition`

`ScriptableObject` que mantém as entradas do catálogo.

```text
FurnitureCatalogEntry
├── id: string
├── displayName: string
├── previewSprite: Sprite
└── furniturePrefab: GameObject

BlueprintCatalogEntry
├── id: string
├── displayName: string
├── previewSprite: Sprite
└── jsonAsset: TextAsset
```

O catálogo não usará `Resources.Load` nesta primeira versão. As referências serão diretas no Inspector, permitindo verificar facilmente se cada preview, prefab e JSON está configurado.

### `CatalogMenuController`

Responsável por:

- abrir e fechar a janela;
- manter o estado da aba ativa;
- gerar cards a partir do `CatalogDefinition`;
- alternar Furniture/Blueprints;
- exibir e ocultar mensagens;
- controlar os botões `Confirm` e `Cancel` durante o modo de colocação.

Não será responsável por instanciar móveis ou construir plantas. Essas operações ficarão nos controladores de colocação.

### `CatalogInputController`

Responsável por:

- receber a ação `ToggleCatalogMenu`;
- aceitar as bindings do botão de menu esquerdo e do clique do thumbstick esquerdo;
- encaminhar a ação para `CatalogMenuController`;
- receber o comando secundário de cancelamento;
- garantir que a ação esteja habilitada durante o runtime.

A locomação e o teleporte continuarão usando as ações existentes do XR Origin. A ação do catálogo ficará isolada em um mapa de input próprio ou em um mapa existente dedicado à UI.

### `FurnitureCatalogItem`

Responsável por:

- exibir nome e `previewSprite`;
- iniciar a sessão de arraste quando selecionado;
- encaminhar a entrada `FurnitureCatalogEntry` para `FurniturePlacementController`.

O card não será transformado em `XRGrabInteractable`. O arraste será uma operação de UI que cria uma prévia 3D temporária.

### `FurniturePlacementController`

Fluxo:

1. Recebe uma entrada de catálogo.
2. Cria uma cópia visual temporária do prefab.
3. Desativa física, interação e colisões da cópia.
4. Lança um ray para encontrar uma superfície de colocação.
5. Atualiza a posição da prévia.
6. Marca a prévia como válida ou inválida.
7. Ao soltar:
   - válida: cria o prefab definitivo;
   - inválida: destrói a prévia e solicita uma mensagem ao menu.

A prévia deverá ignorar o próprio menu e os colliders dos móveis durante o raycast. O prefab definitivo usará a altura da superfície atingida para configurar `FloorSnapConstraint.floorY` antes de chamar `SnapToFloor()`.

### `PlacementSurfaceRegistry`

Responsável por definir as superfícies onde móveis e plantas podem ser colocados.

A primeira implementação usará uma combinação de:

- layer dedicada, por exemplo `PlacementSurface`;
- componente marcador nos pisos gerados pelo `PlantaBuilder`;
- `MeshCollider` dos pisos e patamares.

Paredes, tetos e móveis não serão aceitos como superfície de colocação. A validação também poderá usar `Physics.CheckBox` ou `Physics.OverlapBox` para detectar bloqueios antes da confirmação.

### `BlueprintCatalogItem`

Responsável por:

- exibir o nome e o preview da planta;
- iniciar o modo de colocação de blueprint;
- encaminhar o `TextAsset` para `BlueprintPlacementController`.

### `BlueprintPlacementController`

Responsável por:

- carregar e interpretar o JSON sem gerar a planta imediatamente;
- extrair o polígono do piso principal;
- criar o contorno visual no plano XZ;
- mover o contorno com o ray;
- girar o contorno com o thumbstick;
- validar a área;
- confirmar ou cancelar a operação;
- chamar o `BlueprintRuntimeController` depois da confirmação.

O contorno não terá `Rigidbody`, `MeshCollider` ou `XRGrabInteractable`. Ele será visual e não bloqueará o ray.

### `BlueprintRuntimeController`

Responsável por:

- manter a referência ao `PlantaBuilder`;
- controlar a planta atualmente gerada;
- remover a estrutura anterior após confirmação;
- gerar a nova estrutura;
- aplicar a posição e rotação escolhidas ao objeto raiz;
- garantir que `applyPlayerSpawn` fique desabilitado durante a troca feita pelo menu.

O `PlantaBuilder` deverá ser usado como gerador de geometria, mas a troca pela UI não deverá teleportar o jogador.

## Prefabs de móveis

Os modelos existentes serão encapsulados em prefabs próprios em:

```text
Assets/Prefabs/Furniture/Cadeira_Jantar.prefab
Assets/Prefabs/Furniture/cama.prefab
```

Cada prefab deverá ter uma raiz com:

- escala corrigida;
- origem coerente para posicionamento no chão;
- collider simples cobrindo o móvel;
- `Rigidbody` não cinemático;
- `XRGrabInteractable`;
- `FurnitureData` preenchido;
- `FloorSnapConstraint`;
- eventos `Select Entered` e `Select Exited` configurados.

O FBX ficará como filho visual da raiz. Isso evita depender de configurações específicas gravadas na `SampleScene`.

## UI e XR

O Canvas do menu deverá usar:

- `RenderMode = World Space`;
- `CanvasScaler` configurado para VR;
- `GraphicRaycaster`;
- `TrackedDeviceGraphicRaycaster`;
- `ScrollRect` para os cards;
- TextMeshPro para textos.

O `EventSystem` deverá ter apenas um `XRUIInputModule`. O sistema deve reutilizar o EventSystem que já pode ser criado pelo `FurnitureInfoUI`, evitando módulos concorrentes.

O `XR Ray Interactor` que opera o menu deverá ter `UI Interaction` habilitado. Quando estiver em modo de arraste ou posicionamento, o controlador deverá usar um raycast de mundo que ignore o Canvas e encontre apenas as camadas de colocação.

## Input

A ação principal será:

```text
ToggleCatalogMenu
```

Bindings:

- botão de menu do controle esquerdo;
- clique do thumbstick esquerdo.

A rotação da planta usará o eixo horizontal do thumbstick durante o modo `BlueprintPlacement`.

O gatilho será usado para confirmar a colocação. O comando secundário configurado no Input System será usado para cancelar.

As referências das ações deverão ser serializadas por `InputActionReference` ou configuradas por um mapa de input dedicado, em vez de ler diretamente um dispositivo específico no código.

## Imagens de preview

Os previews deverão ser importados como `Sprite (2D and UI)` e ficarão em:

```text
Assets/UI/Previews/Furniture/
Assets/UI/Previews/Blueprints/
```

Exemplos:

```text
Assets/UI/Previews/Furniture/cadeira_jantar.png
Assets/UI/Previews/Furniture/cama.png
Assets/UI/Previews/Blueprints/planta_teste.png
```

O catálogo armazenará referências diretas a esses `Sprite` assets.

## Integração com `PlantaBuilder`

A planta será carregada como `TextAsset`, evitando o uso de `File.ReadAllText` durante o primeiro ciclo de runtime. Isso evita problemas de acesso a `StreamingAssets` em plataformas como Android.

O fluxo de confirmação será:

1. `BlueprintPlacementController` valida a posição e rotação.
2. `BlueprintRuntimeController` remove a planta anterior.
3. O `PlantaBuilder` gera a planta usando o JSON.
4. O objeto raiz gerado recebe a posição e rotação escolhidas.
5. `applyPlayerSpawn` permanece desabilitado.
6. As superfícies geradas recebem a marcação de `PlacementSurface`.

O gerador deve continuar produzindo a hierarquia:

```text
PlantaGerada
├── Walls
├── Floors
└── Stairs
```

## Validação de colocação

### Móveis

Uma posição será válida quando:

- o ray atingir uma superfície marcada como colocável;
- o collider do móvel estiver dentro da área permitida;
- o móvel não estiver sobreposto a uma parede ou outro bloqueador;
- a prévia tiver sido atualizada com uma posição válida.

### Plantas

Uma posição será válida quando:

- o contorno atingir uma superfície colocável;
- a área da planta não estiver fora da superfície permitida;
- a rotação atual não causar uma sobreposição inválida;
- não houver outra planta ocupando a área.

Na primeira versão, a validação deverá priorizar o piso principal e polígonos retangulares, que correspondem ao JSON de teste atual. Polígonos complexos e múltiplos pisos poderão ser ampliados posteriormente.

## Mensagens de feedback

O menu terá um componente de feedback com TextMeshPro. Mensagens previstas:

```text
Não é possível colocar o móvel aqui.
Selecione uma superfície válida.
A área da planta não cabe neste local.
Posição confirmada.
Operação cancelada.
```

A mensagem desaparecerá automaticamente após um intervalo curto ou ao iniciar uma nova operação.

## Ordem de implementação

1. Criar e configurar os prefabs dos móveis.
2. Criar o `CatalogDefinition` e suas entradas.
3. Criar o Canvas World Space e a hierarquia visual do menu.
4. Configurar o EventSystem e o ray interactor para UI.
5. Implementar abertura, fechamento e abas.
6. Implementar cards e geração do catálogo.
7. Implementar arraste e prévia dos móveis.
8. Implementar superfícies e validação.
9. Implementar contorno e rotação da planta.
10. Integrar confirmação com `PlantaBuilder`.
11. Configurar a cena e testar no XR Device Simulator e no headset.

## Critérios de aceitação

- O menu abre pelo botão de menu esquerdo.
- O menu abre pelo clique do thumbstick esquerdo.
- O menu fecha pelos mesmos comandos.
- O menu fecha pelo botão `X`.
- Furniture e Blueprints alternam sem duplicar cards.
- Cadeira e cama aparecem com previews corretos.
- O móvel pode ser arrastado do card até uma superfície válida.
- O móvel não é criado em posição inválida.
- Uma mensagem informa a falha de colocação.
- O móvel criado pode ser agarrado e solto normalmente.
- A ficha técnica do móvel criado continua funcionando.
- A planta possui preview próprio.
- O contorno da planta aparece apenas sobre o chão.
- O contorno acompanha o ray.
- O thumbstick gira o contorno.
- O gatilho confirma a planta.
- O comando secundário cancela a planta.
- A planta anterior só é removida após confirmação.
- A nova planta aparece na posição e rotação confirmadas.
- A troca de planta não reposiciona o jogador.
- O fluxo funciona no XR Device Simulator e em headset OpenXR.

## Riscos e decisões técnicas

### Arraste entre UI e mundo

O EventSystem controla UI e o raycast físico controla o mundo. Por isso, o arraste não deverá depender apenas de `IBeginDragHandler` e `IDragHandler` continuarem ativos depois que o ray deixar o Canvas. O card iniciará uma sessão no controlador de colocação, que continuará atualizando a prévia com o ray de mundo até o release.

### EventSystem duplicado

O `FurnitureInfoUI` cria um EventSystem em runtime quando necessário. O menu deverá detectar e reutilizar o EventSystem existente. Não poderão existir dois `XRUIInputModule` ativos.

### Planta em posição diferente da origem

O gerador atual cria geometrias usando coordenadas do JSON. A integração deverá manter toda a estrutura dentro de um objeto raiz que possa ser movido e rotacionado depois da geração. O jogador continuará fora do fluxo de `player_spawn` ao trocar a planta pelo catálogo.

### Escala e origem dos modelos

Os FBX atuais não são prefabs de catálogo padronizados. Antes do código do menu, a escala, origem e collider de cada prefab precisam ser corrigidos. Caso contrário, o ray poderá posicionar o pivô corretamente enquanto parte do móvel fica abaixo ou acima do chão.

## Plano de teste final

### XR Device Simulator

- botão de menu;
- clique do thumbstick;
- raycast de UI;
- abertura e fechamento;
- arraste dos cards;
- colocação válida e inválida;
- rotação da planta;
- confirmação e cancelamento;
- troca da planta;
- interação posterior com os móveis.

### Headset OpenXR

- legibilidade do Canvas;
- precisão do ray;
- conforto do menu preso à visão;
- resposta dos bindings reais;
- seleção dos cards;
- feedback visual e textual;
- ausência de prévias abandonadas;
- colisão e snap dos móveis gerados.
