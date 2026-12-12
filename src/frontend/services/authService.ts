import type {
  BrowserLoginResponse,
  LoginRequest,
  RegisterRequest,
  UserResponse,
} from "@/types/api";
import { apiRequest } from "./apiClient";

export const authService = {
  login: (request: LoginRequest) =>
    apiRequest<BrowserLoginResponse>("/auth/login", { method: "POST", body: request }),
  register: (request: RegisterRequest) =>
    apiRequest<UserResponse>("/auth/register", { method: "POST", body: request }),
  logout: () => apiRequest<void>("/auth/logout", { method: "POST" }),
  me: (signal?: AbortSignal) => apiRequest<UserResponse>("/api/auth/me", { signal }),
};
