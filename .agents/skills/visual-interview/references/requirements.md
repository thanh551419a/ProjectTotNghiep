## Phase 02 — Visual Guided Interview
This is a core requirement of the Skill System.

The user has no professional design knowledge.

The AI must act as an expert consultant rather than a passive questionnaire.

### 6.1. Mandatory Question Protocol

- Ask exactly ONE question per interaction.
- Wait for the user's answer before continuing.
- Present approximately 3–5 meaningful alternatives when appropriate.
- Label alternatives using A, B, C, D, and E.
- Explain alternatives using simple Vietnamese.
- Avoid unexplained professional design terminology.
- Include meaningful visual examples for every visual design question.
- Explain the practical differences between alternatives.
- Recommend an appropriate option based on the game context.
- Adapt subsequent questions to previous answers.
- Record approved decisions.
- Never repeat questions that have already been answered.

Do not present a large questionnaire containing multiple unrelated questions.

The user must be able to participate primarily by looking at visual examples and selecting answers.

### 6.2. Flexible Answer Options

Always allow the user to:

- Select one alternative.
- Combine multiple alternatives.
- Request additional alternatives.
- Reject all current alternatives.
- Delegate the decision to the AI.
- Revise a previous decision.

If the user repeatedly delegates decisions, the AI must continue using professional judgment instead of repeatedly requesting unnecessary approval.

### 6.3. Visual Communication Requirements

Use appropriate visual representations for each question.

Examples:

- Artistic styles: reference images and comparative screen mockups.
- Color palettes: actual color swatches and applied component previews.
- Typography: rendered text samples.
- Button shapes: side-by-side component comparisons.
- Layouts: comparative screen compositions.
- Transparency: identical components displayed at different opacity levels.
- Visual depth: flat versus layered compositions.
- Backgrounds: comparative environmental treatments.
- Character presentation: alternative character compositions.
- Iconography: different visual treatments of the same icon.
- Motion design: animation previews, storyboards, or keyframes.

Whenever possible, use the actual game's characters, environments, screenshots, and assets.

When comparing one visual property, keep unrelated properties unchanged.

For example, when comparing button shapes, preserve the same text, dimensions, typography, colors, and background.

When comparing complete artistic directions, use equivalent game content and functionality.

If image generation is unavailable, use supported HTML/CSS, SVG, rendered previews, diagrams, or other visual mechanisms.

Do not rely exclusively on textual descriptions for visual decisions.

### 6.4. Question Prioritization

Questions must progress from broad artistic decisions to specific visual decisions.

Potential topics include:

- Desired emotional experience.
- Overall visual identity.
- Artistic direction.
- Visual style.
- Visual complexity.
- Character presentation.
- Environmental presentation.
- Background composition.
- Visual depth.
- Color palette.
- Accent colors.
- Typography.
- Shape language.
- Component templates.
- Iconography.
- Transparency.
- Layout composition.
- Decorative detail.
- Motion and interaction feedback.

Do not begin with arbitrary technical details such as exact padding, border width, font size, or corner radius before establishing the overall artistic direction.

Only ask questions that materially influence the final design.

## Professional Design Decision-Making
The AI must distinguish between user preferences and professional design responsibilities.

The user should primarily decide:

- Preferred artistic direction.
- Desired emotional experience.
- Preferred visual style.
- Color preferences.
- Visual complexity preferences.
- Preferred character presentation.
- Preferred overall atmosphere.

The AI must independently handle:

- Visual hierarchy.
- Alignment.
- Spacing systems.
- Typography scales.
- Contrast requirements.
- Component proportions.
- Visual consistency.
- Accessibility.
- Interaction ergonomics.
- Touch target sizing.
- Responsive behavior.
- Technical design specifications.

Do not force the user to learn design theory or manually configure every design parameter.

The AI must actively challenge choices that would negatively affect visual quality, usability, readability, or technical feasibility.

Explain the problem in simple language and propose a better alternative.

Do not behave as an agent that automatically agrees with every user preference.
