# Untitled Dice Game — Game Design Document

**Version:** 0.2  
**Date:** December 17, 2026  
**Basis:** Current Unity project, scenes, content assets, and README. This document describes the game's existing concept and rules, identifies incomplete systems, and labels suggested direction. Balance values are provisional.

## 1. Game overview

Untitled Dice Game is a single-player, turn-based roguelite about building a six-card loadout and using dice to activate it. Each equipped card occupies a slot numbered 1 through 6. Rolling a die plays the card in the corresponding slot: a 3 activates slot 3.

Players fight one enemy at a time, use limited rerolls to improve their results, and spend coins between battles to buy and upgrade cards. Matching dice strengthen card effects, while enemy traits encourage different combinations of physical damage, magic, defense, healing, and utility. Achievements and gem upgrades provide goals beyond an individual run.

The central promise is **building a loadout that makes random outcomes useful, then deciding which outcomes are worth chasing.**

| Item | Description |
| --- | --- |
| Working title | Untitled Dice Game |
| Genre | Turn-based dice combat roguelite with card loadout building |
| Players | Single-player |
| Setting | Fantasy combat featuring weapons, spells, monsters, and magical effects |
| Primary interaction | Mouse-driven selection, individual die rerolls, and dragging cards into slots |
| Engine | Unity 6000.6.7f1, C# |
| Run structure | Sequential battles separated by shops; endless progression configured from stage 51 |
| Platform and session length | To be decided; the current project uses a landscape interface |

**Suggested audience:** Players who enjoy probability decisions, build experimentation, and readable turn-based combat without time pressure.

## 2. Design pillars

These pillars are inferred from the current mechanics and can guide future content and balance decisions.

1. **Build the possibilities.** The player chooses what each die face does. Card selection turns an unpredictable roll into a set of deliberately prepared outcomes.
2. **Give luck meaningful decisions.** Limited rerolls create a choice between securing useful results and pursuing a stronger combination.
3. **Make combinations exciting.** Repeated activations, matching dice, buffs, and secondary rolls create opportunities for memorable turns.
4. **Reward adaptation.** Enemy damage types and special traits should make different cards valuable at different points in a run.
5. **Support repeated experimentation.** Shop choices, achievements, and permanent upgrades give players reasons to try another build.

## 3. Player goals and game loop

The immediate goal is to defeat the current enemy before the player's health reaches zero. The run goal is to reach increasingly high stages. Longer-term goals include unlocking achievements, expanding available card choices, and purchasing gem upgrades.

The project defines an endless stage tier and an achievement for reaching stage 51. A final boss, campaign ending, and finite run victory are not currently defined.

### Run flow

1. Start a new game or continue a saved game from the main menu.
2. Use the opening shop to prepare six equipped card slots from the starting collection.
3. Enter a battle against a stage-selected enemy.
4. Roll, reroll, accept results, and resolve cards until the battle ends.
5. On victory, receive coins and return to the shop.
6. Buy cards, upgrade owned cards, and revise the loadout.
7. Confirm the loadout and advance to the next stage.
8. On defeat, use an available revive or end the run.

Final defeat awards five gems per enemy defeated during the run, clears the completed run's save, and returns to the main menu. Reviving continues the same run without paying out gems.

## 4. Dice and card activation

### Loadout rules

The combat loadout has six numbered slots. Cards can deal damage, grant shield, heal, generate or spend coins, apply status effects, or activate other cards. They remain equipped after activation; combat uses repeated access to the loadout rather than drawing and discarding a hand.

Each card has a placement limit. Some can occupy multiple slots, increasing the chance that a roll activates that card. This makes a slot a probability allocation as well as a place to equip an ability. Special cards such as Even Edge also care about their slot number.

Run cards use runtime copies of their content definitions. A card's upgrade level belongs to that runtime card and is shared by slots referencing it.

### Rolling and rerolling

The current game scene starts with **four six-sided dice and three rerolls per turn**, before upgrades. The script's fallback dice count is three; the scene configuration controls the current game.

- Each reroll changes one selected die and consumes one reroll from the shared turn allowance.
- Other dice retain their current results.
- The player can accept results early with **OK**.
- Spending the final reroll accepts the results automatically.
- Dice activate their matching cards in their displayed left-to-right order.

Order can affect the turn: an early buff may strengthen later attacks, while healing or coin generation can change the value of later cards. The current rules do not provide a separate action-reordering step.

