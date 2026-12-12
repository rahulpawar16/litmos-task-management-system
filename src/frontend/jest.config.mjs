import nextJest from "next/jest.js";

const createJestConfig = nextJest({ dir: "./" });

// Jest covers exactly two component tests (StatusBadge, TaskForm). E2E lives in tests/e2e (Playwright).
export default createJestConfig({
  testEnvironment: "jsdom",
  setupFilesAfterEnv: ["<rootDir>/jest.setup.ts"],
  moduleNameMapper: { "^@/(.*)$": "<rootDir>/$1" },
  testMatch: ["<rootDir>/**/*.test.ts", "<rootDir>/**/*.test.tsx"],
  testPathIgnorePatterns: ["<rootDir>/node_modules/", "<rootDir>/.next/"],
});
