# Production Prices

Status: Reference, 2026-12-31.

The house market's production prices, in coins, from `docs/specs/16-equipment-tiers.md` rule 3.4.3. The game does not read this file. While the house is tested, `EquipmentTierAssets.TestPrices` is true and every level of every house offer costs 1 coin. For production, set it to false and rebuild the house: `ApplyHouseMarket` then writes these prices.

| Offer | Category | Requires | Costs |
|---|---|---|---|
| `Lint Roller` | Utensils | | 15 |
| `Broom` | Utensils | Lint Roller | 60 |
| `Hand Vacuum` | Utensils | Broom | 250 |
| `Shop Vacuum` | Utensils | Hand Vacuum | 900 |
| `Experiment G1` | Utensils | Shop Vacuum | 3000 |
| `Furiminator` | Utensils | Experiment G1 | 9000 |
| `Particle Obliterator` | Utensils | Furiminator | 30000 |
| `Pocket Black Holes` | Utensils | Particle Obliterator | 150000 |
| `Backpack` | Bags | | 40 |
| `Portable Bin` | Bags | Backpack | 300 |
| `Wheelie Bin` | Bags | Portable Bin | 1200 |
| `Pocket Dimension` | Bags | Wheelie Bin | 5000 |
| `Movement Speed` | Upgrades | | 20, 50, 120, 300, 700 |
| `Collection Volume` | Upgrades | | 20, 50, 120, 300, 700 |
| `Collection Range` | Upgrades | | 20, 50, 120, 300, 700 |

The prices are placeholders until the balance simulator (`docs/specs/22-balance-simulator.md`) tunes them. The game is meant to be winnable with the Furiminator; the Particle Obliterator and Pocket Black Holes are bonuses.
