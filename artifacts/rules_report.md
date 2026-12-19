# Kural Motoru Benchmark Raporu

## VAL bölmesi — 10874 işlem, 93 fraud

| Katman | Recall | Precision | FPR | Bayraklanan |
|---|---:|---:|---:|---:|
| Yalnızca kurallar (≥ALERT) | 38.7% | 70.6% | 0.1% | 51 |
| Yalnızca ML (≥0.70) | 87.1% | 100.0% | 0.0% | 81 |
| Hibrit (kural ∪ ML) | 87.1% | 84.4% | 0.1% | 96 |

| Kural | Ad | Tetik | Recall | Precision |
|---|---|---:|---:|---:|
| R01 | Yüksek tutar + yeni cihaz | 1 | 1.1% | 100.0% |
| R02 | İşlem hızı patlaması | 22 | 21.5% | 90.9% |
| R03 | Kart deneme (card testing) | 41 | 25.8% | 58.5% |
| R04 | Tutar sapması | 137 | 20.4% | 13.9% |
| R05 | Yabancı IP + yeni cihaz | 3 | 1.1% | 33.3% |
| R06 | Emülatör cihaz | 35 | 20.4% | 54.3% |
| R07 | Yeni ve düşük KYC'li alıcı | 0 | 0.0% | — |
| R08 | Ortak cihaz ağı | 29 | 4.3% | 13.8% |
| R10 | Katır hesap fan-in | 32 | 34.4% | 100.0% |
| R11 | Dairesel para akışı | 12 | 0.0% | 0.0% |
| R13 | Katır hub çıkışı (cash-out) | 10 | 7.5% | 70.0% |
| R12 | Gece yüksek tutar | 2 | 0.0% | 0.0% |

| Senaryo | Kurallar | ML | Hibrit |
|---|---:|---:|---:|
| ACCOUNT_TAKEOVER (n=4) | 25.0% | 100.0% | 100.0% |
| MONEY_MULE (n=53) | 22.6% | 79.2% | 79.2% |
| CARD_TESTING (n=36) | 63.9% | 97.2% | 97.2% |

## TEST bölmesi — 13600 işlem, 140 fraud

| Katman | Recall | Precision | FPR | Bayraklanan |
|---|---:|---:|---:|---:|
| Yalnızca kurallar (≥ALERT) | 50.0% | 69.3% | 0.2% | 101 |
| Yalnızca ML (≥0.70) | 88.6% | 92.5% | 0.1% | 134 |
| Hibrit (kural ∪ ML) | 89.3% | 80.1% | 0.2% | 156 |

| Kural | Ad | Tetik | Recall | Precision |
|---|---|---:|---:|---:|
| R01 | Yüksek tutar + yeni cihaz | 16 | 6.4% | 56.2% |
| R02 | İşlem hızı patlaması | 28 | 12.1% | 60.7% |
| R03 | Kart deneme (card testing) | 58 | 13.6% | 32.8% |
| R04 | Tutar sapması | 168 | 27.1% | 22.6% |
| R05 | Yabancı IP + yeni cihaz | 6 | 4.3% | 100.0% |
| R06 | Emülatör cihaz | 94 | 36.4% | 54.3% |
| R07 | Yeni ve düşük KYC'li alıcı | 10 | 0.0% | 0.0% |
| R08 | Ortak cihaz ağı | 132 | 37.1% | 39.4% |
| R10 | Katır hesap fan-in | 42 | 30.0% | 100.0% |
| R11 | Dairesel para akışı | 42 | 15.7% | 52.4% |
| R13 | Katır hub çıkışı (cash-out) | 20 | 7.9% | 55.0% |
| R12 | Gece yüksek tutar | 11 | 6.4% | 81.8% |

| Senaryo | Kurallar | ML | Hibrit |
|---|---:|---:|---:|
| FRAUD_RING (n=32) | 78.1% | 93.8% | 96.9% |
| ACCOUNT_TAKEOVER (n=26) | 42.3% | 100.0% | 100.0% |
| MONEY_MULE (n=57) | 24.6% | 75.4% | 75.4% |
| CARD_TESTING (n=25) | 80.0% | 100.0% | 100.0% |
