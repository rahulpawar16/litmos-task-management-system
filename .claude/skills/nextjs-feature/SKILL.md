---
name: nextjs-feature
description: Build a Next.js App Router feature slice in src/frontend (route, feature components, hook, service function, types) against an agreed API contract. Use when adding or changing a page or flow such as tasks list, task create/edit, dashboard, login, or add-user.
---

# Next.js feature development

Inputs: feature name, the contract section in `docs/architecture/API-Contracts.md`, AC ids. **Stop and ask if the contract is missing or must change.**

## Steps
1. **Read** `docs/architecture/Frontend-Architecture.md` (§2 structure, §3 service layer, §6 pages) and the existing feature folder. Check the route is one of the approved routes; never add `/projects*` or user list/edit pages.
2. **Types:** add/confirm DTO types in `types/api.ts` exactly matching the contract (string-literal unions for enums).
3. **Service:** add typed functions in `services/<feature>Service.ts` that call `apiClient` (path `/bff/api/...`). No `fetch` elsewhere.
4. **Hook:** `features/<feature>/hooks/useXxx.ts` returning `{ data, error, isLoading, reload }` with AbortController cleanup.
5. **Components:** `features/<feature>/components/*` (see skill `react-ts-component`); loading, error+retry and empty states; forms map server `fieldErrors`.
6. **Route:** `app/(app)/<route>/page.tsx` stays thin — render the feature component. Use `app/(auth)` only for login/register. Put list state in the URL query string.
7. **Permissions/UX:** show actions from `permissions.canEdit/canDelete`; client validation for usability only.
8. **Verify** in `src/frontend`: `npm run lint`, `npm run typecheck`, targeted `npm test -- <file>` if a component test exists, `npm run build` when routes changed. Report real output.

## Checklist
- No business rules, project ids, or JWT handling in the frontend
- Responsive (≥320 px), labelled inputs, focus visible
- No new dependency; only files in `src/frontend/**` changed
