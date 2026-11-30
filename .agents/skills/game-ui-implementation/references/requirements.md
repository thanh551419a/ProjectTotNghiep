## Phase 11 — Game AI Implementation
Create a separate implementation Skill for the Game AI Agent.

The Game AI Agent must inspect the existing project before making changes.

Use:

- The existing game as the functional source of truth.
- Figma as the reusable visual component source.
- The approved website as the screen composition and visual experience reference.
- Design tokens as the shared styling specification.
- Component mapping as the integration contract.

The Game AI Agent may modify presentation-related properties, including:

- UI assets.
- Colors.
- Typography.
- Positions.
- Dimensions.
- Anchors.
- Alignment.
- Spacing.
- Presentation-only animation.
- Decorative elements.
- Background presentation.

The Game AI Agent must preserve:

- Gameplay.
- Game logic.
- Existing functionality.
- Button callbacks.
- Event handlers.
- Data bindings.
- Navigation behavior.
- Functional component identities.
- Underlying architecture.

Do not replace working functional systems merely to reproduce the web prototype.

Do not copy HTML/CSS directly into the game engine as a substitute for native implementation.

Translate the approved visual design into the game's existing UI technology.

For Unity projects, use the existing UI architecture and appropriate native components, such as uGUI or UI Toolkit, depending on the project.

Do not migrate the UI framework without explicit authorization.

If an approved design cannot be implemented without changing functional logic, stop the affected work and report the conflict.

## Phase 12 — Visual and Functional Validation
After implementation, verify that the actual game matches the approved design and preserves existing behavior.

### Visual Validation

Compare runtime screenshots against the approved web prototype and Figma specifications.

Evaluate:

- Layout accuracy.
- Component appearance.
- Typography.
- Colors.
- Visual hierarchy.
- Character presentation.
- Background composition.
- HUD readability.
- Visual depth.
- Interaction states.
- Resolution compatibility.
- Overall artistic consistency.

### Functional Validation

Verify:

- All existing buttons retain their intended behavior.
- Navigation remains unchanged.
- Dynamic data remains correctly bound.
- Gameplay remains unchanged.
- Existing event handlers remain operational.
- No unauthorized functionality was introduced.
- No existing functionality was removed.
- No presentation changes interfere with gameplay input.

Use runtime screenshots for visual validation.

Use automated tests, runtime logs, and functional verification for behavior validation.

Do not rely on screenshots alone to conclude that game functionality remains correct.

Report all visual deviations, technical limitations, and unresolved issues.
