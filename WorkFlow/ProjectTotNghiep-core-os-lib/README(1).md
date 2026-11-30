# ProjectTotNghiep — Simulation Runtime

## FULL ARCHITECTURE & WORK BREAKDOWN SPECIFICATION (ENGLISH)

> **Terminology Note:** This document prioritizes technical terms established in the current architecture. Existing English architectural terms and source identifiers are preserved verbatim to prevent ambiguity.

## 0. Why Does the Project Need a Simulation Layer?

This project is not intended merely to produce a game with visuals and gameplay coupled to a single client. Its objective is to build a **Simulation Runtime** that operates independently of the presentation layer.

If gameplay logic is placed directly inside Unity or a renderer, the simulation logic becomes bound to a specific runtime environment. That makes it significantly harder to reuse the same logic across multiple targets: offline games, server-authoritative PvP, PvE, replay verification, AI training, or multiple Matches simulated concurrently.

Therefore, the project separates **Core Simulation** from the **Render Layer** and the **UI Layer**.

Core Simulation answers the question:

> **What is actually happening in the game?**

Render Layer answers:

> **How is that state presented visually?**

UI Layer answers:

> **How does the user interact with and view that information?**

A shared **Data Configuration** layer provides configuration data across layers. The UI may modify permitted selections and configurations; the Core reads the configuration required to initialize and simulate gameplay data; the Render Layer reads presentation configuration to determine visuals, display quality, animations, audio, visual effects, and corresponding presentation attributes.

The goal of this layered separation is:

```text
Configuration / Contract
          |
          v
Input -> Intent -> Simulation Systems -> Authoritative State
          |                         |
          |                         +-----> Simulation Output
          |                                      |
          v                                      v
       UI / Client                         Render / Server / AI
```

**Simulation is the source of truth for gameplay.** The client, renderer, and UI must never become the decision-makers for authoritative gameplay state.

---

## 1. Project Objectives

ProjectTotNghiep is developed as a **game simulation runtime**, not merely as a renderer-dependent game.

The long-term objective is to use the same Simulation Core for:

- offline games;
- server-authoritative PvP;
- PvE;
- headless AI training and evaluation;
- replay and simulation testing;
- multiple Matches simulated in parallel.

Primary architectural principle:

```text
Input -> Intent -> Simulation Systems -> Authoritative Components/State -> Output
```

Rendering is a consumer of Simulation State, not the owner of gameplay truth.

---

## 2. Code Reading Rule: Prototype/Test Does Not Mean Final Architecture

Parts of the current codebase are intentionally written for **fast testing, rapid observation, and quick iteration**.

Do not infer that every current implementation detail represents the final runtime design.

Examples include:

- Axmol types currently used for position/size so the simulation can be observed quickly;
- `GetPositionData()` and the temporary `ObjectData` cache acting as the current test/view layer;
- `TestTrajectory` and related helpers serving as tooling for trajectory testing;
- raw pointers used during the current runnable/test phase;
- single-match assumptions such as `DEFAULT_MATCH` serving the current phase;
- current logging/render/debug helpers used for validation;
- fixed-size test data reflecting the volleyball layout currently under test.

These elements make the simulation runnable and easy to verify before transitioning to the headless runtime, multi-match execution, networking, and scheduling phases.

**Do not refactor a piece of code merely because it does not yet look like production-final architecture.** First check whether it violates a simulation invariant or blocks the next architectural phase.

---

## 3. Core Architectural Invariant

The most important rule:

```text
Input
  -> Intent
  -> System validation / resolution
  -> Component / State mutation
```

### Input

Input represents what an actor requests.

The simulation does not depend on whether input originates from a keyboard, controller, mobile UI, Unity, replay, or AI.

At the runtime boundary, input is represented by a game-defined enum/namespace rather than engine-specific key codes.

### Intent

Intent represents what an actor wants to perform.

Examples:

```text
MoveLeft
MoveRight
Jump
Bump
Set
Spike
Serve
```

Players, AI, replay systems, and other producers may generate Intent.

### Systems

Systems consume Intent and current authoritative state.

A System determines whether an Intent is valid and which state transition is produced.

The client never directly owns authoritative gameplay state.

---

## 4. State Ownership

Gameplay State is stored outside of Systems.

```text
World Storage
    |
    +-- Components
    +-- Gameplay State
    +-- Match State
    +-- Rally State
    +-- Trajectory State
    +-- Intent Storage (per simulation step)
```

A System is primarily behavior: reading data, processing rules, and transforming state. Systems are not long-term owners of gameplay state.

---

## 5. ComponentStorage and World Model

