# Trabalho RV — Decoração & Arquitetura (Unity 6 + Meta Quest)

Protótipo em Realidade Virtual para visualização de ambientes em planta e decoração com modelos importados do SketchUp 3D Warehouse.

## Requisitos
- **Unity:** `6000.6.11f1` (Unity 6)
- **Módulos recomendados no Unity Hub:** `Android Build Support` (OpenJDK, Android SDK & NDK) para gerar `.apk` para o Meta Quest.
- **Testes sem os óculos:** O projeto já inclui o **XR Device Simulator** configurado na cena para testar no PC com mouse e teclado.

## Como abrir o projeto (para outros membros)
1. Clone este repositório (ou baixe via GitHub Desktop).
2. No **Unity Hub**, clique em **Add > Add project from disk** e selecione a pasta `Trabalho_RV`.
3. Abra com a versão **`6000.6.11f1`** (a primeira abertura demora alguns minutos porque o Unity gera a pasta `Library` e baixa os pacotes listados em `Packages/manifest.json`).
4. Abra a cena principal em `Assets/Scenes/SampleScene.unity`.

## Ferramentas prontas no menu `Trabalho RV`
O script [Assets/Editor/VRAutoSetup.cs](Assets/Editor/VRAutoSetup.cs) cria o menu **`Trabalho RV`** na barra superior do Unity:
- **1. Configurar Quest e Cena Inicial:** Configura PlayerSettings para Meta Quest (`Linear`, `IL2CPP`, `ARM64`, `Android API 32`), cria o piso com teletransporte e o painel 3D da ficha técnica.
- **2. Adicionar XR Origin, Simulador e Cadeira:** Adiciona `XR Origin (XR Rig)`, `XR Device Simulator` e a cadeira de exemplo.
- **3. Transformar Selecionado em Móvel Interativo:** Selecionando qualquer `.fbx` colocado na cena (`Hierarchy`), adiciona `BoxCollider`, `Rigidbody` (`ContinuousDynamic`), `XRGrabInteractable` (`VelocityTracking`), `FloorSnapConstraint` e `FurnitureData` (com dimensões calculadas em cm).
- **4. Criar Sala Modelo (Paredes, Materiais e Luz):** Cria paredes base, materiais editáveis em `Assets/Materials/`, luz interna e `Reflection Probe`.
- **5. Extrair Materiais e Texturas do Selecionado:** Extrai materiais e texturas embutidas de arquivos `.fbx` para `Assets/Materials/<Modelo>/`.

## Scripts principais (`Assets/Scripts/`)
- `FurnitureData.cs` — Armazena nome, marca, dimensões, preço e descrição do móvel.
- `FurnitureInfoUI.cs` — Controla o painel flutuante 3D que acompanha o móvel e exibe sua ficha técnica.
- `FloorSnapConstraint.cs` — Mantém o móvel em pé, impede atravessar paredes (`VelocityTracking`) e apoia no chão ao soltar.

## Controles no PC (XR Device Simulator)
- **Botão direito do mouse + mover:** Olhar em volta
- **`W` `A` `S` `D`:** Andar
- **Segurar `Shift` + mover mouse:** Mover controle direito
- **`G`:** Pegar / mover móvel
- **Botão esquerdo do mouse ou `T`:** Clicar em botões da UI (como "Fechar")
