# CHANGE REQUEST — ProjectTotNghiep

## 0. Review Scope

This review is based on:
- `project_source_tree_analysis.md`
- the provided `Source(8).zip`

The ZIP source was inspected directly. Findings below distinguish observed implementation facts from architectural conclusions.

---

# 1. Executive Summary

The current code already has a recognizable simulation-oriented structure:

```text
Input
  -> CharacterIntent
  -> gameplay/trajectory systems
  -> ComponentStorage
  -> RectSystem / debug rendering
```

The main architectural issue is that the separation is **not yet clean enough to support a truly engine-independent simulation runtime**.

The most important problems are:

1. **Axmol types leak into ECS/core/simulation code.**
2. **MainScene owns and orchestrates almost the entire simulation pipeline.**
3. **Simulation timing is frame-driven rather than an explicit fixed-tick loop.**
4. **`GetPositionData()` creates a second representation of authoritative state and relies on dense-pool ordering.**
5. **The ECS is a collection of independent sparse-set pools, not a query/mask-based ECS despite comments suggesting component-mask iteration.**
6. **Only one match is actually represented (`DEFAULT_MATCH`).**
7. **Entity and `Team` types are duplicated inconsistently.**
8. **Memory ownership/lifetime is unmanaged across most system objects.**
9. **AI is directly coupled to the concrete ECS storage and contains gameplay policy, movement policy, and trajectory prediction in one system.**
10. **The repository contains test/debug trajectory logic inside the production runtime path.**

Recommended direction: **do not rewrite the ECS. First establish a clean simulation boundary and explicit simulation pipeline, then incrementally remove the structural coupling.**

---

# 2. Architecture As Actually Implemented

## 2.1 Current high-level flow

Observed from `MainScene.cpp` and `GenerateIntent.cpp`:

```text
Axmol Scene
   |
   v
MainScene::update(delta)
   |
   +--> IntentStorage::clear()
   |
   +--> FramePreparationSystem
   |
   +--> InputListener::GetFrameInput()
   |
   +--> TestTrajectorySystem
   |
   +--> GenerateIntent
   |      |
   |      +--> PlayerInputSystem
   |      +--> AIInputSystem / Player2InputSystem
   |      +--> UpdateCharacterActionStateSystem
   |      +--> JumpStartSystem
   |      +--> UpdateTrajectory
   |      +--> VelocityIntentSystem
   |
   +--> ApplyIntentToComponent(...)
   |
   +--> GameRuleEvaluationSystem
   |
   +--> RectSystem
```

This means `MainScene` is currently the effective simulation scheduler.

---

# 3. CRITICAL CHANGE REQUESTS

## CR-01 — Remove Axmol Types From Simulation/Core

### Priority
CRITICAL

### Evidence

`PositionComponent` contains:

```cpp
#include "axmol.h"
using namespace ax;

struct PositionComponent
{
    Vec2 position;
};
```

`SizeComponent` also stores `ax::Vec2`.

`MatchObjectConfig.h` contains `ax::Size` and `ax::Vec2`.

`ComponentStorage.cpp` directly constructs `ax::Vec2`.

`GetData.h`, trajectory code, and other simulation utilities also operate on Axmol vector/size types.

### Problem

The ECS/simulation layer is therefore not engine-independent.

The current dependency direction is effectively:

```text
Simulation/Core
      |
      v
   Axmol
```

rather than:

```text
Axmol Presentation
      |
      v
Simulation Runtime
```

This prevents the simulation core from becoming a clean native runtime/DLL independent of the renderer.

### Requested change

Introduce engine-independent value types for simulation:

```cpp
struct Vec2
{
    float x;
    float y;
};

struct Size
{
    float width;
    float height;
};
```

or equivalent project-owned types.

The following areas should not require Axmol:

- ECSCore
- Components
- Intent
- States
- Gameplay
- Simulation systems
- trajectory mathematics
- configuration/data

Axmol conversion should happen only at the presentation/adapter boundary.

### Acceptance criteria

A simulation/core target can compile without including:

```cpp
#include "axmol.h"
```

or depending on Axmol headers.

---

# 4. CR-02 — Establish Explicit Simulation Scheduler

### Priority
CRITICAL

### Evidence