`ComponentStorage` is designed as **World-level component storage**, not an isolated `ComponentStorage` instance per Match.

```text
World
 |
 +-- Chunk 0 -> Match 0
 +-- Chunk 1 -> Match 1
 +-- Chunk 2 -> Match 2
 +-- ...
 +-- Chunk N -> Match N
```

A `Chunk` is the unit of simulation data for a single Match.

When a Match is destroyed, the Match/Chunk allocation is released as a whole Match unit and can be recycled for a new Match.

---

## 6. Chunk Identity and Data Access

The future runtime is designed to be chunk-aware.

Current APIs such as:

```cpp
GetData(...)
GetObjectData(...)
```

can later be extended toward:

```cpp
GetData(chunkId, ...)
GetObjectData(chunkId, ...)
```

Key invariant:

```text
(chunk, entity) -> the exact simulation data for that Match
```

`DEFAULT_MATCH` is only an assumption of the current runnable/test phase.

---

## 7. Match Lifecycle

Current gameplay does not require arbitrary entity destruction within a Match.

The target lifecycle is:

```text
Acquire Chunk
    -> Initialize Match
    -> Simulate
    -> Finish / Destroy Match
    -> Release / Recycle Chunk
```

Therefore, do not assume that the project is targeting entity-by-entity destruction during normal gameplay.

The Chunk/Match is the primary lifecycle boundary.

---

## 8. Parallel Simulation Goal

A major objective is to run many Matches without render objects.

```text
simMatch(chunk0)
simMatch(chunk1)
simMatch(chunk2)
...
```

and later distribute them across different workers/threads.

The invariant to preserve is that independent Chunks do not share mutable gameplay state outside explicitly designed World-level operations.

This supports:

- server-side multi-match simulation;
- offline AI training;
- AI-vs-AI simulation;
- large-scale replay/testing.

---

## 9. Determinism

Deterministic simulation is a core design goal.

Given:

```text
same initial state
+
same input sequence
+
same simulation configuration
```

the simulation must produce the exact same result.

Randomness may be added later, but it must be part of controlled state/input rather than uncontrolled randomness.

Determinism supports server authority, replay, debugging, AI training, and reproducible tests.

---

## 10. Frame-latency Server Model

The online runtime is planned to use a frame-pipelined model so stages do not block one another.

```text
Client sends input frame N
        |
        v
Input Queue
        |
        v
Server simulates frame N-2
        |
        v
State / Snapshot Queue
        |
        v
Server sends result for frame N-4
        |
        v
Client
```

The `N -> N-2 -> N-4` pipeline is the target execution model for the server runtime. Exact frame offsets may be adjusted as the contract and implementation mature.

The key principle is that Network Input/Output and Simulation Computation are separate stages.

---

## 11. Server-authoritative Model

```text
Client
   |
   | Input packet
   v
Server
   |
   | Input -> Intent
   v
Simulation
   |
   | Authoritative State
   v
Output / Snapshot packet
   |
   v
Client render
```

The client only sends input. The server generates Intent internally and determines the simulation outcome.

The client does not send authoritative gameplay state and must never be the source of truth for Intent or action results.

---

## 12. Unity Render Layer

Unity is a **consumer/adapter**, not the Simulation Core.

Unity is responsible for:

- integrating Core Simulation;
- Input Bridge;
- Rendering;
- Animation;
- Character/Ball representation;
- Camera;
- Environment;
- Visual Effects/Presentation;
- Runtime Integration;
- packaging and building the game.

Unity does not decide:

- Gameplay Rules;
- Character State;
- Ball State;
- authoritative Position;
- trajectory results;
- rally/match state;
- ECS storage.

Unity only receives the data necessary for presentation.

---

## 13. UI Layer

The UI is responsible for:

- Interface;
- Match Selection;
- Configuration Selection;
- Event information;
- Progress;
- Information;
- Result;
- user interface interactions.

The UI does not directly manipulate ECS or Gameplay State.

Primary flow:

```text
User
  -> UI
  -> Select Match / Configuration
  -> Play
  -> Unity Render Layer
  -> Core Simulation
```

---

## 14. Data Configuration Layer

This is a shared configuration data layer separated from runtime gameplay state.

Its purpose is to allow different components to read from a single configuration source without redefining data independently.

Example configuration flow:

```text
Data Configuration
        |
        +---- UI
        |      -> read/display options
        |      -> update permitted configurations
        |
        +---- Core Simulation
        |      -> read data required to initialize gameplay
        |      -> load character/gameplay configuration
        |      -> apply simulation parameters
        |
        +---- Unity Render Layer
               -> read presentation configuration
               -> visuals / render quality
               -> animation
               -> audio
               -> visual effects
               -> presentation parameters
```

