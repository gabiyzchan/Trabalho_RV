# Trabalho RV — Decoração & Arquitetura

Protótipo em Realidade Virtual para visualização de plantas arquitetônicas, exploração de ambientes e decoração com móveis 3D importados.

O projeto usa Unity 6, OpenXR, XR Interaction Toolkit e suporte para Meta Quest.

## Requisitos

- **Unity:** `6000.6.11f1`
- **XR Interaction Toolkit:** `3.7.0`
- **Input System:** `1.20.1`
- **Render Pipeline:** Built-in Render Pipeline
- **Plataforma:** OpenXR e Meta Quest
- **Módulos recomendados no Unity Hub:**
  - Android Build Support;
  - OpenJDK;
  - Android SDK & NDK Tools.

O projeto inclui o XR Device Simulator para testes sem headset.

## Abrir o projeto

1. Clone o repositório ou abra a pasta baixada pelo GitHub Desktop.
2. No Unity Hub, selecione **Add > Add project from disk**.
3. Escolha a pasta `Trabalho_RV`.
4. Abra o projeto com a versão `6000.6.11f1`.
5. Abra a cena:

```text
Assets/Scenes/SampleScene.unity
```

A primeira abertura pode demorar enquanto a Unity recria a pasta `Library` e importa os pacotes.

## Configuração inicial da cena

No menu superior da Unity, execute:

```text
Trabalho RV > 1. Configurar Quest e Cena Inicial
```

Esse comando:

- configura Player Settings para Meta Quest;
- usa Linear Color Space;
- configura IL2CPP e ARM64;
- configura Android API 32;
- cria ou amplia `Piso_Ambiente` para aproximadamente `30m x 30m`;
- adiciona suporte de teleporte ao piso;
- adiciona `PlantaPlacementSurface` ao piso;
- cria o Canvas da ficha técnica dos móveis.

Depois execute:

```text
Trabalho RV > 2. Adicionar XR Origin, Simulador e Cadeira
```

Esse comando adiciona:

- `XR Origin (XR Rig)`;
- `XR Device Simulator`;
- `XR Interaction Manager`;
- cadeira de exemplo interativa.

Salve a cena com `Ctrl + S` depois da configuração.

## Catálogo VR

O catálogo é controlado pelos scripts em:

```text
Assets/Scripts/Catalog/
```

O arquivo principal do catálogo é:

```text
Assets/Catalog/CatalogDefinition.asset
```

### Criar ou atualizar os assets do catálogo

Execute:

```text
VR Catalog > Create Initial Catalog Setup
```

Esse comando cria ou atualiza:

```text
Assets/Prefabs/Furniture/Cadeira_Jantar.prefab
Assets/Prefabs/Furniture/cama.prefab
Assets/Catalog/CatalogDefinition.asset
```

Os prefabs dos móveis recebem:

- modelo visual;
- `BoxCollider`;
- `Rigidbody`;
- `FurnitureData`;
- `FloorSnapConstraint`;
- `XRGrabInteractable`;
- eventos de seleção e soltura.

### Adicionar o menu à cena

Execute:

```text
VR Catalog > Add Catalog Menu To Current Scene
```

O objeto criado será:

```text
VR Catalog Menu
```

O Canvas do menu é criado automaticamente durante o Play Mode. Ele fica preso à câmera, no lado esquerdo da visão.

O menu possui:

- botão de abertura no canto inferior esquerdo;
- abas `FURNITURE` e `BLUEPRINTS`;
- cards gerados pelo catálogo;
- botão `X`;
- feedback de erros e operações;
- arraste de móveis para o mundo;
- arraste de plantas para o mundo;
- rotação de móveis e plantas pelo thumbstick.

O menu é ocultado durante a colocação de um móvel ou planta e reabre depois que a operação termina ou é cancelada.

## Previews dos cards

As imagens são sprites separados dos modelos e JSONs.

Coloque os previews dos móveis em:

```text
Assets/UI/Previews/Furniture/
```

Coloque os previews das plantas em:

```text
Assets/UI/Previews/Blueprints/
```

Nomes sugeridos:

```text
Assets/UI/Previews/Furniture/cadeira_jantar.png
Assets/UI/Previews/Furniture/cama.png
Assets/UI/Previews/Blueprints/planta_teste.png
Assets/UI/Previews/Blueprints/casa_moderna_duplex_vr.png
Assets/UI/Previews/Blueprints/villa_contemporanea_3_niveis.png
Assets/UI/Previews/Blueprints/mansao_contemporanea_3_niveis.png
```

