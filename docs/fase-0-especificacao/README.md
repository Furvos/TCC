# Fase 0 — Especificação

**Concluída em 22/11/2026** (portão aprovado).

## Objetivo

Definir, antes de qualquer código, o que será comparado e como: grupos experimentais, domínio (tileset), o que torna um mapa aceitável (factibilidade), o que o torna bom (qualidade), tamanhos e orçamento.

## Resultado

A especificação está em `docs/SPEC.md`. Algumas definições foram refinadas nas fases seguintes, sempre com decisão registrada: a SPEC mostra a versão em vigor, e este README, a versão desta fase.

| Tema | Decisão (título e ID) | Resumo |
|---|---|---|
| Grupos | Grupos experimentais (D-001); G4 com WFC ligado (D-002) | G1 WFC, G2 WFC best-of-N com o mesmo orçamento do G3, G3 FI-2Pop-WFC; G4 penalizado opcional |
| Tileset | Tileset híbrido de 10 módulos (D-003); Regras do tileset em JSON (D-004); Borda só no anel externo (D-005); Matriz de adjacência e pesos (D-008) | 10 módulos sem rotação; o rio é um tile único, sem direção, para que a coerência do rio seja um problema global |
| Spawn e objetivo | Spawn e objetivo como âncoras (D-007) | Sorteados pela seed-base, em metades opostas, iguais em todos os grupos |
| Factibilidade | Conectividade graduada (D-009); Regra das montanhas pequenas (D-010); Regra dos rios (D-011); Normalização das violações (D-012); Falha do WFC = pior caso (D-014) | Factível ⇔ todas as violações = 0 |
| Qualidade | Qualidade composta (D-013); Variedade no percurso (D-015); Sinuosidade com Manhattan (D-016) | Média de sinuosidade, alcance e variedade no percurso; só para factíveis |
| Tamanhos | Tamanhos de mapa (D-017) | 32×32 e 64×64; ≥256×256 só na Fase 8 |
| Orçamento | — | Ficou para depois do benchmark (ainda pendente na Fase 3) |

## Para o artigo

- A justificativa do G2 (separar "gerar muitos e filtrar" de "busca guiada") e as diferenças em relação a Bailly & Levieux estão no Registro de decisões, seção "Diferenças em relação a Bailly & Levieux (2022)".
- O rio como tile sem direção é deliberado: com conectores direcionais, o WFC resolveria o rio localmente e esvaziaria o problema (D-003).