The UI does not directly modify Components.

The UI only modifies or selects **configuration data according to the contract**.

The Core reads the configuration required to initialize and simulate gameplay.

The Render Layer reads presentation configuration to know how to present simulation output.

Configuration data is a **data contract/configuration source**, not authoritative gameplay state.

---

# 15. Work Breakdown

The project is divided into modules with clear responsibility boundaries:

```text
GAME
├── CORE SIMULATION
├── UNITY RENDER LAYER
├── UI LAYER
└── DATA CONFIGURATION
```

Data Configuration is a shared data layer and contract/configuration source for the other layers; it is not a replacement for Core Simulation.

## 15.1 Core Simulation

The Core is responsible for answering:

> **What is happening in the game?**

### Primary Core Responsibilities

- ECS Foundation;
- Component Storage;
- Intent Architecture;
- Game State;
- Character State;
- Ball State;
- Gameplay Rules;
- Movement;
- Action;
- Trajectory;
- Detection;
- Rally;
- Match State;
- Simulation Tick;
- Simulation Data;
- Logging for debug/analysis/dataset generation when needed.

### Out of Scope for Core

- Rendering;
- Animation presentation;
- UI;
- Camera;
- Visual Effects;
- Audio presentation;
- Unity GameObject representation.

### Currently Established Core Foundation

- ECS Foundation;
- Component Storage;
- Intent;
- Character Simulation;
- Ball Simulation;
- Trajectory;
- Detection;
- Gameplay Action;
- Rally / Match State;
- Logging;
- Single Match.

These items are documented in the work-breakdown specification as having an existing implementation or foundation. fileciteturn28file0L620-L632

### Next Core Development Items

According to the work-breakdown specification:

- Match Abstraction;
- Multi-Match;
- MatchIndex;
- Complete Data Layout for Multi-Match;
- Frame Buffer;
- Input Queue;
- Output Queue;
- Server Simulation;
- Network Integration;
- Performance Benchmark.

These items belong to subsequent development milestones and must not be assumed complete merely because they appear in the architectural design. fileciteturn28file0L633-L644

### Long-Term Core Direction

- AI Runtime;
- AI Training;
- Large-scale Simulation;
- Server Scale.

---

## 15.2 Unity Render Layer

Unity is responsible for answering:

> **How is the game presented?**

### Primary Unity Responsibilities

- Core Integration;
- Input Integration / Input Bridge;
- Simulation Data Integration;
- Character Rendering;
- Ball Rendering;
- Environment;
- Animation;
- Camera;
- Presentation;
- Runtime Handling;
- Build / Release.

Unity receives Simulation Output and translates it into presentation objects such as GameObjects, Animators, Transforms, Visual Effects, and Camera/Presentation behaviors. fileciteturn28file0L441-L468 fileciteturn28file0L478-L483

### Out of Scope for Unity

- Gameplay Rules;
- deciding Ball State;
- deciding Character State;
- re-simulating Core logic locally;
- directly manipulating ECS Storage.

### Minimum Viable Scope

```text
Core Integration
 -> Input
 -> Receive Simulation Data
 -> Character / Ball Rendering
 -> Animation
 -> Camera
 -> Playable Game
 -> Release Build
```

Advanced features such as Advanced VFX, Audio, Advanced Animation, Advanced Camera, Optimization, Editor Tools, and Debug Visualization can be decomposed further in later stages. fileciteturn28file0L486-L499

---

## 15.3 UI Layer

The UI is responsible for answering:

> **How does the user interact with and view information?**

### Primary UI Responsibilities

- Interface;
- Match Selection;
- Configuration Selection;
- Event display;
- Progress display;
- Information display;
- Result;
- Play flow;
- user interface interactions.

### Minimum Viable Scope

```text
UI
 -> Select Match
 -> Select Configuration
 -> Play
 -> Unity Gameplay
 -> Event / Progress / Information
 -> Result
```

The UI does not directly initialize or manipulate ECS. fileciteturn28file0L500-L526 fileciteturn28file0L665-L676

---

## 15.4 Data Configuration Layer

Data Configuration is responsible for supplying shared configuration data across layers.

### UI Uses Data Configuration To

- read permitted options;
- display configuration values;
- update configuration values within UI permissions;
- send configuration/control information according to the contract.

### Core Uses Data Configuration To

- load character data;
- load gameplay-related configuration;
- determine parameters required for initialization and simulation;
- keep configuration separate from runtime state.

### Unity Render Layer Uses Data Configuration To

