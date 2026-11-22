# Formato de mapa — v1

Contrato entre os geradores (Core, Evaluation, Evolution, Experiments) e o visualizador Unity. O viewer lê só estes arquivos e não depende do código dos geradores.

- **JSON Schema:** `samples/map.schema.v1.json`
- **Exemplos:** `samples/g1_32x32_seed{1,2,3}.json`, `samples/g1_64x64_seed{1,2,3}.json` e a prévia `samples/g1_preview.png`
- **Escrita e leitura em C#:** `src/Wfc.IO/MapDocument.cs` (`MapDocumentJson.Write` / `Read`)
- **Renderização 2D em Python:** `python analysis/render_map.py <mapa.json> -o <saida.png>`

Qualquer mudança no formato exige nova `schemaVersion`, documentada aqui e no CHANGELOG (regra 8 do prompt de coordenação).

## Convenções

- Arquivo UTF-8, sem BOM.
- Coordenadas da **grade completa**, incluindo o anel de borda. Num mapa experimental 32×32, `width` = `height` = 34 e a área interna vai de x = 1 a 32.
- `x` cresce para a direita, `y` cresce para baixo. A célula (x, y) está em `tiles[y][x]`.
- Vizinhança de 4 (cima, direita, baixo, esquerda).
- Seeds são inteiros entre 0 e 2^53 − 1, para serem lidos sem perda em qualquer linguagem.

## Campos

| Campo | Tipo | Descrição |
|---|---|---|
| `schemaVersion` | inteiro | Sempre `1` nesta versão. O leitor deve recusar outra versão com erro claro. |
| `width`, `height` | inteiro | Tamanho da grade completa. |
| `borderThickness` | inteiro | Espessura do anel de `border` (1). Área interna = `width − 2·borderThickness`. |
| `spawn`, `goal` | `{x, y}` | Âncoras sorteadas pela seed-base (SPEC 2). Ficam sempre em `grass`. |
| `tileTable` | lista | `id`, `name`, `category`, `baseHeight` (altura base sugerida), `navigable`. O `id` é o valor usado em `tiles`. |
| `tiles` | `int[][]` ou `null` | Grade de módulos. `null` quando o WFC falhou (`V_wfc` = 1). |
| `path` | `[[x, y], …]` ou `null` | Caminho spawn→objetivo em ordem, pontas incluídas. `null` se não há caminho ou se ainda não foi calculado. Preenchido a partir da Fase 2. |
| `violationCells` | objeto | Células em violação por tipo (`conn`, `river`, `mountain`). Vazio até a Fase 2. |
| `metadata.group` | texto | `G1`, `G2`, `G3` ou `G4`. |
| `metadata.seedBase` | inteiro | Seed-base do experimento (define as âncoras). |
| `metadata.wfcSeed` | inteiro | Seed usada pelo WFC deste mapa. No G1 é igual à seed-base. |
| `metadata.config` | texto | Nome da config em `/configs` que gerou o mapa. |
| `metadata.tileset` | texto | Nome do tileset (`hybrid-10`). |
| `metadata.commit` | texto | Hash do commit; `-dirty` se havia alterações; `uncommitted` fora de um repositório git. |
| `metadata.generator` | objeto | `success`, `failureReason` (`None`, `InitialContradiction`, `BacktrackLimit`, `Exhausted`), `contradictions`, `backtracks`, `restarts`, `observations`, `elapsedMs`. |
| `metadata.metrics` | objeto | Nome → número (qualidade e notas). Vazio até a Fase 2. |
| `metadata.violations` | objeto | Nome → número (`V_wfc`, `V_conn`, `V_river`, `V_mountain`). Vazio até a Fase 2. |

## Exemplo resumido

```json
{
  "schemaVersion": 1,
  "width": 34,
  "height": 34,
  "borderThickness": 1,
  "spawn": {"x": 11, "y": 7},
  "goal": {"x": 28, "y": 32},
  "tileTable": [
    {"id": 0, "name": "grass", "category": "plain", "baseHeight": 0, "navigable": true},
    {"id": 9, "name": "border", "category": "border", "baseHeight": 0, "navigable": false}
  ],
  "tiles": [
    [9,9,9,9],
    [9,0,1,9]
  ],
  "path": null,
  "violationCells": {},
  "metadata": {
    "group": "G1", "seedBase": 1, "wfcSeed": 1, "config": "phase1-samples", "tileset": "hybrid-10", "commit": "…",
    "generator": {"success": true, "failureReason": "None", "contradictions": 0, "backtracks": 0, "restarts": 0, "observations": 950, "elapsedMs": 1.2},
    "metrics": {},
    "violations": {}
  }
}
```

(Grade e tabela cortadas; os arquivos reais em `/samples` são completos.)

## Validação

```bash
pip install jsonschema
python -c "import json,glob,jsonschema; s=json.load(open('samples/map.schema.v1.json')); [jsonschema.validate(json.load(open(f)), s) for f in glob.glob('samples/g1_*.json')]; print('ok')"
```