The combat loop starts a fresh roll automatically at the beginning of the player's turn. A Roll button also exists; its role should be standardized with the tutorial and combat flow.

### Combination bonuses

Matching dice activate the same card repeatedly, and each activation receives a combination multiplier where that card supports it. Current scene values are:

| Dice showing the same face | Multiplier per matching activation |
| --- | --- |
| 1 | 1.0× |
| 2 | 1.1× |
| 3 | 1.5× |
| 4 | 2.5× |
| 5 or more | 5.0×, currently clamped to the last table entry |

For example, four matching dice activating an attack with a base value of 10 produce four attacks of 25 before other modifiers. The repeat count and multiplier together make large matches powerful.

Two special patterns are assigned in the scene:

| Pattern | Requirement | Current asset bonus |
| --- | --- | --- |
| Full house | Exactly three dice of one face and two of another | 1.5× for both groups |
| Straight | All rolled dice form one consecutive sequence without duplicates | 1.5× for every activation |

Special patterns take priority over the matching-count table. The first matching pattern wins; bonuses do not automatically multiply together. A full house requires five dice, so it becomes relevant after gaining an extra die from the current four-dice starting configuration.

Some utility cards ignore the multiplier or apply it to only part of their effect. Card text and previews should communicate this consistently.

### Secondary die

Certain cards and enemy traits roll a separate six-sided die. Examples include Destiny Dice, which scales damage from its result; Arcane Gamble, which chooses a damage outcome; and Doubleplay, which selects a card slot to activate repeatedly.

This adds another layer of uncertainty within an accepted turn. It is separate from the main pool's reroll allowance.

## 5. Combat and survival

The player acts first. At the start of an eligible player turn, start-of-turn status effects and health regeneration resolve. The player then finalizes dice and the corresponding cards activate in order.

If the enemy survives, it takes its turn: start-of-turn effects and traits resolve, physical attacks occur, magical attacks occur, healing and shield gain resolve, and end-of-turn effects and stat growth follow. Some effects can skip a turn or alter this sequence.

| Resource or rule | Current behavior |
| --- | --- |
| Health | Reaching zero triggers defeat handling |
| Shield | Absorbs physical damage before health; remaining damage spills into health |
| Magic damage | Bypasses shield for both player and enemy |
| Healing | Restores health up to maximum health unless blocked |
| Battle preparation | Player health resets to full, shield resets to zero, and status effects clear |
| Shield duration | Persists during a battle until consumed; resets for the next battle |
| Revive | Uses a charge granted once per run, restores full health, removes shield and statuses, and resumes combat |

Because health resets between battles, survival decisions currently focus on winning each encounter. Coins, card ownership, and card upgrades carry the run's progression between fights.

### Status effects

The system supports triggered effects, damage modifiers, durations, and stacking rules. Existing examples include:

- **Bleed:** Damage at the start of the affected character's turn, based on maximum health, using magic damage.
- **Poison:** Damage at turn start based on current health; currently uses physical damage and interacts with shield.
- **Weaken:** Reduces physical damage dealt.
- **Tenderize:** Increases physical damage received.
- **Shattered:** Reduces the enemy's shield gain.
- **Stun:** Causes a skipped turn.
- **Empower and damage buffs:** Improve outgoing damage under their configured duration rules.
- **Recovery block:** Prevents healing.

Exact durations, stacking behavior, and interactions should be explained in tooltips and verified against the damage paths used by each combatant.

## 6. Cards and build variety

The project contains **29 card assets**. This is the authored inventory; shop availability also depends on the configured unlocked collection.

| Role | Examples | Player purpose |
| --- | --- | --- |
| Physical offense | Stab, Even Edge, Wild Strike, Death Scythe | Direct damage, slot bonuses, and specialized attacks |
| Magic offense | Fireball, Smite, Mana Blaster, Arcane Gamble | Bypass shield and use alternate damage scaling |
| Defense | Basic Shield, Advanced Shield, Mega Shield | Survive physical attacks |
| Recovery and support | Health Potion, Healing Horn, Empower, Cleanse | Restore health, improve later actions, and manage debuffs |
| Debuffs and control | Bleeder, Stunner, Weaken, Tenderize, Cripple, Hammer | Reduce enemy effectiveness or improve future damage |
| Economy | Coinbag, Coin Smash, Coin Sacrifice | Generate coins or trade economic strength for combat output |
| Secondary-roll interactions | Destiny Dice, Doubleplay | Produce variable damage or additional card activations |