- determine resource/presentation configuration;
- determine visuals and display quality;
- determine animation configuration;
- determine audio configuration;
- determine visual effect configuration;
- determine other presentation parameters.

A change in configuration does not equate to directly mutating authoritative Component State.

---

## 16. API / Data Contract

Layers do not access one another's internal implementations.

The contract is designed around the principle:

```text
CORE
  |
  | API / Data Contract
  +-------------------+
  |                   |
  v                   v
UNITY                 UI
```

The Core does not directly expose to consumers:

- `ComponentPool` implementation;
- `ComponentStorage` implementation;
- internal Systems;
- internal ECS structure.

Unity and UI receive only the data required for their respective functions. The original architecture specification explicitly states that the contract must not become direct access to internal ECS structures. fileciteturn28file0L549-L567

---

## 17. End-to-End Game Flow

At the interface level:

```text
USER
  |
  v
UI
  |
  +--> Select Match
  |
  +--> Configuration
  |
  +--> Play
  |
  v
UNITY RENDER LAYER
  |
  +--> Start / Connect Core
  |
  v
CORE SIMULATION
  |
  +--> Input / Intent
  +--> Components
  +--> Gameplay Rule
  +--> Simulation State
  |
  v
Simulation Output
  |
  v
UNITY RENDER LAYER
  |
  +--> Rendering / Animation
  |
  v
USER
```

The UI may continue displaying Events, Progress, Score, Status, and Results without becoming part of the Simulation. fileciteturn28file0L568-L611

---

## 18. Single Match / Multi-Match / Server / AI Scope

### Current Scope

The Core focuses on making single-Match Simulation run stably and observably.

### Next Development Progression

```text
Single Match
    -> Match Abstraction
    -> Multi-Match
    -> MatchIndex / Data Layout
    -> Frame Buffer
    -> Input Queue / Output Queue
    -> Server Simulation
    -> Network Integration
    -> Benchmark
```

### Subsequent Progression

```text
Server / Multi-client
        -> Large-scale Simulation
        -> AI Runtime
        -> AI Training / Inference
```

According to the work-breakdown specification, Multi-Match, Match Scheduler, Match × Frame Queue, Server Input/Output Queue, N-2/N-4 pipelining, Multi-client Server, Network Layer, Large-scale Benchmark, and full AI Runtime/Training are not recorded as completed in the current implementation. fileciteturn28file0L336-L354

---

## 19. Release Scope

### Release 1

The objective is to produce a **playable game** built upon the existing Core, Unity Render Layer, and UI Layer.

```text
RELEASE 1
   |
   +--- CORE      -> Simulation / Game Rule / Single Match
   +--- UNITY     -> Integration / Rendering / Animation / Camera
   +--- UI        -> Interface / Selection / Configuration / Information
   +--- DATA      -> Shared configuration required by the above
```

Release 1 does not require:

- Multi-Match Server;
- N-2/N-4 Server Model;
- Multi-client Server;
- Large-scale Simulation;
- Full AI Training;
- Reinforcement Learning.

This matches the scope defined in the work-breakdown specification. fileciteturn28file0L677-L703

---

## 20. Definition of Done

### Core

A Core milestone is complete when:

- Simulation runs stably;
- Gameplay Rules function correctly;
- Input/Intent pipeline functions correctly;
- Character/Ball simulation functions correctly;
- Output is consumable by Unity;
- Simulation does not depend on Rendering.

### Unity

A Unity milestone is complete when:

- Core is integrated;
- Input is sent to Core;
- Simulation Output is received;
- Character/Ball entities are rendered;
- Animation works;
- gameplay presentation works;
- the game builds and runs.

### UI

A UI milestone is complete when:

- Match/configuration can be selected;
- Play can be triggered;
- transition to Unity Gameplay works;
- Event/Progress/Information can be viewed;
- Results can be viewed.

These criteria preserve the Definition of Done established in the project work specification. fileciteturn28file0L712-L738

---

## 21. Scope Rules for Developers and AI Coding Agents

The project clearly distinguishes three states:

```text
IMPLEMENTED
NEXT DEVELOPMENT
FUTURE
```

Do not:

- treat architectural design as completed implementation;
- treat prototype helpers as final runtime design;
- refactor a component merely because it is not yet the final abstraction;
- introduce coupling between Unity/UI and authoritative Simulation State;
- invent a new contract unilaterally when the current contract does not require it.

Before modifying code, verify:

1. Does the file belong to Core Simulation, Adapter, UI, Data Configuration, or Test/Prototype tooling?
2. Does the change preserve `Input -> Intent -> Simulation -> State`?
3. Does the change introduce global or shared mutable gameplay state?
4. Does the change make Render/UI/Network an authoritative source of truth?
5. Does the change break Determinism or Chunk Isolation?
6. Is the change genuinely required for the current phase, or is it a premature refactor?

---

## 22. Long-Term Architecture

```text
                    CORE SIMULATION
                         |
            +------------+------------+
            |            |            |
            v            v            v
         Offline       Server         AI
         1 Match       Multi-Match    Training
                        |
                        v
                    Frame Queue
                        |
                        v
                  Server Simulation
```

Core Simulation is built first, then extended to Multi-Match, Frame Queue, Server, and AI without altering the fundamental nature of the Simulation provided that the API/Data Contracts remain stable. fileciteturn28file0L704-L711

---
# ENGLISH VERSION

## Additional English Architecture Context

### Why the Simulation Layer exists

The project is not designed only as a renderer-driven game. It is being developed around a **Simulation Runtime** that can later be reused by an offline client, a server-authoritative PvP server, PvE, replay/testing, and headless AI workloads.

The Core Simulation answers **what is happening in the game**. Unity answers **how that result is presented**. UI answers **how users interact with and view interface information**. A separate **Data Configuration** layer provides shared configuration data to the relevant layers.

The intended boundary is:

```text
Input -> Intent -> Simulation Systems -> Authoritative Components/State -> Output
```

Rendering must consume simulation results rather than become the source of gameplay truth.

### Data Configuration

Data Configuration is a shared configuration/data-contract layer. UI may select or modify permitted configuration data; Core reads the configuration required to initialize and simulate gameplay data; Unity reads presentation configuration such as image/quality settings, animation, audio, visual effects, and other presentation parameters.

Configuration data is not authoritative runtime gameplay state.

### Project Work Breakdown

The project is divided into:

```text
GAME
|
+-- CORE SIMULATION
+-- UNITY RENDER LAYER
+-- UI LAYER
+-- DATA CONFIGURATION
```

**Core Simulation** is responsible for ECS, storage, Intent, character/ball simulation, trajectory, detection, actions, gameplay rules, rally/match state, simulation tick, and simulation data. It is not responsible for rendering, animation presentation, UI, camera, VFX, or Unity GameObjects.

**Unity Render Layer** is responsible for Core integration, Input Bridge, rendering, animation, character/ball presentation, environment, camera, presentation, runtime handling, and build/release. It must not decide gameplay rules or authoritative simulation state.

**UI Layer** is responsible for interface, match/configuration selection, event/progress/information display, results, and user operations. It must not directly manipulate ECS or gameplay state.

**Data Configuration** provides shared configuration used by UI, Core, and Unity Render Layer. The layer is a data/configuration source and contract, not a replacement for the authoritative simulation state.

### Current Core status and next work

Currently established in the Core include ECS Foundation, Component Storage, Intent, Character Simulation, Ball Simulation, Trajectory, Detection, Gameplay Action, Rally/Match State, Logging, and Single Match support.

Next Core work includes Match Abstraction, Multi-Match, MatchIndex, complete multi-match data layout, Frame Buffer, Input Queue, Output Queue, Server Simulation, Network Integration, and Performance Benchmark. Future directions include AI Runtime, AI Training, Large-scale Simulation, and Server Scale.

### Release scope

Release 1 focuses on a playable game using the existing Core, Unity Render Layer, UI Layer, and required Data Configuration. Multi-Match Server, N-2/N-4 server execution, Multi-client Server, large-scale simulation, and full AI training are not required for Release 1.

### Review rule

Do not confuse **implemented**, **next development**, and **future architecture**. Also do not treat fast test/prototype helpers as final runtime abstractions without first checking their intended scope.

# ProjectTotNghiep — Simulation Runtime

## 1. Project purpose

ProjectTotNghiep is being developed as a **game simulation runtime**, not merely as a render-oriented game project.

The long-term goal is to provide one simulation core that can be used by:

- offline games;
- server-authoritative PvP;
- PvE games;
- headless AI training and evaluation;
- replay / simulation testing;
- multiple matches simulated in parallel.

The key architectural principle is:

```text
Input -> Intent -> Simulation Systems -> Authoritative Components/State -> Output
```

Rendering is a consumer of simulation state. It is not the owner of gameplay truth.

---

## 2. IMPORTANT: current code is a development/prototype phase

Some code in the repository is intentionally written for **fast testing and fast iteration**.

Do NOT interpret every current implementation detail as the final framework design.

Examples include:

- Axmol types currently used for positions/sizes;
- `GetPositionData()` and its temporary `ObjectData` cache;
- `TestTrajectory` and related test helpers;
- raw pointers during the current runnable/test phase;
- single-match assumptions such as `DEFAULT_MATCH`;
- current render/debug/logging helpers;
- fixed-size test data based on the current volleyball match layout.

These exist to make the simulation runnable, observable, and easy to validate before the headless/runtime/network phases are implemented.

**Do not refactor these merely because they are not production-final abstractions.**

The correct question is whether the code violates a simulation invariant or prevents the next architectural phase.

---

## 3. Core architectural invariant

The most important rule in this project is:

```text
Input
  -> Intent
  -> System validation / resolution
  -> Component / State mutation
```

### Input

Input represents what an actor requests.

The simulation should not depend on whether that input came from:

- keyboard;
- controller;
- mobile UI;
- Unity;
- replay;
- AI.

At the runtime boundary, input is represented by a game-defined enum/namespace rather than engine-specific key codes.

### Intent

Intent represents what an actor wants to do.

Examples:

```text
MoveLeft
MoveRight
Jump
Bump
Set
Spike
Serve
```

Player AI, replay systems, and other producers may create Intent.

### Systems

Systems consume Intent and current authoritative state.

A system decides whether an Intent is valid and what state transition it produces.

For example:

```text
Client requests Spike
        |
        v
CharacterIntent(Spike)
        |
        v
Simulation checks current state
        |
        +---- invalid -> no Spike state transition
        |
        +---- valid   -> update trajectory / state
```

A client never directly owns authoritative gameplay state.

---

## 4. State ownership

Gameplay state is stored outside systems.

Conceptually:

```text
World Storage
    |
    +-- Components
    +-- Gameplay State
    +-- Match State
    +-- Rally State
    +-- Trajectory State
    +-- Intent Storage (per simulation step)
```

Systems are intended to be behavior that **consumes and transforms state**, not long-lived owners of gameplay state.

Do not introduce persistent gameplay state into a system unless there is a deliberate runtime/scheduler reason.

---

## 5. ComponentStorage and World model

`ComponentStorage` is intended to represent **world-level component storage**, not one isolated `ComponentStorage` object per match.

The world will contain multiple simulation chunks.

Conceptually:

```text
World
 |
 +-- Chunk 0 -> Match 0
 +-- Chunk 1 -> Match 1
 +-- Chunk 2 -> Match 2
 +-- ...
 +-- Chunk N -> Match N
```

A chunk is the unit of match-local simulation data.

When a match is destroyed, the match/chunk allocation is released as a whole. The runtime is expected to recycle the chunk data so that a later match can acquire it again.

This is intentional and should not be confused with a design where arbitrary entities are dynamically created/destroyed independently during normal gameplay.

---

## 6. Chunk identity and data access

The future runtime is chunk-aware.

Conceptually, APIs that currently look like:

```cpp
GetData(...)
GetObjectData(...)
```

will evolve toward the equivalent of:

```cpp
GetData(chunkId, ...)
GetObjectData(chunkId, ...)
```

The important invariant is:

```text
(chunk, entity) -> the correct simulation data for that match
```

Therefore, when adding multi-match support, do not accidentally reintroduce hidden global/default-match access.

`DEFAULT_MATCH` exists for the current runnable/test configuration.

---

## 7. No independent entity lifecycle in the current gameplay model

The current simulation model does not require arbitrary entity destruction during gameplay.

The lifecycle is closer to:

```text
Acquire Chunk
    -> Initialize Match
    -> Simulate
    -> Finish / Destroy Match
    -> Release / Recycle Chunk
```

Do not infer an entity-by-entity deletion architecture from the existence of an ECS-style entity ID.

The chunk/match is the important lifecycle boundary.

---

## 8. Parallel simulation goal

One of the major goals is to run many matches without render objects.

Conceptually:

```text
simMatch(chunk0)
simMatch(chunk1)
simMatch(chunk2)
...
```

and eventually:

```text
Worker 0 -> chunk 0, 4, 8, ...
Worker 1 -> chunk 1, 5, 9, ...
Worker 2 -> chunk 2, 6, 10, ...
...
```

The expected property is that independent chunks do not share mutable gameplay state.

This enables:

- server-side multi-match simulation;
- offline AI training;
- AI-vs-AI simulation;
- large-scale replay/testing.

The simulation workload is expected to be the computationally heavy part. Network and rendering should remain thin adapters around it.

---

## 9. Determinism

Deterministic simulation is a design goal.

Given:

```text
same initial state
+
same input sequence
+
same simulation configuration
```

