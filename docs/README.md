# Documentação — FI-2Pop-WFC (TCC)

Índice para navegar o projeto e escrever o artigo. Cada fase tem uma pasta com um `README.md` que responde: o que se queria, o que foi feito, o que saiu, quais decisões foram tomadas, onde estão os arquivos, como reproduzir e o que vale levar para o texto.

## Por onde começar

1. `SPEC.md` — a especificação experimental em vigor (o que é factível, o que é qualidade, as métricas).
2. `DECISIONS.md` — todas as decisões, numeradas e com título (D-001 a D-036).
3. A pasta da fase que interessa (abaixo).

## Fases

| Fase | Pasta | Estado | Em uma frase |
|---|---|---|---|
| 0 — Especificação | `fase-0-especificacao/` | concluída (22/11) | Grupos, tileset, spawn/objetivo, restrições, qualidade e tamanhos definidos antes de qualquer código. |
| 1 — Núcleo WFC | `fase-1-wfc/` | concluída (22/11) | WFC novo: ~1 ms por mapa 32×32 (o antigo levava 2,8 s), determinístico entre Linux e Windows. |
| 2 — Avaliação | `fase-2-avaliacao/` | concluída (23/11) | O "juiz" dos mapas; o WFC puro gera 0% de factíveis, e os pilotos do GA revelaram atalhos que levaram a regras melhores. |
| 3 — Baselines G1 e G2 | `fase-3-baselines/` | concluída no 32×32 (23/11); G2 64×64 depois da Fase 5 | Calibração congelada; G1 oficial; G2 32×32: 0 factíveis em 9 milhões de mapas. G2 64×64 depois da Fase 5. |
| 4 — Base evolutiva | `fase-4-evolucao/` | concluída (23/11) | GA do Genetic-WFC testado; no mesmo orçamento, 7 de 10 execuções chegam a factível, contra 0 de 10 do G2. |
| 5 — FI-2Pop-WFC (G3) | `fase-5-fi2pop/` | em andamento | Duas populações (D-039); implementação em curso. |
| 6 — Experimentos e estatística | — | não iniciada | |

## Documentos vivos (valem para todas as fases)

| Arquivo | Para quê |
|---|---|
| `SPEC.md` | Especificação em vigor |
| `DECISIONS.md` | Registro técnico de decisões (P = pesquisa, E = engenharia) |
| `Registro de decisões — FI-2Pop-WFC (TCC).md` | Mesmo registro, em texto para a escrita (só decisões de pesquisa e as principais de engenharia), com parágrafos prontos para Metodologia e Discussão. Espelha o documento no claude.ai |
| `TASKS.md` | Lista de tarefas por fase, com bloqueios e iterações futuras |
| `CHANGELOG.md` | Mudanças de código, formato e métricas |
| `MAP_FORMAT.md` | Formato de mapa v1 (contrato com o visualizador Unity) |
| `coordenacao/` | Prompt de coordenação original e contexto condensado (como o trabalho é conduzido) |
| `referencias/` | Bailly & Levieux (2022), base do Genetic-WFC |

## Onde fica o resto

| Pasta | Conteúdo |
|---|---|
| `configs/` | `tileset.json` e `normalization.json` (compartilhados) e uma subpasta por fase com as configs de cada execução |
| `src/`, `tests/` | Código (C#) e testes; ver `README.md` da raiz para os comandos |
| `samples/` | Mapas de exemplo no formato v1, JSON Schema e prévias PNG |
| `analysis/` | Scripts Python (render de mapas; estatística virá na Fase 6) |
| `results/` | Saídas das execuções (não versionadas; regenere com as configs) |

- `fase-6-experimentos/` — figuras e `stats.json` da Fase 6; relatório em `RESULTS.md`.
- `fase-5b-coerencia/` — rodada de coerência (v2, D-042 a D-046).
