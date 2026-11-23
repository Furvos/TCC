# Pilotos 64×64 — Teto da normalização (D-036) e orçamento

Continuação de `docs/fase-2-avaliacao/PILOTOS.md` (pilotos 1 a 8, 32×32). Mesmo GA de uma população (o papel da população infactível do FI-2Pop).

## Pilotos 9 e 10 — 64×64 e o teto da normalização

Mesmo GA, 64×64, fitness normalizada com os divisores do 64×64 (`V_conn` 1, `V_river` 839, `V_mountain` 27, `V_presence` 30). Duas seeds (4 000 001 e 4 000 002), em paralelo na máquina de nuvem.

| Piloto | Normalização | Gerações | Seed 4 000 001 (melhor final) | Seed 4 000 002 (melhor final) |
|---|---|---|---|---|
| 9 | com teto em 1 (SPEC 3.1 atual) | 100 mil | **mapa vazio**: sem rio, sem montanha; `V_presence` = 40, soma = 1,000 | quase vazio: maior rio em linha 2, sem montanha; soma = 1,025 |
| 10 | **sem teto** (variante em teste) | 50 mil | rio em linha de 12 células, cadeia de 8; `V_presence` = 20; soma = 0,676 | rio em linha de 11, cadeia de 8; `V_presence` = 21; soma = 0,807 |

**Leitura:** no 64×64, a falta de rio e montanha do G1 já fica perto do divisor (média 28,6 para divisor 30). Com o teto, apagar todos os rios e montanhas custa quase nada (a presença normalizada sobe de ~0,95 para 1) e zera as violações de rio e montanha; depois disso, o GA precisaria recriar 10 células de rio antes de a nota melhorar e fica preso no mapa vazio. Sem o teto, cada célula de rio conta desde o começo, e o GA constrói rio e cadeia de montanhas. Nenhuma das duas variantes chegou a factível no orçamento testado. Figura: `docs/fase-3-baselines/figuras/piloto_64_teto.png` (esquerda: com teto; direita: sem teto).

## Piloto 11 — 64×64 sem teto (D-036), 300 mil gerações

Mesmas seeds, normalização sem teto, 300 mil gerações (o orçamento do artigo), parando no primeiro factível. Duas seeds em paralelo na máquina de nuvem: ~3190 s cada (~10,6 ms por geração).

**Resultado: nenhum factível em 300 mil gerações.** Evolução do melhor indivíduo:

| Gerações | Seed 4 000 001: soma · rio em linha · `V_presence` · `V_river` | Seed 4 000 002: soma · rio em linha · `V_presence` · `V_river` |
|---|---|---|
| 60 (população inicial) | 4,024 · 5 · 28 · 729 | 4,117 · 4 · 29 · 903 |
| 50 mil | 0,676 · 12 · 20 · 8 | 0,807 · 11 · 21 · 90 |
| 100 mil | 0,675 · 12 · 20 · 7 | 0,623 · 17 · 15 · 103 |
| 150 mil | 0,585 · 15 · 17 · 15 | 0,524 · 19 · 13 · 76 |
| 200 mil | 0,413 · 20 · 12 · 11 | 0,506 · 19 · 13 · 61 |
| 250 mil | 0,342 · 22 · 10 · 7 | 0,477 · 19 · 13 · 37 |
| 300 mil | 0,339 · 22 · 10 · 5 | 0,477 · 19 · 13 · 37 |

A cadeia de montanhas (8) se completa cedo; o gargalo é o rio, que precisa de 32 células de corpo no 64×64. A seed 4 000 001 ganha ~2–3 células de rio a cada 50 mil gerações e para nos últimos 50 mil; a 4 000 002 estaciona em 19 desde 150 mil. Extrapolação grosseira: o GA de uma população precisaria de 500 mil a 1 milhão de gerações para chegar a factível no 64×64, sem garantia. O FI-2Pop (Fase 5) ainda não foi testado. Figura: `figuras/piloto_64_sem_teto_300k.png`.
