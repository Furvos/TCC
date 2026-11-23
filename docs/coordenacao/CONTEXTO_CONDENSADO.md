# Contexto condensado — continuação do TCC FI-2Pop-WFC

> Cole este arquivo no início da nova conversa, junto com o prompt de coordenação original, o artigo de Bailly & Levieux (2022) e o documento "Registro de decisões — FI-2Pop-WFC (TCC)". Conecte a pasta do repositório (com `docs/SPEC.md`, `docs/DECISIONS.md` e `docs/TASKS.md`).

## Onde paramos

- **Fase 0 (especificação) quase fechada.** Decisões 1 a 4 aprovadas; decisão 5 proposta; decisão 6 depende da Fase 1.
- **Próxima ação:** obter do Nícolas (1) aprovação da decisão 5 — 32×32 e 64×64, com ≥256×256 só na Fase 8 — e (2) confirmação de D-016 (sinuosidade com distância de Manhattan). Com isso, pedir o portão da Fase 0 e iniciar a Fase 1.
- Nenhuma linha de código foi escrita. Nenhum número novo foi medido.

## Papel e regras (do prompt de coordenação)

- Claude é engenheiro principal e coordenador técnico; trabalha em fases com portões de aprovação ("ok" do Nícolas).
- Documentação e explicações em PT-BR; identificadores de código em inglês.
- Decisões de pesquisa (factibilidade, qualidade, métricas, tamanhos, orçamento) são do Nícolas: propor com prós e contras e esperar. Decisões de engenharia: tomar e registrar em `DECISIONS.md`.
- Não inventar resultados; não mudar métrica no meio dos experimentos; justiça entre grupos; testes verdes antes de medir; parar e avisar se uma premissa se mostrar errada.
- Ao fim de cada fase: resumo curto (feito, números, problemas, o que precisa do Nícolas). Manter `TASKS.md` atualizado.

## Estilo de interação que funcionou

- Uma decisão por vez, com 2 ou 3 opções em tabela e uma recomendação justificada.
- Quando o Nícolas responder "não entendi", reexplicar com exemplo concreto (desenhos ASCII de mapa, números de exemplo), sem jargão.

## Resumo das decisões aprovadas

| Tema | Decisão |
|---|---|
| Grupos | G1 WFC, G2 WFC best-of-N (mesmo orçamento do G3), G3 FI-2Pop-WFC; G4 Penalizado opcional, com WFC ligado |
| Tileset | 10 módulos sem rotação: grass, forest, hill, mountain, river, lake, sand, path, bridge, border; adjacências e pesos em JSON (SPEC 1.1/1.2) |
| Spawn/objetivo | Âncoras sorteadas pela seed-base, metades opostas, distância mínima W/2, pré-colapsadas em grass; sem `V_spawn` |
| Factibilidade | `V_wfc`, `V_conn` (graduada), `V_river` (pontas, laços, blocos 2×2), `V_mountain` (grupos < 4 células); factível ⇔ todas = 0 |
| Normalização | Percentil 95 de lote de calibração do G1 (200 seeds separadas por tamanho), limitado a 1, pesos iguais |
| Qualidade | Média de sinuosidade, área alcançável e variedade no percurso (categorias a até 1 célula do caminho ÷ 5) |
| Ambiente | Núcleo headless em C# (netstandard2.1 + runner net8.0), viewer Unity LTS separado, análise em Python |

Detalhes completos e alternativas descartadas: `docs/SPEC.md`, `docs/DECISIONS.md` e o Registro de decisões.

## Fatos de apoio do artigo (Bailly & Levieux, 2022)

- WFC Simple Tiled, 4 vizinhos, 4 rotações, adjacência extraída de grades de exemplo, pesos = frequências.
- Cromossomo: 1 gene por célula (ID do módulo a impulsionar), boost fixo e alto; seed fixa por indivíduo; re-encoding após a geração (sem ele a otimização é muito mais lenta).
- Crossover 2D de um ponto (corte horizontal ou vertical), p_cross = 0,75; mutação uniforme p_mut = 0,04; torneio; reinserção elitista Pop_min = 50, Pop_max = 60; GeneticSharp.
- Experimentos: 15×15, 7 módulos, ~10 ms por WFC; 6 mil épocas × 50 = 300 mil WFC; Genetic-WFC ~9,5 min por run.
- Custo do WFC (Tabela I): 30×30 com 6 módulos = 142 ms; com 18 módulos = 334 ms.
- WFC Only (melhor de 300 mil) estabiliza cedo e perde em novelty: regras locais não garantem navegabilidade global.
- O FI-2Pop é citado como trabalho futuro; penalização reconhecida como difícil de calibrar.

## Sistema antigo (descartado)

WFC em Unity: 32×32, 10 seeds → 70% de conectividade, 2797,3 ms por mapa, 0,0 backtracks, entropia 2,665, score 75,4. Refeito do zero: lento demais para GA e o 0,0 de backtracks é suspeito. A Fase 3 deve explicar a diferença.

## Pendências fora da Fase 0

- Versão exata da Unity LTS (antes da trilha do viewer).
- Busca sistemática para confirmar a lacuna FI-2Pop + WFC; ler Liapis et al. (2015).
- Benchmarks oficiais rodam na máquina do Nícolas (ambiente com .NET).
