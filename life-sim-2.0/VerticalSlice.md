
# Life Simulation RPG – Vertical Slice Overview

**Design document · Version 0.1 · December 2026**

## 1. Purpose and Goals

The vertical slice should demonstrate the core experience of the game: a character-focused life simulation built around exploration, relationships, interactions, activities, statistics and events.

It should not be a miniature version of the entire game. Instead, it should provide a small but representative section of gameplay that demonstrates how the different systems work together.

The main goals are:

- Establish the protagonist's ordinary daily life.
- Introduce the main NPC and demonstrate relationship interactions.
- Demonstrate exploration across several connected locations.
- Introduce the transformation and its associated gameplay systems.
- Demonstrate the event and conversation systems.
- Include a functional inventory and shop.
- Introduce optional work through the Sokoban minigame.
- Prove that the game can save and restore its persistent state.

School and work remain background structures that provide routine, locations and opportunities for interactions. They are not intended to become complex management systems.

---

## 2. Playable Footprint

The vertical slice contains three primary playable locations.

### Location 1 – Home

The protagonist's home, shared with the main NPC.

- Player bedroom
- Living room
- Kitchen and dining area
- Housemate's bedroom
- Household interactions
- Sleep and daily routine

### Location 2 – Residential Neighbourhood

A compact outdoor area connecting the home and workplace.

- Streets and walking paths
- Small public space
- Environmental interactables
- Supporting NPC encounters
- Ambient NPC population
- Convenience store entrance

### Location 3 – Convenience Store

A workplace that also serves as an ordinary shop.

- Shop floor
- Cashier/manager counter
- Stockroom
- Ordinary item purchases
- Optional Sokoban work
- Store-specific events

### Future Location: Discreet Shop

The city will eventually contain a separate, more discreet shop selling specialised and lewd items.

This location is intended to be discovered through exploration or other conditions rather than being immediately available.

It is not required for the initial vertical slice.

---

## 3. NPC Scope

The initial NPC population should be small enough to develop properly while still demonstrating the different NPC categories.

| NPC Category | Quantity | Functionality |
|---|---:|---|
| Main NPC | 1 | Housemate, persistent state, individual schedule, relationship progression, dialogue and events |
| Supporting NPCs | 2–3 | Limited dialogue, simpler schedules and selected event participation |
| Ambient NPCs | Small dynamic population | Visual population, basic movement and minimal interaction |

### Main NPC – Housemate

The housemate is the primary developed NPC in the vertical slice.

They should demonstrate:

- Individual daily schedule.
- Persistent relationship state.
- Ordinary conversations.
- Story conversations.
- Event participation.
- Reactions to relevant player actions and progression.

The home should provide the most developed interaction environment.

### Supporting NPCs

The supporting NPCs provide additional social interactions and help make the world feel populated.

The convenience store manager/cashier is one of these NPCs.

Supporting NPCs can have simpler schedules and limited persistent state.

### Ambient NPCs

Ambient NPCs populate the neighbourhood and other suitable locations.

Their population should vary depending on location and time of day.

The system should use deterministic population generation, so re-entering the same location during the same time slot does not produce an entirely different crowd.

Ambient NPCs do not need individual relationship progression or extensive save data.

---

## 4. Opening Structure

The vertical slice is divided into three broad stages.

These describe the gameplay progression, not a predetermined story script. The actual narrative, dialogue, character motivations and specific story events remain yours to create.

### Stage A – Day 1: Ordinary Life

The player begins before the transformation.

The purpose of this stage is to introduce the ordinary gameplay systems before introducing the more specialised mechanics.

The player should be able to:

- Learn movement and interaction.
- Explore the home.
- Interact with the housemate.
- Explore the residential neighbourhood.
- Visit the convenience store.
- Meet the manager/cashier through a longer introductory conversation.
- Discover that working is an optional activity.
- Try the Sokoban minigame if desired.
- Perform ordinary activities and experience the daily time system.

The first conversation with the manager is a story conversation and should not repeat after completion.

Working on Day 1 is optional. The player can simply meet the manager and leave.

### Stage B – First Night and Day 2: Transformation

The transformation takes place during the first night and is caused by a drug, as established in the premise.

Day 2 introduces the player to the consequences of the transformation.

The gameplay introduction should cover:

- Discovery of the physical changes.
- Libido.
- Personal corruption.
- Concealment and resistance.
- How interactions and events can affect these statistics.
- How equipment and items can modify relevant effects.

The player should understand the basic rules of these systems before the main gameplay section begins.

### Stage C – Post-Transformation Gameplay

After the introductory stages, the player receives greater freedom to explore and interact with the available world.

This stage should demonstrate:

- Free exploration among the three locations.
- Ordinary and story conversations.
- Event availability and activation.
- At least one multi-outcome event.
- Resistance choices during forced events, if a suitable event is included.
- Basic inventory and equipment.
- Convenience store purchases.
- Relationship progression.
- Statistics changing through events and interactions.
- Saving and restoring persistent game state.

The goal is to demonstrate the core gameplay loop rather than provide a large amount of story content.

---

## 5. Core Gameplay Systems

The vertical slice should include the following systems.

| System | Required Functionality |
|---|---|
| Player controller | Eight-directional free movement, collision and interaction |
| World system | Location transitions, spawn points and camera |
| Time system | Day, clock, explicit activity time costs and sleep |
| NPC system | Main, supporting and ambient NPCs |
| Dialogue | Dialogic integration and conversation categories |
| Event system | Conditions, activation, outcomes and history |
| Statistics | Libido and personal corruption |
| Inventory | Items, equipment and basic item management |
| Shop | Purchasing ordinary items |
| Relationships | Persistent relationship values and progression |
| Minigame | Sokoban integration |
| Save/load | Morning autosave and manual saving |

### Time Progression

Time advances according to the activity being performed.

| Activity | Time Cost |
|---|---:|
| Ordinary conversation | 0 minutes |
| Story conversation | Defined by conversation |
| Event | Defined by event |
| Walking | 0 minutes by default |
| Sokoban level | 60 minutes |
| Sleep | Advances to the following morning |

Time does not passively increase or decrease libido or corruption.

---

## 6. Convenience Store and Work System

The convenience store has three main gameplay purposes:

1. Buying ordinary items.
2. Working to earn money.
3. Participating in store-specific interactions and events.

### Store Layout

| Area | Purpose |
|---|---|
| Shop floor | Shelves, products, customers and ordinary interactions |
| Counter | Manager/cashier NPC and work interaction |
| Stockroom | Sokoban work activity and potential events |

### Starting Work

The player initiates work by talking to the manager.

The interaction follows this sequence:

1. Talk to the manager.
2. Select the option to work.
3. Choose how many hours to work.
4. The game checks the remaining working hours.
5. The selected number of Sokoban levels is generated and played.
6. Payment is calculated for each level.
7. The total payment is awarded when the work session is complete.

The player must select a duration that fits entirely before the store closes.

For example, if the store closes at 18:00 and the player starts at 14:00, they can select between one and four hours.

**Initial implementation rule:** Once a work session starts, the player must complete all selected levels. Early quitting is a possible future improvement, but is not included in the initial version.

### Sokoban Generation

The existing procedural Sokoban generator will be reused.

Each level represents one hour of in-game work.

The generator provides:

- Random box count.
- Random board dimensions.
- Generated puzzle layout.

The player completes one level per selected working hour.

The real-world time spent solving the puzzle does not affect the in-game time cost.

### Payment Calculation

Base payment is determined by the number of boxes.

```text
Base Pay = Box Count × $5
```

| Boxes | Base Payment |
|---:|---:|
| 3 | $15 |
| 4 | $20 |
| 5 | $25 |
| 6 | $30 |
| 7 | $35 |

#### Speed Multiplier

The expected completion time is one minute per box.

```text
Expected Time = Box Count × 60 seconds
```

The actual completion time is compared against this baseline.

```text
R = Actual Completion Time / Expected Time
```

| Performance | Ratio | Multiplier |
|---|---:|---:|
| Fast | Below 1.0 | ×1.20 |
| Decently fast | 1.0–1.5 | ×1.10 |
| Normal | 1.5–2.0 | ×1.00 |
| Slow | Above 2.0 | ×1.00 |

Slow completion does not reduce the player's base payment.

The final payment is:

```text
Level Payment = Base Pay × Speed Multiplier
```

Payment is calculated separately for each level and accumulated across the session.

The player receives the combined payment after completing the entire session.

