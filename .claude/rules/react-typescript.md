---
paths:
  - "src/frontend/**/*.ts"
  - "src/frontend/**/*.tsx"
---

# React + TypeScript rules

- `tsconfig` `strict: true`. No `any`, no `@ts-ignore` (use `@ts-expect-error` with a reason only if unavoidable). Use `unknown` and narrow.
- Function components and hooks only. One exported component per file; file name = component name (`TaskForm.tsx` + `TaskForm.module.css`).
- Props typed with an `interface`/`type` named `<Component>Props`; no prop spreading of unknown objects into DOM elements.
- Shared API types live in `types/api.ts` and mirror `docs/architecture/API-Contracts.md` exactly (camelCase; string-literal unions for enums). Do not invent fields.
- Feature code lives in `features/<auth|users|tasks|dashboard>/`; `components/` holds only generic, feature-agnostic UI. Features may import `components/`, `services/`, `hooks/`, `types/`, `utils/`; features must not import each other's internals.
- Hooks: `useXxx` in `features/*/hooks` or `hooks/` (generic only). Always handle cancellation (AbortController) and unmount; expose `{ data, error, isLoading, reload }`.
- Forms: controlled inputs, `<label htmlFor>`, errors linked via `aria-describedby`, submit disabled while pending, form values preserved on failure, server `fieldErrors` mapped to fields.
- Do not store the JWT anywhere (state, storage, cookies from JS). Do not read `document.cookie` for auth.
- Avoid `useEffect` for derived state; avoid premature `useMemo/useCallback`.
- Keys on lists use stable ids. No index keys for reorderable data.
- Dates: store/transport UTC ISO strings; format in `utils/format.ts` only.
- ESLint (`eslint-config-next`) must pass; the format/lint hook runs `eslint --fix` on edited files.
- Jest tests exist for exactly two components (`StatusBadge`, `TaskForm`): behaviour-focused with React Testing Library; query by role/label, not class names or implementation details.
