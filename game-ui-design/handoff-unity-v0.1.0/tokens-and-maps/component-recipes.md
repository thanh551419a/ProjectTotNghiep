# Night Ticket component recipes · 0.1.0

The token file supplies CSS values and native variable names. Replace dots with hyphens after the CSS prefix `--`. Replace dots with slashes for Figma. Color aliases retain links to primitive colors. Numeric values carry units in JSON. Web dimensions use CSS pixels; native layouts use Figma design units. The reference screen map uses normalized safe-content anchors with top-left origin. Device targets are design test fixtures.

| Component family | Construction, states and content |
| --- | --- |
| Hub HUD and account progress | Pin the header to the safe top edge. Group the level and EXP on the left. Align wallet values, settings and inventory on the right. Use tabular digits. Expose account name, level, value and maximum separately. |
| Athlete and hero | Contain the full pose and preserve the floor contact. Keep the artwork above the warm light field. A separate selectable summary carries player name, role and level. |
| Mode and primary action | Ivory ticket, dark display label, body-size detail. Decorative tear line sits outside the text. Compact layouts shorten the supporting line before shrinking the hit target. Provide a lock reason and a disabled action when entry is unavailable. |
| Utility and secondary action | Dark row, left label and trailing cue. Press darkens the backing and applies a short inward displacement. Focus draws a 3 px outer ring. Preserve Escape and contextual Back. |
| Collection and detail | Scroll the collection independently while the selected detail stays visible. Use both a marker and text to distinguish selected, owned and equipped items. Align current and proposed values on the same baseline. |
| Modal | Opaque charcoal panel above the active screen. Keep the consequence, cost and confirmation together. Return focus to the invoking control on dismissal. |
| Slider, toggle and stepper | Expose label, current value, limits and choice independently. Repeat input only where the game supports it. Focus surrounds the active handle or step; disabled endpoints retain a visible reason or boundary value. |
| Score and feedback | Opaque strip behind digits, shown at the safe top. Contact speed and height use transient labels. Keep overlays away from the central ball path. |
| Movement and action controls | Anchor controls in opposite lower corners. Preserve direct taps, press/release, held Bump, drag strength selection, native cooldown timing and user layout overrides. A cooldown shows remaining time and a progress mask. Preserve hit areas during press animation. |

Interactive targets have a 44 CSS-pixel minimum design size. Focus uses a visible contour; selection adds a persistent marker. Reduced motion replaces displacement with an immediate state change. At compact heights, secondary menu and dialog content scrolls inside fixed bounds. In matches the player's custom layout takes precedence. Measure actual hit geometry, safe insets and collision against the moving ball on physical devices during later QA.