These thresholds and multipliers are initial values and should be adjusted through playtesting.

---

## 7. Conversations and Events

The vertical slice should demonstrate the three conversation categories.

| Category | Behaviour |
|---|---|
| Ordinary | Repeatable, no time cost by default |
| Story | Non-repeatable progression conversations, may consume time |
| Event | Connected to event activation and outcomes |

Dialogic handles the presentation, while the game determines which conversation is available.

Conversation metadata should include:

- Conversation ID.
- Category.
- Dialogic timeline.
- Availability conditions.
- Time cost or resulting time.
- Repeatability.
- Resulting statistics, relationship changes and story flags.

### Events

The slice should include approximately 2–4 events.

I'd prioritise one or two polished events over several shallow ones.

Events can be triggered through:

- NPC interaction.
- Location entry or reaching a specific point.
- Player state, including forced events.

Every forced event must present a resistance choice. Resistance must remain technically possible regardless of the player's libido or corruption.

Events should support multiple outcomes and store their completion history.

---

## 8. Inventory and Items

The initial inventory system should demonstrate:

- Collecting and storing items.
- Using consumables.
- Equipping and unequipping equipment.
- Purchasing items from the convenience store.
- Applying item modifiers to statistics.

The slice only needs a small selection of ordinary items and a few test equipment items to verify the stat-modifier system.

The complete item catalogue is not required.

The discreet shop and its specialised inventory remain outside the initial scope.

---

## 9. Initial Content Budget

This is the proposed content target for the first playable version.

| Content | Target |
|---|---:|
| Home interiors | 1 |
| Outdoor areas | 1 |
| Workplace interiors | 1 |
| Main NPCs | 1 |
| Supporting NPCs | 2–3 |
| Ambient NPCs | Small dynamic population |
| Ordinary conversations | Several |
| Story conversations | A few |
| Events | 2–4 |
| Minigames | Sokoban |
| Shops | 1 |
| Ordinary items | Small selection |
| Equipment items | Small test selection |
| Important illustrations | Only those needed for the slice |

Placeholder pixel art is acceptable during development.

Important story scenes can use fully drawn illustrations where appropriate.

---

## 10. Explicitly Out of Scope

To prevent the vertical slice from growing too large, the following are excluded from the initial implementation:

- A complete city with multiple districts.
- The discreet shop and its complete content.
- A full academy or complex school-management system.
- Multiple workplaces and a complete job system.
- Multiple fully developed main NPCs.
- Extensive NPC corruption progression.
- A large event catalogue.
- All endings and complete story branches.
- Extensive item and equipment catalogues.
- Final polished artwork for every environment and character.
- Additional minigames beyond Sokoban.

These features can be added as development progresses or reserved for the full release.

---

## 11. Vertical Slice Completion Criteria

The vertical slice can be considered functionally complete when the following conditions are met.

- [ ] **World and movement:** Player can move around the home, neighbourhood and convenience store, interact with objects and transition between locations using spawn points.
- [ ] **Time and daily routine:** The clock advances through configured activity costs, and sleeping advances the day correctly.
- [ ] **Main NPC:** The housemate has persistent state, a basic schedule and functioning conversations.
- [ ] **Supporting NPCs:** The manager and other supporting NPCs have working interactions.
- [ ] **Dialogue:** Ordinary, story and event conversations work through Dialogic.
- [ ] **Events:** At least one multi-outcome event works and event history persists.
- [ ] **Statistics:** Libido and corruption follow their defined rules and persist through saving/loading.
- [ ] **Inventory and shop:** The player can manage items and purchase an ordinary item.
- [ ] **Sokoban work:** The player can select working hours, complete generated levels and receive correctly calculated payment.
- [ ] **Persistence:** Morning autosave and manual saving work; manual saving is disabled during Sokoban.

---

## 12. Development Philosophy

The most important principle is to keep the vertical slice focused on the character simulation.

The player should have a small but believable world where they can:

- Move around and explore.
- Interact with characters.
- Build relationships.
- Perform everyday activities.
- Manage their statistics.
- Experience events and consequences.
- Make choices about how to spend their time.

The workplace, school and other locations exist to support those activities rather than becoming management games in their own right.

**The desired result is a small, coherent playable experience that demonstrates the fundamental gameplay loop and gives us a reliable foundation for expanding the full game.**