the simulation should produce the same result.

Randomness may be introduced later, but it must be an explicit simulation input/state rather than accidental uncontrolled randomness.

Determinism is important for:

- server authority;
- replay;
- debugging;
- AI training;
- reproducible tests.

---

## 10. Frame-latency server model

The intended online architecture is frame-pipelined rather than blocking the network thread on simulation work.

Conceptually:

```text
Client sends input frame N
        |
        v
Input queue
        |
        v
Server simulates frame N-2
        |
        v
State / snapshot queue
        |
        v
Server sends result for frame N-4
        |
        v
Client
```

The exact offsets are part of the runtime/network design and may evolve.

The important principle is:

```text
Network input/output and simulation computation are separate stages.
```

The server receives client input, converts it into Intent internally, and remains authoritative over the resulting state.

The client does **not** send authoritative gameplay state or trusted Intent as the source of truth.

---

## 11. Server-authoritative model

For online play:

```text
Client
   |
   | Input packet
   v
Server
   |
   | Input -> Intent
   v
Simulation
   |
   | authoritative state
   v
Output / snapshot packet
   |
   v
Client render
```

The Unity client should not need to know the internal ECS structure.

The client contract should expose only what it needs:

### Input contract

A set of game-defined input commands/enums.

### Output contract

Only the components/state required by the client to render or present the current simulation result.

Everything else remains a server/simulation concern.

---

## 12. Unity is a consumer/adapter, not the simulation core

The intended relationship is:

```text
Simulation Core
      |
      +---- Unity client adapter
      +---- Headless server
      +---- AI training adapter
      +---- Test/replay adapter
```

Unity does not define:

- authoritative positions;
- collision outcomes;
- trajectory results;
- gameplay legality;
- rally state;
- server truth.

Unity consumes simulation output and sends input signals back through the contract.

The current Axmol integration exists so simulation behavior can be observed and tested quickly.

The eventual headless runtime may remove the render dependency entirely and use a lighter math/data layer.

---

## 13. Physics / trajectory design philosophy

The trajectory implementation is deliberately designed around functions that are easy to reason about, test, and evaluate quickly.

A useful conceptual model is:

```text
x = f(t)
y = g(x)

therefore:
position(t) = ( f(t), g(f(t)) )
```

For example, the current parabolic representation can be viewed as:

```text
y = a(x + b)^2 + c
```

with horizontal motion determined separately.

This is not intended to compete with a general-purpose rigid-body physics engine.

The design priorities are:

- deterministic behavior;
- cheap computation;
- easy prediction;
- easy unit testing;
- easy trajectory inspection;
- stable gameplay behavior;
- ability to add controlled modifiers later.

Possible future modifiers include gravity, wind, spin, drag, knockback, etc.

New forces/modifiers should be added without destroying the stable trajectory contract unless the gameplay model requires a deliberate change.

---

## 14. Why the project does not use arbitrary physics for everything

A general-purpose physics simulation can be more expensive and harder to reason about than required for this project.

This runtime is optimized for gameplay simulation and large numbers of independent simulations, not maximum physical realism.

The intended trade-off is:

```text
Predictability + speed + testability + controllability
        over
Maximum physical realism
```

This choice is deliberate.

---

## 15. AI integration

The AI is another Intent producer.

```text
AI model / policy
      |
      v
CharacterIntent
      |
      v
Normal simulation validation
      |
      v
Authoritative state
```

The simulation does not care whether the Intent came from:

- rule-based AI;
- KNN;
- decision tree;
- neural network;
- another learned model;
- player input;
- replay data.

The current AI implementations include baseline/test behavior intended to keep rallies running and generate useful simulation/log data.

Do not interpret the current baseline AI as the final learning architecture.

---

## 16. AI training mode

The long-term AI workflow is intended to run headlessly.

Conceptually:

```text
AI policy
   -> Intent
   -> Simulation
   -> observation / event data
   -> training / evaluation
```

Many independent chunks/matches can be simulated in parallel.

Unity rendering is not required for the training loop.

A learned AI should ultimately control the character through the same Intent boundary used by other input sources.

---

## 17. Logging and dataset generation

Current CSV/logging code is primarily a **development and observation tool**.

It is not the final universal data format.

Logging may be placed at specific simulation points where events need to be validated or captured. This is intentional.

The project may later have multiple output mechanisms for different purposes, such as:

```text
simulation events
    -> debug log

selected events
    -> CSV dataset

state history
    -> replay/binary format

network-facing state
    -> snapshot/packet format
```

These outputs serve different contracts and should not be forced into one universal logging layer.

---

## 18. Why test helpers may look unusual