Importe as imagens na Unity como `Sprite (2D and UI)`. O catálogo pode funcionar sem preview, mas o card ficará sem imagem.

## Móveis disponíveis

Os modelos originais estão em:

```text
Assets/Models/Cadeira_Jantar.fbx
Assets/Models/cama.fbx
```

Os prefabs interativos ficam em:

```text
Assets/Prefabs/Furniture/
```

Ao colocar um móvel pelo menu:

1. Abra a aba `FURNITURE`.
2. Pressione e segure o card com o ray do controller.
3. Arraste até uma superfície válida.
4. Use o thumbstick para girar o móvel.
5. Solte o gatilho para confirmar.

O móvel não é criado enquanto o gatilho continua pressionado.

Uma posição inválida não cria o móvel e exibe uma mensagem.

Depois de colocado, o móvel continua com:

- interação por `XRGrabInteractable`;
- colisão;
- `FurnitureData`;
- painel de ficha técnica;
- alinhamento no chão;
- rotação X/Z limitada para mantê-lo em pé.

## Plantas disponíveis

Os arquivos JSON ficam em:

```text
Assets/StreamingAssets/
```

Plantas cadastradas atualmente:

```text
planta_teste.json
casa_moderna_duplex_vr.json
villa_contemporanea_3_niveis.json
mansao_contemporanea_3_niveis.json
```

### Planta de teste

```text
Assets/StreamingAssets/planta_teste.json
```

Contém paredes, portas, janela, vidro, meia-parede, coluna, escada e rampa.

### Casa Moderna Duplex

```text
Assets/StreamingAssets/casa_moderna_duplex_vr.json
```

Contém:

- térreo;
- deck;
- pavimento superior;
- pé-direito duplo;
- divisórias de vidro;
- lavabo;
- escada em U;
- patamar intermediário;
- rampa de acessibilidade;
- paredes em diferentes elevações.

### Villa Contemporânea 3 Níveis

```text
Assets/StreamingAssets/villa_contemporanea_3_niveis.json
```

Contém três níveis, dois conjuntos de escadas em U, vãos, varanda, deck, rampas, vidro, pilares e divisões internas.

### Mansão Contemporânea 3 Níveis

```text
Assets/StreamingAssets/mansao_contemporanea_3_niveis.json
```

Contém:

- garagem subterrânea;
- térreo social;
- varanda gourmet;
- deck inferior;
- pavimento superior;
- vãos de escada;
- pé-direito duplo no living;
- portas de garagem;
- grandes esquadrias;
- fachadas de vidro;
- lavabo;
- cozinha com ilha;
- pilares;
- quartos e banheiros;
- escadarias entre níveis;
- acesso ao deck inferior.

### Colocar uma planta

1. Abra a aba `BLUEPRINTS`.
2. Pressione e segure o card da planta.
3. Arraste o contorno para o chão.
4. Gire usando o thumbstick.
5. Solte o gatilho para confirmar.
6. A planta atual será substituída somente depois da confirmação.

A planta não reposiciona o jogador pelo `player_spawn` quando é colocada pelo menu.

## Formato dos JSONs

O gerador aceita:

### Paredes

```text
solid
 door
window
half_wall
glass_wall
column
```

As paredes podem usar `elevation`, `height`, `thickness`, `material`, portas, janelas e opacidade de vidro.

### Pisos

```text
floor
ceiling
void
```

O `void` é aplicado quando o recorte é retangular, alinhado aos eixos e está na mesma elevação do piso que será recortado.

### Escadas

```text
straight
landing
ramp
```

Escadas retas geram degraus visuais e uma superfície inclinada contínua para locomoção. Patamares usam uma superfície superior de colisão sem bordas laterais que possam prender o jogador.

### Spawn

O sistema aceita os dois formatos:

```json
"player_spawn": {
  "position": [2.0, 1.6, 1.5],
  "rotation_y": 0.0
}
```

ou:

```json
"player_spawn": {
  "x": 2.0,
  "y": 1.6,
  "z": 1.5,
  "rotation_y": 0.0
}
```

## Materiais

Os materiais podem ser associados manualmente no `PlantaMaterialLibrary`.

Quando não há mapeamento manual, o sistema cria cores padrão para nomes conhecidos, como:

```text
plaster_white
brick_exposed
wood_parquet
wood_oak
porcelain_concrete
porcelain_travertine
wood_deck
concrete_exposed
polished_concrete
stone_slate
stone_travertine
granite_black
marble_black
clear_glass
tempered_glass
```

Materiais desconhecidos continuam gerando a geometria, mas recebem uma cor cinza genérica.

