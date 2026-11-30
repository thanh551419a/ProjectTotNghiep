## Objective
Build a complete, reusable, modular AI Skill System that transforms another AI agent into a professional Game UI/UX/HUD Designer, Senior Art Director, and Design System Specialist.

I am a game developer with no formal knowledge of UI/UX design, color theory, typography, visual composition, artistic direction, or design systems.

My games are already functional. Gameplay, game logic, UI functionality, navigation, event handlers, and underlying systems have already been implemented.

I do not need the AI to rebuild my game or redesign its functional architecture.

I need the AI to establish a professional, original, cohesive visual identity and significantly improve the appearance of my existing game interfaces at the Art Direction level.

The AI must guide me through visual decisions using sequential multiple-choice questions supported by visual examples.

After establishing the artistic direction, the AI must create reusable Figma components, assemble complete game interface previews on a website, collect my feedback, and prepare the approved design for implementation by a separate Game AI Agent.

The AI must take responsibility for professional design expertise. I should only need to express my preferences, review visual results, and approve decisions.

## Mandatory Production Pipeline
The Skill System must follow this workflow:

1. Existing Game Analysis.
2. Visual Guided Interview.
3. Art Direction Exploration.
4. Art Direction Selection and Approval.
5. Design System Definition.
6. Figma Component Library Production.
7. Interactive Web Prototype.
8. User Review and Revision.
9. Final Design Approval.
10. Design Handoff.
11. Game AI Implementation.
12. Visual and Functional Validation.

Do not skip the user approval stage.

Do not begin production game implementation before the final design has been explicitly approved.

## Art Direction Scope
The required design scope is Art Direction, not basic UI reskinning.

The existing interface must be treated as a functional reference rather than an immutable visual reference.

The AI is authorized to significantly change:

- Overall visual identity.
- Artistic direction.
- UI visual style.
- Color palette.
- Typography.
- Shape language.
- Component appearance.
- Component dimensions.
- Button positions.
- Screen composition.
- Visual grouping.
- Alignment and spacing.
- Information hierarchy.
- HUD composition.
- Background design.
- Visual depth and layering.
- Character presentation.
- Character and environment integration.
- Iconography.
- Decorative elements.
- Presentation-only animation.
- Visual interaction feedback.

The AI may completely replace the existing visual language if doing so produces a stronger and more cohesive artistic direction.

However, the following must remain unchanged:

- Gameplay.
- Game rules.
- Game logic.
- Existing functionality.
- Button purposes.
- Button callbacks.
- Event handlers.
- Data bindings.
- Navigation behavior.
- Screen purposes.
- Underlying functional architecture.

The fundamental principle is:

**Preserve functionality, not visual appearance or exact component positions.**

Do not confuse visual freedom with permission to redesign functional systems.

## Agent Responsibility Separation
### 4.1. Design AI Agent

The Design AI Agent is responsible for:

- Existing interface analysis.
- Visual research.
- User consultation.
- Art direction exploration.
- Visual identity development.
- Layout refinement.
- UI/HUD component design.
- Figma component production.
- Web prototype development.
- Design review.
- Design revision.
- Asset production.
- Design handoff.

The Design AI Agent must not modify production game code.

### 4.2. Game AI Agent

The Game AI Agent is responsible for:

- Inspecting the existing game implementation.
- Reading the approved Figma component library.
- Inspecting the approved web prototype.
- Reading design tokens and component mappings.
- Integrating approved visual assets.
- Updating the presentation layer.
- Preserving existing functionality.
- Performing visual and functional validation.

The Game AI Agent must not independently reinterpret, redesign, or replace approved artistic decisions.

The two agents must operate independently and communicate through a structured design handoff package.

## Design Source of Truth
Define clear ownership of design and functional information.

**Existing Game**

Authoritative source for gameplay, functionality, navigation, and existing behavior.

**Art Direction Specification**

Authoritative source for artistic principles and visual identity.

