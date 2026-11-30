# The Count

A vampire who never blocks. His attacks heal him; what he can't heal becomes Blood.

- **HP 72.** Starter relic **Fangs**: gain 1 Lifesteal at the start of each combat. Ancient upgrade **Elder Fangs**: 2 Lifesteal and 5 Blood.
- **Starter deck:** 5 Strike, 4 Bite, 1 Mesmerize. No Defends: the Count's pool has no Block cards.
- **Lifesteal X:** whenever your attack deals unblocked damage, heal X per hit. Multi-hit attacks heal more.
- **Healing cap:** you can't heal above the HP you started the combat with. The rest becomes **Blood**.
- **Blood:** max 20 (Blood Reserve and Elder Blood +10 each), gone after combat. Spent by Exsanguinate, Transfusion, Crimson Veil, Blood Tithe, Crimson Rebirth.
- **Bleed:** enemy debuff. At the start of the enemies' turn it deals its amount, triggers your Lifesteal once, then goes down by 1.
- **Wounded:** at or below half your Max HP. Several cards get stronger.
- **Bats:** 0-cost token attacks (3 damage, Exhaust).

Archetypes: multi-hit Lifesteal, Bleed, Blood bank, low HP. Co-op cards (Transfusion, Blood Offering, Dark Gift, Shared Hunger, Blood Bond, Kinship) target a player and work on yourself in solo.

75 cards (3 Basic, 21 Common, 30 Uncommon, 21 Rare), 5 relics, 3 potions. Card list: [docs/cards-count.md](../docs/cards-count.md).

Code: `CountCode/Blood/CountCmd.cs` (Drain, healing cap, Blood, Bleed), `Powers/Powers.cs`, `Cards/Cards*.cs`, `Relics/Relics.cs`.
