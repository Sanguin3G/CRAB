# CRAB visual system

CRAB uses an 80% modern information-design / 20% classic-software personality
balance. The workspace is dense, record-centric, and keyboard-friendly; its
warmth comes from a living blue-crab mark, recognizable object icons, compact
bevels, indicator lights, and tactile controls.

## Semantic tokens

- Teal (the --crm-accent token) identifies CRM operations: navigation, active
  tabs, focus, connected CRM state, and primary actions.
- Berry (the --assistant-accent token) identifies CRAB Assistant and future
  intelligence affordances. It is not an error color.
- Green, amber, red, and gray retain status semantics for healthy/success,
  attention, genuine failure or risk, and inactive/unavailable states.
- Light mode uses off-white and white surfaces. Dark mode uses graphite and
  charcoal surfaces rather than navy panels.

## Brand and controls

The mascot is a compact SVG: teal shell, berry claws, cream highlights, and
dark eyes. It is used in the shell, assistant utility, start screen, and
favicon. Icons use small, recognizable workstation metaphors and remain paired
with text in normal navigation.

Buttons, tabs, selected navigation, and badges may use a 1px border, a slight
highlight, and a restrained shadow. Pressed controls move only one pixel
inward. Content sections rely on borders, rows, and spacing instead of layers
of floating cards.

Appearance is localStorage-backed under the typed user-preferences service.
The bottom user menu exposes a nested System/Dark/Light choice, with System
following the device color-scheme media query. Focus is visible, text labels
remain alongside expanded navigation icons, compact navigation has accessible
tooltips/titles, and color is never the only status signal.

## Sizing baseline

CRAB runs at the normal 100% browser setting, but its calibrated workstation
baseline is designed to have the readability and control proportions of a
slightly enlarged desktop view. This is not implemented with browser zoom or
a global transform. Supporting text, hit areas, tabs, data rows, and small
controls are enlarged selectively while useful content density is preserved.

The desktop application rail is intentionally spacious at approximately
255px. Narrow layouts use the canonical top navigation rather than inheriting
either desktop rail mode, preventing horizontal overflow and keeping the user
menu available at the top end of the shell.
