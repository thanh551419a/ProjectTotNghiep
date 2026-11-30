# Native Home study · 0.1.0

Use an empty Figma Design draft for local review. Import manifest.json via Plugins → Development → Import plugin from manifest, then run Night Ticket Home Study. If your desktop build requires a registered development ID, create a local Design plugin in Figma and use its assigned manifest ID. The script creates a separate page. It requires no network access.

The plugin carries the Phase 05 tokens and local serve sprite. It creates native variables, three component sets with five variants each, editable label/detail properties and a Home frame assembled with instances. The script writes its readback JSON to the developer console and to the page plugin data key home-readback. Repeated runs stop when the study page already exists. If execution fails partway, inspect the partial draft before retrying.

For G3, inspect text, notches, full-body framing, verified component IDs, actual alias bindings and per-instance overrides at 960 × 540. Supply the Figma file link and readback from the created page. Check the representative frame against directions/c.png before extending the library to other screens. The package has passed JavaScript syntax checks only. Publishing is outside the local review step.
