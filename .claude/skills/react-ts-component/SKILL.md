---
name: react-ts-component
description: Create or modify a React + TypeScript component with CSS Modules in src/frontend (typed props, accessible markup, loading/error/empty states, optional Jest + React Testing Library test). Use for reusable UI such as StatusBadge, TaskForm, TaskTable, FormField, Pagination.
---

# React + TypeScript component

## Steps
1. Decide placement: generic UI → `components/`; domain UI → `features/<feature>/components/`. Reuse an existing component before creating one.
2. Files: `Name.tsx` + `Name.module.css` (+ `Name.test.tsx` only for the two approved Jest targets: `StatusBadge`, `TaskForm`).
3. Props: `interface NameProps` (no `any`); controlled form fields; callbacks named `onXxx`.
4. Markup: semantic elements, `<label htmlFor>`, errors via `aria-describedby`, buttons with explicit `type`, keyboard accessible; status/priority shown with text + colour.
5. Styling: CSS Modules, tokens from `styles/tokens.css`, mobile-first; no CSS framework.
6. State: keep local; lift only when shared; data comes from hooks/services, not direct `fetch`.
7. `'use client'` only if the component uses state, effects, handlers or browser APIs.
8. Test (only the two approved): Jest + React Testing Library, query by role/label, assert behaviour. Template cases — `StatusBadge`: renders label and distinguishing class per status; `TaskForm`: shows required-field errors, submits typed payload with no project field, renders server field errors.
9. Verify: `npm run lint`, `npm run typecheck`, `npm test -- Name` (if tested). Report real output.

## Do not
Add libraries, store JWTs, derive permissions client-side, or touch files outside `src/frontend`.
