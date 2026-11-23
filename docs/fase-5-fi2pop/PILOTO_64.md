# Piloto do FI-2Pop no 64×64 (Orçamento em duas etapas, D-037)

Execução de 23/11/2026 na máquina de nuvem do Claude (2 execuções em paralelo, ~56 min no total; ~11 ms por geração). Config `configs/fase-5/pilot-g3-64.json`: G3 (FI-2Pop, D-039), seeds de piloto 4 000 001 e 4 000 002, **300 mil gerações**, normalização congelada sem teto, sem desempate na população infactível.

## Resultado

| Seed | Factível? | Soma normalizada final | `V_river` | `V_presence` | Maior rio em linha | Maior cadeia |
|---|---|---|---|---|---|---|
| 4 000 001 | não | **0,017** | 14 | 0 | **32** (exigido: 32) | 8 |
| 4 000 002 | não | 0,426 | 106 | 9 | 23 | 8 |

Melhor soma ao longo das gerações:

| Gerações | Seed 4 000 001 | Seed 4 000 002 |
|---|---|---|
| 60 | 4,024 | 4,117 |
| 50 mil | 0,516 | 1,023 |
| 100 mil | 0,462 | 0,710 |
| 150 mil | 0,279 | 0,622 |
| 200 mil | 0,079 | 0,562 |
| 250 mil | 0,052 | 0,524 |
| 300 mil | **0,017** | 0,426 |

Comparação com o GA de uma população nas mesmas seeds e orçamento (piloto 11, `docs/fase-3-baselines/PILOTOS_64.md`): 0,339 e 0,477.

## Leitura

- Nenhum factível em 300 mil gerações no 64×64, mas as duas execuções ainda melhoravam no fim.
- Na seed 4 000 001, o rio de 32 células e a cadeia de montanhas já estão prontos; faltam 14 células para as duas pontas do rio chegarem a uma foz. Na 4 000 002, o rio ainda está curto (23 de 32).
- Contra o GA de uma população: melhor na seed 4 000 001 (0,017 × 0,339) e um pouco melhor na 4 000 002 (0,426 × 0,477). Com só 2 seeds, é indicação, não resultado.
- Figura: `figuras/piloto_g3_64.png`.