`MainScene::update(float delta)` directly executes the simulation pipeline.

`SystemConfig` defines:

```cpp
TICK_RATE = 60;
FIXED_DT = 1.0f / TICK_RATE;
```

but `MainScene::update()` still receives variable `delta` and does not accumulate time into a fixed-tick simulation loop.

It also converts:

```cpp
float FIXED_TIME = delta * 1000;
```

and passes this value to systems.

### Problem

The project declares a fixed simulation rate but does not currently implement a true fixed-step scheduler.

This creates ambiguity between:

- render frame time
- simulation tick time
- milliseconds used for action cooldown
- seconds used by configuration/physics constants

### Requested change

Create an explicit simulation entry point conceptually equivalent to:

```text
Process(input)
    |
    +--> Prepare
    +--> Generate Intent
    +--> Apply Intent
    +--> Simulation
    +--> Rules
    +--> State Output
```

The simulation should advance using exactly one authoritative `FIXED_DT`.

Rendering should consume the resulting state and must not determine simulation progression.

### Acceptance criteria

- Simulation produces identical results for identical input/configuration sequences.
- Render frame rate does not determine simulation step size.
- Unit tests can advance the simulation without creating an Axmol Scene.

---

# 5. CR-03 — Remove `GetPositionData()` As a Parallel State Representation

### Priority
HIGH

### Evidence

`GetPositionData.h` creates:

```cpp
static ObjectData cache[8];
```

and copies component values into it.

Systems then receive `ObjectData*` instead of reading authoritative components directly.

### Problem

There are now two representations of gameplay state:

```text
ComponentStorage
      |
      +--> PositionComponent
      |
      +--> SizeComponent

      AND

ObjectData cache[8]
```

This introduces synchronization risk.

More importantly, `GetPositionData()` writes data using the iteration index:

```cpp
cache[i].pos = ...
cache[i].size = ...
```

rather than:

```cpp
cache[entity].pos = ...
```

Therefore correctness depends on the current dense entity ordering.

`ComponentPool` uses swap-back removal, so dense ordering is explicitly not guaranteed to remain equal to entity IDs.

### Requested change

Simulation systems should consume authoritative component pools or an explicit read-only simulation view.

Do not create a second mutable/authoritative representation.

If an adapter structure is required, populate it by entity ID and document it as a snapshot/view.

### Acceptance criteria

Removing/reordering entities cannot silently cause `ObjectData[entity]` to refer to the wrong entity.

---

# 6. CR-04 — Separate `GenerateIntent` From System Scheduling

### Priority
HIGH

### Evidence

`GenerateIntent` constructs:

- `PlayerInputSystem`
- `Player2InputSystem`
- `AIInputSystem`
- `VelocityIntentSystem`
- `JumpStartSystem`
- `UpdateTrajectory`
- `UpdateCharacterActionStateSystem`

and calls them sequentially.

### Problem

The class name suggests intent generation, but it is actually a large orchestration layer for input, AI, action cooldown, jumping, trajectory processing, and velocity generation.

This makes it difficult to reason about the authoritative simulation order.

### Requested change

Rename/restructure this responsibility around an explicit simulation pipeline.

For example:

```text
Input Systems
      |
      v
Intent Generation
      |
      v
Intent Resolution
      |
      v
Physics / Trajectory
      |
      v
Rules
```

The exact class names are not prescribed; the important requirement is explicit ownership of scheduling.

### Acceptance criteria

A reviewer can identify the complete simulation order from one scheduler/pipeline without tracing nested orchestration through unrelated classes.

---

# 7. CR-05 — Remove `DEFAULT_MATCH` From Core Match State

### Priority
HIGH

### Evidence

`ChunkConfig.h` defines:

```cpp
constexpr int DEFAULT_MATCH = 0;
```

`ComponentStorage` stores:

```cpp
ComponentPool<BallGamePlayState> ballGameplayStatePool;
ComponentPool<MatchState> matchStatePool;
ComponentPool<RallyState> rallyStatePool;
```

but initializes these using:

```cpp
DEFAULT_MATCH
```

Many systems repeatedly call:

```cpp
.get(DEFAULT_MATCH)
```

### Problem

The code has a conceptual match/chunk configuration but the runtime implementation is effectively single-match.

This prevents clean support for:

- multiple matches
- server-authoritative parallel matches
- headless simulation
- deterministic match instances

### Requested change

Introduce explicit match/chunk ownership.

Conceptually:

```text
SimulationWorld
   |
   +--> Match 0
   +--> Match 1
   +--> Match 2
```

or equivalent chunk/world representation.

Systems should receive/process a match context instead of implicitly accessing match `0`.

### Acceptance criteria

A second match can exist without duplicating global/static state or changing hard-coded `DEFAULT_MATCH` accesses.

---

# 8. CR-06 — Unify Entity and Team Definitions

### Priority
HIGH

### Evidence

`Entity` is defined as multiple types:

```cpp
using Entity = uint16_t;
```

and elsewhere:

```cpp
using Entity = uint32_t;
```

and:

```cpp
using Entity = unsigned int;
```

`Team` is also declared in more than one location.

### Problem

This creates unnecessary type ambiguity in the core runtime.

### Requested change

Create one canonical core definition:

```cpp
using Entity = uint32_t;

enum class Team : uint8_t
{
    LEFT,
    RIGHT,
    NONE
};
```

All systems/components/configuration should use it.

### Acceptance criteria

There is exactly one authoritative definition of `Entity` and one authoritative definition of `Team`.

---

# 9. CR-07 — Make ComponentPool Robust Against Invalid Entity IDs

### Priority
MEDIUM

### Evidence

`ComponentPool::has()` directly indexes:

```cpp
return sparse[entity] != INVALID_INDEX;
```

without validating that `entity < sparse.size()`.

### Problem

An invalid entity ID can produce out-of-bounds access.

### Requested change

Either enforce a strong entity-ID invariant at the API boundary or add bounds validation.

The chosen policy must be consistent across all pool operations.

---

# 10. CR-08 — Clarify ECS Query Model

### Priority
MEDIUM

### Evidence

The repository analysis describes systems as querying entities using component masks, but the actual `ComponentPool` implementation is an independent sparse-set pool.

Systems repeatedly access specific pools manually.

There is no demonstrated component-mask/archetype query API in the inspected source.

### Problem

The documented architecture and actual ECS implementation do not match.

### Requested change

Document the actual model accurately.

If the intended architecture is:

```text
Entity
 + Position
 + Size
 + ActionState
```

then define how systems query that combination.

Do not describe the system as mask-based until such an API actually exists.

### Acceptance criteria

Architecture documentation reflects the implementation.

---

# 11. CR-09 — Separate Production Simulation From TestTrajectory

### Priority
MEDIUM

### Evidence

`MainScene::update()` always calls:

```cpp
_testTrajectorySystem->update(delta, input);
```

before normal simulation.

`TestTrajectorySystem` manipulates the real ball trajectory/state.

### Problem

Debug/test behavior is inside the normal runtime execution path.

This can affect simulation results and makes deterministic testing harder to reason about.

### Requested change

Make test/debug simulation an explicit mode or separate test harness.

Production simulation should not depend on test code.

### Acceptance criteria

A normal simulation run cannot be altered by test-only input such as `KEY_M`/`KEY_N`.

---

# 12. CR-10 — Fix Ownership and Lifetime Model

### Priority
MEDIUM

### Evidence

`MainScene` allocates many systems with `new`:

```cpp
_storage = new ComponentStorage();
_intentStorage = new IntentStorage();
_generateIntent = new GenerateIntent(...);
...
```

`GenerateIntent` also allocates its child systems with `new`.

There are no corresponding destructors visible for these ownership chains.

### Problem

Ownership is implicit and leaks are likely.

### Requested change

Define explicit ownership.

Recommended direction:

```text
MainScene / SimulationRoot
    owns
    SimulationWorld
       owns
       Storage + Systems
```

Use RAII where possible.

The simulation owner should control lifetime of all simulation objects.

### Acceptance criteria

Destroying/restarting a simulation instance releases all owned simulation resources without relying on process shutdown.

---

# 13. CR-11 — Separate Character Stats From ECS Component Storage

### Priority
MEDIUM

### Evidence

`CharacterStatStorage` uses:

```cpp
ComponentPool<MatchCharacterStat>
```

but initializes only entity `0`:

```cpp
matchStatPool.add(0, matchStats);
```