Files/classes containing names such as:

```text
TestTrajectory
TrajectoryTestConfig
TrajectoryTestData
GetPositionData
```

may contain shortcuts, fixed-size buffers, singleton test state, or render-friendly structures.

These are intended to make validation faster during development.

**Do not report these as final production architecture problems without first checking whether the code belongs to the test/prototype layer.**

The fact that a helper is not ideal for a future multi-threaded runtime does not mean the current test implementation is incorrect.

---

## 19. System scheduling

The current runtime uses explicit system ordering.

For example, conceptually:

```text
Input generation
    -> action/state preparation
    -> jump preparation
    -> trajectory calculation
    -> velocity intent
    -> intent application
    -> gameplay rules
    -> render/output
```

The order matters because some phases may consume results produced by earlier phases.

A future parallel scheduler must preserve these dependencies explicitly.

Do not parallelize systems merely because they are separate classes. Parallelism must respect read/write dependencies on shared chunk data.

---

## 20. What counts as a real bug

When reviewing this repository, distinguish between:

### Real architectural bugs

Examples:

- a system or adapter directly bypasses Intent and mutates authoritative state without a deliberate reason;
- simulation depends on rendering to compute gameplay results;
- mutable gameplay state becomes unintentionally global across chunks;
- one chunk can modify another chunk's state without an explicit world-level operation;
- deterministic results depend on uncontrolled external state;
- a network client can directly authoritatively define simulation state.

### Technical debt / future work

Examples:

- replacing Axmol math types for the headless build;
- replacing raw pointers with a production allocator/pool;
- adding the final network contract;
- implementing the final snapshot serialization;
- replacing prototype logging;
- introducing the parallel scheduler;
- moving fixed test assumptions into final chunk configuration.

### Intentional prototype/test code

Examples:

- fixed-size `ObjectData` test views;
- `DEFAULT_MATCH` in the one-match test stage;
- `TestTrajectory` singleton;
- direct render hooks used only to observe simulation behavior.

Do not mix these categories during review.

---

## 21. Current development order

The project is being developed in phases.

### Phase 1 — simulation correctness

- Intent flow;
- trajectory correctness;
- state transitions;
- gameplay rules;
- collision/trajectory behavior;
- event/log validation.

### Phase 2 — simulation isolation

- chunk-aware data access;
- chunk acquisition/recycling;
- deterministic multi-match execution;
- parallel simulation.

### Phase 3 — runtime/network

- Unity input/output contract;
- packet definitions;
- frame queues;
- server-authoritative execution;
- snapshot/output contract.

### Phase 4 — headless / AI

- headless simulation build;
- high-throughput multi-match simulation;
- AI observation interfaces;
- training/evaluation runners.

The code should not be judged as if all four phases have already been implemented.

---

## 22. Review mindset for humans and AI coding agents

Before changing code, answer these questions:

1. Is this file part of the simulation core, an adapter, or test/prototype tooling?
2. Does the change preserve `Input -> Intent -> Simulation -> State`?
3. Does the change introduce hidden mutable state shared by chunks?
4. Does the change make render/UI/network code authoritative over simulation state?
5. Does the change break deterministic/reproducible simulation?
6. Does the change unnecessarily force a final architecture before the current test phase is complete?

Prefer the smallest change that improves correctness without prematurely forcing later-phase abstractions.

---

## 23. Final architectural summary

The intended end-state is approximately:

```text
                          CLIENT / AI / REPLAY
                                  |
                              Input Contract
                                  |
                                  v
                               Intent
                                  |
                                  v
                    +---------------------------+
                    |     SIMULATION WORLD       |
                    |                           |
                    |  Chunk 0  Chunk 1 ... N  |
                    |     |       |             |
                    |     v       v             |
                    |  Components / State      |
                    |           ^              |
                    |           |              |
                    |        Systems            |
                    +-----------+---------------+
                                |
                         authoritative result
                                |
                 +--------------+---------------+
                 |              |               |
               Unity         Server          AI/Replay
              render        snapshot        observation
```

The core idea is to keep the simulation independent from its consumers while allowing the same simulation code to serve multiple products and workflows.

---

## 24. Short version for code reviewers

If you only remember five things about this repository, remember these:

```text
1. This is a simulation runtime in development, not just a renderer-driven game.
2. Input becomes Intent; systems validate Intent and update authoritative state.
3. Components/state belong to the world/chunk data, not to systems.
4. Unity/Axmol is currently used to observe/test the simulation, not to define gameplay truth.
5. Some current test helpers are intentionally temporary and should not be mistaken for final runtime architecture.
```
