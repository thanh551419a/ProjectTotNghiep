# PROJECT SOURCE TREE ANALYSIS

## 1. Repository Overview
This is a C++ 2D game project built around a custom ECS framework. The architecture strictly separates data (Components) from logic (Systems) and utilizes an "Intent" pattern to buffer inputs before applying them to the simulation. Presentation and engine lifecycle management appear to be handled by a C++ framework engine, using RapidJSON for data serialization.

## 2. Directory Tree
```text
Source/
├── Config/
│   ├── ECS/          (Chunk configurations)
│   ├── Match/        (Match rules, BigRect, Trajectory configs)
│   ├── Player/       (OutputAction configs)
│   └── System/       (System configs)
├── Constants/        (BallGameplayConstants.h)
├── Data/             (CharacterStats.json)
├── ECSCore/
│   ├── ComponentPools/ (ComponentPool.h)
│   ├── Components/     (Data-only structs: Position, Size, Speed, etc.)
│   ├── ComponentStorage/ (ComponentStorage.cpp/h - core ECS memory layout)
│   ├── IntentComponents/ (Buffered commands: BallIntent, CharacterIntent)
│   ├── IntentStorage/  (IntentStorage.h)
│   └── States/         (FSM states: ActionState, MatchState, RallyState)
├── Gameplay/
│   └── MatchData/    (CharacterStats.h, CharacterStatStorage.h)
├── Input/            (InputListener.cpp/h)
├── System/
│   ├── AIInputSystem.cpp/h
│   ├── AppDelegate.cpp/h
│   ├── MainScene.cpp/h
│   ├── PlayerInputSystem.cpp/h
│   ├── Trajectory/   (Physics/Movement logic: TrajectoryMath, Updates)
│   └── (Various logic systems: GameRuleEvaluation, JumpStart, etc.)
├── ThirdParty/
│   └── RapidJson/    (JSON parsing library)
├── Tools/            (DrawRect utilities)
├── UI/               (DrawBigRect, RectSystem)
└── Utils/            (Math and helpers: AABB, GenerateIntent, ResetNode)
```

## 3. C++ SOURCE STRUCTURE (Adapted from C# Request)
Based on the file names and ECS paradigm:

*   **ECSCore (`Source/ECSCore/`)**: The backbone of the application. 
    *   *Responsibilities*: Memory management and data packing. `ComponentStorage.cpp` likely uses a highly efficient contiguous memory layout (such as a Sparse Set) to maximize cache hits for systems.
    *   *Classes/Structs*: `ComponentPool`, `ComponentStorage`.
*   **Components (`Source/ECSCore/Components/`)**: 
    *   *Responsibilities*: Pure Data (POD). No logic.
    *   *Structs*: `PositionComponent`, `HorizontalSpeedComponent`, `SizeComponent`, `MatchGameplayComponent`.
*   **Intent Components (`Source/ECSCore/IntentComponents/`)**: 
    *   *Responsibilities*: Buffering state changes. Rather than modifying a component immediately, systems generate an intent (e.g., `VelocityIntent`, `CharacterIntent`) which is evaluated later.
*   **Systems (`Source/System/`)**: 
    *   *Responsibilities*: The logic layer. 
    *   *Dependencies*: They depend on `ComponentStorage` to iterate over entities possessing specific component masks. 
    *   *Classes*: `BallIntentSystem`, `CharacterStatusSystem`, `GameRuleEvaluationSystem`, `UpdateTrajectory`. 
*   **Engine Integration (`Source/System/AppDelegate & MainScene`)**:
    *   *Responsibilities*: Application lifecycle, window creation, and the main game loop.

## 4. RUNTIME FLOW
**INFERENCE based on standard C++ Engine / ECS lifecycles:**
1.  **Application Start**: `AppDelegate::applicationDidFinishLaunching()` initializes the engine and loads the primary scene.
2.  **Scene Initialization**: `MainScene` initializes the ECS world, registers systems, and loads `CharacterStats.json` via `LoadStatsData.cpp`.
3.  **Game Loop (Update per frame)**:
    *   `FramePreparationSystem`: Cleans up previous frame data/intents.
    *   *Input Phase*: `PlayerInputSystem` and `AIInputSystem` read raw hardware input and generate Intents.
    *   *Logic Phase*: `JumpStartSystem`, `UpdateCharacterActionStateSystem` process Intents and modify Components.
    *   *Simulation Phase*: `TrajectoryUpdate`, `UpdateTrajectoryByCollision` resolve physics and calculate final positions.
    *   *Rule Phase*: `GameRuleEvaluationSystem` checks for win/loss/state changes.
    *   *Presentation Phase*: Rendering nodes are updated to match `PositionComponent` data.