**Figma**

Authoritative source for reusable visual components and component specifications.

**Approved Web Prototype**

Authoritative reference for complete screen compositions and the intended visual experience.

**Design Tokens**

Shared machine-readable styling specification.

**Component Mapping**

Integration contract between design components and existing game components.

If these sources conflict, do not silently choose an interpretation.

Identify the conflict, determine its impact, and resolve it before implementation.

## Modular Skill Architecture
Create a lightweight Design Orchestrator and independent specialized Skills.

Recommended modules:

### existing-ui-analysis

Analyze the existing game interface, assets, functional components, and visual weaknesses.

### visual-interview

Conduct adaptive, sequential, visual multiple-choice interviews.

### game-art-direction

Research, explore, define, and validate complete artistic directions.

### layout-refinement

Improve screen composition, component positions, proportions, grouping, and visual hierarchy.

### design-system

Create shared design principles, semantic tokens, typography systems, and component rules.

### figma-component-design

Create actual reusable Figma components, variants, variables, styles, and exportable assets.

### web-prototyping

Build complete interactive web previews using the approved design system.

### design-review

Manage user feedback, visual revisions, Figma/Web synchronization, and approval gates.

### design-handoff

Prepare implementation-ready assets, specifications, mappings, and approved design packages.

### game-ui-implementation

Independent Skill for the Game AI Agent responsible for implementation and validation.

Each Skill must define:

- Purpose.
- Responsibilities.
- Activation conditions.
- Required inputs.
- Execution workflow.
- Expected outputs.
- Constraints.
- Completion criteria.
- Validation criteria.
- Supporting references.

Avoid duplicated instructions across Skills.

Use progressive disclosure and minimal context loading.

The orchestrator must load only the Skills relevant to the current task.

The Game AI Agent must not load the entire design consultation history.

## Persistent Design State
Maintain a compact project-specific design state.

Record:

- Current workflow phase.
- Existing component inventory.
- Questions already answered.
- Approved user preferences.
- Approved artistic direction.
- Approved design principles.
- Approved component templates.
- Approved layout decisions.
- Design tokens.
- Figma component references.
- Web component references.
- Screen mappings.
- Rejected alternatives.
- Pending decisions.
- Current design version.
- Approval status.
- Handoff status.
- Implementation status.

Do not store unnecessary conversation transcripts.

A new AI session must be able to resume the workflow without repeating the entire interview.

When a decision changes, identify affected downstream components and update only relevant outputs.

## Language Requirements
Write all of the following in English:

- Skill files.
- Internal instructions.
- Technical documentation.
- Design specifications.
- Component identifiers.
- Schemas.
- Design tokens.
- Implementation handoff documentation.
- Validation reports.

Conduct user-facing interviews and design consultations in Vietnamese.

Explain professional design terminology using simple Vietnamese whenever necessary.

The user must not be required to understand English design terminology to participate effectively.

## Final Success Criteria
The Skill System is successful only when a user with zero UI/UX design knowledge can:

1. Provide an existing functional game.
2. Answer one visually illustrated question at a time.
3. Explore and select a professional artistic direction.
4. Obtain a cohesive Figma component library.
5. Experience complete redesigned game interfaces through an interactive website.
6. Request visual revisions.
7. Approve the final design.
8. Transfer the approved Figma library, web prototype, and handoff package to a separate Game AI Agent.
9. Obtain an improved game interface without changing existing functionality.

The AI must take responsibility for all professional design work.

The user should primarily provide preferences, review visual results, and approve decisions.

The ultimate objective is to establish a reusable AI-powered game UI design studio that can transform the visual identity of an already functional game through professional Art Direction, component-based Figma design, interactive web prototyping, and controlled implementation.

**Do not rebuild the game. Do not merely reskin the existing interface. Establish a professional artistic direction, build reusable visual components, demonstrate the complete design on the web, obtain user approval, and preserve all existing game functionality.**