and `LoadStatsData` retrieves:

```cpp
matchStatPool.get(0);
```

The actual six character stats are stored inside one `MatchCharacterStat` array.

### Problem

The storage abstraction resembles an ECS component pool but semantically represents match-level configuration/data.

This blurs:

```text
entity component data
```

and:

```text
match configuration/static character data
```

### Requested change

Clarify whether character stats are:

1. per-character runtime components, or
2. immutable/static match configuration.

Then place them accordingly.

Do not refactor this until the intended ownership is confirmed.

---

# 14. CR-12 — Remove Hard-Coded Entity Numbers From Simulation Logic

### Priority
MEDIUM

### Evidence

Several areas use direct numeric/index assumptions such as:

```cpp
for (int i = 0; i < 8; ++i)
```

and direct references to:

```cpp
data[7]
```

for the ball and:

```cpp
data[6]
```

for the net.

### Problem

Entity IDs and array indices are currently coupled.

### Requested change

Use canonical entity constants consistently:

```cpp
GameConfig::BALL
GameConfig::NET
```

and avoid assuming that entity ID equals snapshot array position unless that invariant is explicitly guaranteed.

---

# 15. CR-13 — Make AI Decision Boundary Explicit

### Priority
MEDIUM

### Evidence

`AIInputSystem` currently contains:

- ball trend classification
- net crossing prediction
- landing prediction
- attack option selection
- defensive target selection
- movement generation
- action selection
- random selection

### Problem

The AI system is currently both a decision system and an input/intent producer.

This makes future replacement with learned AI difficult.

### Requested change

Preserve the current behavior, but define a clean boundary:

```text
Simulation State
      |
      v
AI Decision
      |
      v
CharacterIntent
```

The AI should not directly modify authoritative gameplay state.

### Acceptance criteria

Replacing the current heuristic AI with another policy does not require changing trajectory or physics systems.

---

# 16. CR-14 — Normalize Time Units

### Priority
MEDIUM

### Evidence

`SystemConfig::FIXED_DT` is seconds:

```cpp
1.0f / TICK_RATE
```

but `MainScene` creates:

```cpp
float FIXED_TIME = delta * 1000;
```

and passes that value into systems.

`ActionStateInfo::Cooldown` contains values such as:

```cpp
150.0f
200.0f
800.0f
```

while `UpdateCharacterActionStateSystem` subtracts `dt`.

### Problem

The code relies on implicit millisecond semantics in a variable named `FIXED_TIME`, while the configuration also defines seconds.

This is easy to break.

### Requested change

Define one explicit time unit for the simulation API.

Recommended:

```cpp
using SimTime = float; // seconds
```

If cooldowns must be represented in milliseconds/frames, encode that explicitly in their type/name.

### Acceptance criteria

No simulation API accepts an ambiguously named `delta` whose unit cannot be determined from the declaration.

---

# 17. CR-15 — Remove Duplicate / Unused Dependencies

### Priority
LOW

### Evidence

Examples include duplicated includes and unused/placeholder members in several headers.

`IntentStorage.h` contains duplicate:

```cpp
#pragma once
#pragma once
```

`ComponentStorage.h` includes `MatchObjectConfig.h` twice.

`MainScene.h` contains members such as `_render` whose actual use is unclear.

### Requested change

Perform a cleanup pass only after architectural changes are approved.

Do not combine this cleanup with behavior changes.

---

# 18. Proposed Implementation Order

Do NOT implement all requests simultaneously.

Recommended sequence:

```text
Phase 1
  CR-01  Engine-independent core types
  CR-06  Canonical Entity / Team types

Phase 2
  CR-02  Explicit fixed-step simulation scheduler
  CR-04  Explicit simulation pipeline
  CR-14  Normalize time units

Phase 3
  CR-03  Remove ObjectData parallel-state problem
  CR-05  Explicit match/world ownership

Phase 4
  CR-10  Ownership / RAII
  CR-09  Separate test/debug runtime

Phase 5
  CR-07  ComponentPool validation
  CR-08  Correct ECS documentation/query model
  CR-11  Clarify character-stat ownership
  CR-12  Remove numeric entity assumptions
  CR-13  AI decision boundary
  CR-15  Cleanup

Each phase should be tested before proceeding to the next.