## Colisões e locomoção

A planta gera colliders para:

- paredes;
- portas e janelas;
- pilares;
- pisos;
- tetos;
- escadas;
- rampas;
- patamares.

O `PlantaBuilder` também:

- força os colliders como não-trigger;
- atualiza a cena física depois de mover a planta;
- configura o `CharacterController`;
- usa `Slope Limit` de pelo menos 50 graus;
- usa `Step Offset` de aproximadamente 0.45m.

Para testar colisão, use a locomoção contínua pelo thumbstick. Teleporte e movimento físico da cabeça podem atravessar paredes virtuais por não passarem pelo `CharacterController`.

## Controles no XR Device Simulator

O XR Device Simulator possui dois tipos diferentes de movimento.

### Movimento do HMD ou controller

Quando o HMD ou o controller está selecionado, `WASD` pode mover diretamente o dispositivo simulado. Esse movimento não testa a colisão do jogador.

### Simular o thumbstick de locomoção

Para testar a colisão corretamente:

1. Pressione `I` para selecionar `Controller`.
2. Selecione o controller esquerdo.
3. Pressione `3` para desativar o `Device Position Target`.
4. Pressione `1` para ativar o `Primary 2D Axis Target`.
5. Use `W`, `A`, `S` e `D` para simular o thumbstick primário.
6. Caminhe contra paredes e suba escadas usando esse modo.

Outros comandos:

```text
M              Abrir/fechar o menu do catálogo
X              Fechar o menu pela interface
I              Selecionar Controller no XR Device Simulator
U              Selecionar HMD no XR Device Simulator
1              Alternar Primary 2D Axis Target
2              Alternar Secondary 2D Axis Target
3              Alternar Device Position Target
Setas          Girar móveis ou plantas durante a colocação
Space          Soltar item em testes de arraste
Escape         Cancelar colocação de planta
```

## Scripts principais

### Móveis e ficha técnica

```text
Assets/Scripts/FurnitureData.cs
Assets/Scripts/FurnitureInfoUI.cs
Assets/Scripts/FloorSnapConstraint.cs
```

### Catálogo e colocação

```text
Assets/Scripts/Catalog/CatalogDefinition.cs
Assets/Scripts/Catalog/CatalogMenuController.cs
Assets/Scripts/Catalog/CatalogMenuInput.cs
Assets/Scripts/Catalog/FurniturePlacementController.cs
Assets/Scripts/Catalog/BlueprintPlacementController.cs
Assets/Scripts/Catalog/BlueprintRuntimeController.cs
Assets/Scripts/Catalog/BlueprintFootprintUtility.cs
Assets/Scripts/Catalog/CatalogPlacementRay.cs
```

### Geração da planta

```text
Assets/Scripts/Planta/PlantaSchema.cs
Assets/Scripts/Planta/PlantaBuilder.cs
Assets/Scripts/Planta/PlantaGeometry.cs
Assets/Scripts/Planta/PlantaMaterialLibrary.cs
Assets/Scripts/Planta/PlantaPlacementSurface.cs
Assets/Scripts/Planta/PlantaVisualOnly.cs
```

## Limitações conhecidas

- `void` funciona melhor com polígonos retangulares alinhados aos eixos.
- A prévia do blueprint usa o maior polígono do tipo `floor` como contorno principal.
- Polígonos côncavos ou recortes complexos podem precisar de triangulação mais avançada.
- Os JSONs em `StreamingAssets` são carregados diretamente por caminho durante o teste no Editor. Para Android, arquivos externos devem ser carregados com `UnityWebRequest` ou convertidos para assets apropriados.
- Previews 2D não são gerados automaticamente.
- O catálogo usa referências diretas aos prefabs, sprites e JSONs.

## Teste recomendado

1. Execute `Trabalho RV > 1. Configurar Quest e Cena Inicial`.
2. Execute `Trabalho RV > 2. Adicionar XR Origin, Simulador e Cadeira`.
3. Execute `VR Catalog > Create Initial Catalog Setup`.
4. Execute `VR Catalog > Add Catalog Menu To Current Scene`.
5. Salve a cena.
6. Entre em Play Mode.
7. Pressione `M`.
8. Teste primeiro um móvel.
9. Teste `planta_teste`.
10. Teste a `Casa Moderna Duplex VR`.
11. Teste a `Villa Contemporânea 3 Níveis`.
12. Teste a `Mansão Contemporânea 3 Níveis`.
13. Para colisões, use o thumbstick simulado, não o movimento direto do HMD.
