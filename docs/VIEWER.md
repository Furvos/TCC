# Visualizador 3D (Unity)

Visualizador dos mapas gerados (formato `docs/MAP_FORMAT.md`, `schemaVersion` 1). Só lê arquivos: não depende do C# do gerador.

- **Unity:** 6000.3.10f1 (Unity 6.3 LTS), D-047.
- **Pipeline:** Built-in Render Pipeline. Nenhum pacote extra: funciona com o Input Manager antigo e com o Input System novo (D-048).
- **Código:** `viewer-unity/Assets/Viewer/`. **Mapas de exemplo:** `viewer-unity/Assets/StreamingAssets/samples/`.

## Abrir o projeto

1. No Unity Hub: **New project → 3D (Built-In Render Pipeline)**, versão 6000.3.10f1, local `E:\iCev\TCC\TCC\viewer-unity`.
   - Se o Hub não aceitar criar numa pasta que já existe, crie o projeto em outra pasta e copie para dentro dela `Assets/Viewer` e `Assets/StreamingAssets` do repositório.
2. Abra qualquer cena (a `SampleScene` serve) e dê **Play**. O visualizador se monta sozinho: câmera, luz, HUD, e carrega o primeiro mapa de `StreamingAssets/samples`.
3. Opcional: menu **TCC → Criar BiomeConfig editável** cria `Assets/Viewer/Resources/BiomeConfig.asset`. Nele se ajustam altura, cor e navegabilidade de cada bioma, a escala de altura e a suavização. Sem o asset, valem os padrões do código.

Pastas `Library/`, `Temp/`, `Logs/` e `UserSettings/` estão no `.gitignore`. As capturas vão para `viewer-unity/Screenshots/`, que também fica fora do git.

## Uso

| Tecla | Ação |
|---|---|
| PgDn / PgUp | Próximo / anterior mapa da pasta |
| Tab | Alterna voo ↔ a pé (a pé começa no spawn, olhando para o objetivo) |
| Voo: botão direito + mouse, WASD, Q/E, Shift, roda | Olhar, mover, descer/subir, ×3, velocidade |
| A pé: mouse, WASD, Espaço, Shift, Esc | Olhar, andar, pular, correr, soltar o cursor |
| O | Vista de cima ortográfica (WASD move, roda dá zoom); O de novo volta |
| P / M / V | Caminho A\* / marcadores de spawn e objetivo / células com violação |
| H | Mostra ou esconde o HUD |
| B | Terreno contínuo ↔ blocos (grade crua, para depuração) |
| [ / ] | Menos / mais passes de suavização |
| C | Comparação: todos os grupos com o mesmo seed e tamanho, lado a lado (G1, G2, G3, GA1, G4) |
| F12 | Captura da vista atual em 4× a resolução da janela |
| K | Captura padronizada: vista de cima ortográfica enquadrando o(s) mapa(s), sem HUD, 4× |
| R | Recarrega a lista e o mapa atual |

- **Pasta:** o campo no topo do painel esquerdo aceita qualquer pasta (ex.: `E:\iCev\TCC\TCC\results\phase6-g3-32-v2\maps`). A busca de `.json` é recursiva; arquivos com "schema" no nome são ignorados. A pasta escolhida fica salva. "Exemplos" volta para os mapas de exemplo.
- **Recarga automática:** a cada 2 s a lista é atualizada; se o arquivo aberto mudar no disco, é recarregado.
- **Erros:** arquivo inválido ou com `schemaVersion` diferente de 1 mostra a mensagem em vermelho no HUD, sem fechar o visualizador.
- **HUD:** grupo, config, seeds, tamanho, factível ou não, violações e métricas do arquivo (números grandes com ponto de milhar).

## Cores e alturas padrão

| Bioma | Altura (× escala 1,5) | Cor | Navegável |
|---|---|---|---|
| grass | 0 | verde-claro | sim |
| forest | 0,15 | verde-escuro | sim |
| hill | 0,7 | ocre | sim |
| mountain | 2,5 | cinza-marrom | não |
| river | −0,4 | azul | não |
| lake | −0,6 | azul-escuro | não |
| sand | −0,08 | areia | sim |
| path | 0,02 | laranja | sim |
| bridge | 0,05 | marrom | sim |
| border | 1,2 | quase preto | não |

Overlays: caminho em branco; spawn amarelo (cilindro); objetivo vermelho (esfera); violações em cubos — rio vermelho, montanha magenta, conectividade laranja, estrada ciano.

## Como o terreno é montado (D-049)

- Célula (x, y) do arquivo ocupa X ∈ [x, x+1] e Z ∈ [H−y−1, H−y] no mundo: a linha 0 do arquivo fica ao norte, como nas figuras do artigo.
- **Contínuo:** cada canto da grade recebe a média das alturas das células vizinhas; depois, passes de suavização laplaciana (padrão 2, força 0,5). Cada célula mantém a cor sólida do bioma.
- **Blocos:** cada célula é um prisma na altura do bioma, com laterais onde a vizinha é mais baixa.
- Malha em pedaços de 64×64 células, cada um com `MeshCollider`. Assim, mapas de 256×256 (Fase 8) ficam em 16 pedaços.
- **Modo a pé (D-050):** o jogador usa `CharacterController` (gravidade, colisão com o terreno). Além disso, não entra em célula não navegável (água, montanha, borda): o movimento em cada eixo é cortado quando a célula de destino não é navegável. A montanha alta já barra pela colisão; a regra cobre a água, que fica abaixo do chão.

## Mapas de exemplo

| Pasta | Conteúdo |
|---|---|
| `samples/32x32` | Fase 6, seed 10.000.025: G1, G2, G3 e GA1 (G3 e GA1 factíveis) |
| `samples/64x64` | Fase 6, seed 10.000.023: G1, G2 e G3 (nenhum factível) |
| `samples/evolucao-g3-32` | G3 32×32, seed 10.000.025, gerações 60 a 299.960 (fica factível entre 50.010 e 150.010) |
| `samples/evolucao-g3-64` | G3 64×64, seed 10.000.023, gerações 60 a 299.960 |

Para comparar os grupos, abra um mapa de `32x32` ou `64x64` e aperte C. Os snapshots de evolução ficam fora da comparação.

## Verificação

O código foi compilado fora da Unity, contra uma imitação da API (modos Input Manager e Input System), e o leitor de mapas foi testado com os 19 mapas de exemplo e com o `map.schema.v1.json` (que deve dar erro de formato). O teste dentro da Unity (Play, 64×64 em menos de 1 s, modo a pé, capturas) fica com o Nícolas, no portão do viewer.