### Example strategies

These are possible build directions supported by the card concepts, rather than fixed classes.

- **Physical pressure:** Pair physical attacks with Tenderize, favor useful slot placements, and reroll toward repeated attacks.
- **Magic offense:** Use magic attacks against shield-heavy enemies and choose between dependable damage and secondary-die variance.
- **Defense and recovery:** Combine shielding, healing, and control to survive while damage accumulates.
- **Economy scaling:** Generate or retain coins to support purchases and coin-dependent attacks.
- **Buff combinations:** Seek an early support activation followed by several attacks in the same turn.

### Card upgrades

Cards have base stats and per-level increases. Upgrade cost before discounts is `base upgrade cost × (current level + 1)`. Maximum level varies by card; existing definitions include base caps of 3, 4, 5, 10, and 20. Each purchased level of the Max Upgrade Level gem upgrade adds one to every card's cap. Cards at their effective cap cannot be upgraded or charged again.

The important shop tradeoff is improving an established card versus buying a new option. Recommended presentation should show the next level's concrete effects and the cost before purchase.

## 7. Shops and run economy

Shops appear before the first battle and between battles. Players inspect owned cards, drag them into numbered slots, buy offered cards, and upgrade offered owned cards.

Purchase and upgrade offers are selected randomly from their respective collections. Both interfaces default to five offers, subject to available candidates and scene configuration. Purchase selection is intended to exclude cards already owned in the run.

Coins come from defeated enemies and card effects. They pay for card purchases and upgrades, and some cards use the current coin total as part of their combat effect.

Shop Discount reduces both card purchase prices and card upgrade prices. Discounts add across purchased levels, are clamped to 0–100%, and final coin prices round up. The displayed price and charged price use the same calculation.

**Design goal:** Each shop should offer a meaningful choice among immediate strength, future build flexibility, and saving coins. Zero-price definitions and large starting balances currently present in the project need a balance pass.

## 8. Enemies and stage progression

The project contains **19 enemy assets**. Enemy definitions specify health, starting shield, physical and magical attack damage and counts, healing, shield gain, coin rewards, and optional special traits.

Enemy selection uses weighted pools associated with stage tiers. The ordered stage entries currently resolve to the following bands when a valid enemy pool is populated:

| Stages | Tier |
| --- | --- |
| 1–10 | 1 |
| 11–20 | 2 |
| 21–30 | 3 |
| 31–40 | 4 |
| 41–50 | 5 |
| 51 onward | 6 / endless |

The configured entry ranges overlap. Earlier entries take precedence, producing the bands above. Several pools are currently empty, so these bands describe the selection configuration rather than a complete playable campaign.

Stage scaling increases enemy health and attack damage. Some enemies also have per-turn growth, adding pressure to finish a battle. Trait definitions include retaliation, damage barriers, warding, poisoning, life stealing, and resistance associated with a rolled card slot. Individual trait implementations remain at different levels of completion.

**Design goal:** Enemies should pose recognizable problems that change reroll and loadout priorities. Enemy UI should make attack type, attack count, recovery, shield gain, and special rules readable before commitment.

## 9. Progression across runs

### Gems and permanent upgrades

Gems are a separate currency for upgrades purchased outside combat. Upgrade price increases linearly: `gem cost per level × (current level + 1)`.

The project contains **15 upgrade assets**. Connected effects include extra dice, extra rerolls, physical and magic damage bonuses, flat damage reduction, coin bonuses, health regeneration, revive charges, starting coins, maximum health, shop discounts, higher card level caps, and a flat outgoing damage bonus used by individual cards.

Starting coins and maximum health bonuses apply once when a new run initializes. Revive charges are also granted once per run and are preserved when continuing a save. Later battles restore health without granting more coins, increasing maximum health again, or replenishing spent revives. Critical chance and combination effectiveness still need gameplay integration.

Enemy victories accumulate throughout the run and are included in its save. Final defeat awards five gems per victory exactly once. Gems and purchased upgrade levels save to PlayerPrefs and load automatically when the persistent upgrade manager starts. A profile without saved gems uses the scene's configured initial gem balance.

### Achievements and unlocks

There are **29 achievement assets** covering stage milestones, repeated dice faces, damage, shielding, healing, coins, upgrades, games played, enemies defeated, and special accomplishments such as winning without taking damage.

Achievements can reference a card reward. Condition evaluation and saved unlock identifiers exist, but awarding those cards and synchronizing the achievement display still need completion.