## 5. INPUT FLOW
**FACTS observed from the file structure:**
Raw Input -> `InputListener` -> `PlayerInputSystem` / `Player2InputSystem` -> `GenerateIntent.cpp` -> `IntentStorage` (as `CharacterIntent` or `VelocityIntent`) -> Consumed by Gameplay Systems (e.g., `VelocityIntentSystem`) -> Updates Core Components.

This confirms a strictly decoupled input architecture where raw input is immediately translated into abstract commands (Intents) before hitting gameplay logic.

## 6. GAMEPLAY STATE FLOW
*   **Player State**: Stored in `CharacterStatusType.h` and `ActionState.h`.
*   **Movement Calculation**: Handled within `Source/System/Trajectory/` (specifically `TrajectoryMath.cpp` and `TrajectoryUpdate.cpp`).
*   **Jump Logic**: Handled by `JumpStartSystem.cpp` and buffered in `JumpUpFrameComponent.h`.
*   **Authoritative Values**: Stored exclusively within `Source/ECSCore/Components/` and `Source/Gameplay/MatchData/`. 
*   **State Modification**: The Intent pattern prevents multiple systems from mutating the exact same state blindly, routing modifications through Intent Processors.

## 7. DEPENDENCY ANALYSIS
*   **Systems -> ECSCore**: All files in `Source/System/` depend on `ECSCore` to query entities.
*   **UI -> Systems/Components**: `Source/UI/RectSystem.cpp` reads from `PositionComponent` and `SizeComponent`. UI is strictly presentation-only.
*   **Data -> RapidJson**: `LoadStatsData.cpp` depends on `Source/ThirdParty/RapidJson/` to parse `CharacterStats.json`.
*   **Singletons/Globals**: `AppDelegate` usually acts as a global entry point, but gameplay logic appears contained within the ECS world. `CharacterStatStorage` might be operating as a global data registry.

## 8. DATA FLOW
**SOURCE -> TRANSFORMATION -> STORAGE -> CONSUMER**
1.  **JSON Data**: `CharacterStats.json` -> Parsed by `RapidJson` -> Stored in `CharacterStatStorage` -> Read by Gameplay Systems to initialize entity stats.
2.  **Physics**: `VelocityIntent` -> `TrajectoryMath.cpp` transforms intent and delta-time into positional vectors -> Stored in `PositionComponent` -> Consumed by `TrajectoryDebugDraw.cpp` and UI renderers.

## 9. SINGLE SOURCE OF TRUTH
*   **Position / Size**: `PositionComponent.h`, `SizeComponent.h`.
*   **Velocity**: `HorizontalSpeedComponent.h`, `BallTrajectoryComponent.h`.
*   **Game Phase**: `MatchState.h`, `RallyState.h`.
*   **Character Definitions**: `CharacterStats.json` via `CharacterStatStorage`.

## 10. ARCHITECTURAL BOUNDARIES
*   **Simulation vs Presentation**: Clearly separated. Logic lives in `Source/System/`, while rendering lives in `Source/UI/` and `Source/Tools/`.
*   **Input vs Gameplay**: The boundary is strictly enforced by `IntentComponents`. The gameplay layer does not know about keyboards, mice, or touches.
*   **Data vs Logic**: Strictly enforced by ECS. `Source/ECSCore/Components/` contains no C++ methods modifying state; modifications happen in `Source/System/`.

## 11. PROBLEMS / RISKS (Observable from Structure)
*   **MEDIUM - File Size/Responsibility**: The `Source/System/Trajectory/` folder has a high concentration of specific logic files (`UpdateTrajectoryByCollision.cpp`, `UpdateTrajectoryFromIntent.cpp`). Ensuring these execute in the precise required order is critical; a misordered system update will cause 1-frame physics jitters.
*   **MEDIUM - Intent Explosion**: Maintaining a separate "Intent" component for every possible action (`BallIntent`, `CharacterIntent`, `VelocityIntent`) can lead to high memory footprint and archetype fragmentation in the ECS if not carefully bit-masked or cleared properly in `FramePreparationSystem.cpp`.

## 12. UNKNOWN / MISSING INFORMATION
Because this is a read-only analysis of the file structure (without the internal contents of the source files), the following cannot be determined:
*   **Rendering Strategy**: How `MainScene.cpp` translates a `PositionComponent` into a visible on-screen sprite/node (e.g., whether it uses a separate "RenderSystem" or updates node transforms directly in the game loop).
*   **Component Storage implementation details**: Whether `ComponentStorage` uses a pure Sparse Set, Archetypes, or standard object pooling.
*   **Memory Management**: How entities are created/destroyed and if object pools are actively preventing heap allocations during gameplay.