**Design goal:** Achievement rewards should encourage experimenting with different builds and introduce new options over time.

## 10. Interface, onboarding, and presentation

The main interface consists of the main menu, combat view, shop/loadout view, upgrades, achievements, tutorials, and pause menu.

| Screen | Essential information and actions |
| --- | --- |
| Combat | Six numbered cards, dice results, remaining rerolls, combination strength, player and enemy resources, statuses, stage, and turn |
| Shop | Coin balance, purchase and upgrade offers, owned cards, placement limits, six equipped slots, and confirmation |
| Main menu | New game, Continue when a save exists, upgrades, achievements, and Quit |
| Tutorial | Explain face-to-slot mapping, rerolls, combinations, damage types, and shop decisions |
| Pause | Resume and save/return to menu; options are currently a placeholder |

Tutorial code supports selectable tutorials with previous and next panels. A recommended teaching sequence is: equip a card, see a matching face activate it, reroll a single die, observe a combination bonus, distinguish shield from magic damage, then buy or upgrade a card.

The existing art direction uses saturated colors, black hand-drawn outlines, limited cel shading, and isolated icon subjects. Enemies generally use head-and-collar portraits. Purple signals magic, gold signals coins, steel and brown signal weapons, and green signals beneficial increases. Existing animation hooks emphasize card activation, physical attacks, resource changes, and special effects.

Recommended presentation work should preserve readable numbers, explain status duration and multiplier behavior, and identify damage types with symbols or text as well as color. Sound direction and accessibility settings remain to be defined.

## 11. Saving and continuing

The main menu offers Continue when an in-progress save exists. The pause menu saves before returning to the main menu, and the combat manager saves on application quit while a run remains active. The save structure records stage, coins, owned cards and their upgrade levels, equipped slots, enemy identity, turn, health, shield, remaining revives, defeated-enemy totals, and whether the player is in the shop or a battle. The game scene restores this state after its card managers initialize.

It does not currently record active statuses, current dice, remaining rerolls, the exact action within a combat turn, or all evolving enemy stats. Continuing mid-turn therefore still needs a defined checkpoint rule or a more complete snapshot to preserve every decision faithfully. Starting a new game and ending a run clear the existing run save.

## 12. Open decisions and completion priorities

The following items should be settled before treating this document as a finished balance specification:

| Priority | Decision or work | Why it matters |
| --- | --- | --- |
| 1 | Populate every enemy tier and confirm stage transitions | Makes progression through stage 51 and beyond playable |
| 1 | Set baseline health, starting coins, dice count, and combination values | The scene currently has 10,000 health and 10,000 coins; these appear to be testing values |
| 2 | Finish critical chance, combination upgrades, and achievement card rewards | Makes remaining authored progression systems match their descriptions |
| 2 | Define safe save checkpoints or preserve complete turn state | Prevents Continue from changing a combat situation |
| 2 | Standardize the Roll button, automatic rolling, status behavior, and combination previews | Aligns rules, feedback, and tutorials |
| 3 | Set target platform, typical run duration, and whether stage 50 is a campaign milestone | Gives pacing and balance work a concrete target |

Recommended playtest questions are whether rerolls create real decisions, whether nonmatching rolls remain useful, whether large matches dominate too strongly, and whether shop purchases and enemy traits support several successful builds. Useful measures include turns per battle, rerolls used, stage of defeat, coins spent versus retained, and the cards used in successful runs.

## 13. Project references

- [Player-facing overview and controls](README.md)
- [Current game scene and serialized tuning](Assets/Scenes/Game.unity)
- [Dice, rerolls, and combination rules](Assets/Scripts/Management/DiceManager.cs)
- [Combat flow, rewards, and stage advancement](Assets/Scripts/Management/CombatManager.cs)
- [Player resources and battle resets](Assets/Scripts/Management/Player.cs)
- [Card stats and upgrades](Assets/Scripts/Cards/Card.cs)
- [Shop behavior](Assets/Scripts/Management/ShopManager.cs)
- [Enemy pool configuration](Assets/Resources/EnemyPool.asset)
- [Permanent upgrade system](Assets/Scripts/Upgrades/UpgradeManager.cs)
- [Achievement evaluation](Assets/Scripts/Achievements/AchievementManager.cs)
- [In-progress save structure](Assets/Scripts/Save/InProgressGame.cs)
- [Existing art direction and integration notes](ArtReview/missing-assets.md)
