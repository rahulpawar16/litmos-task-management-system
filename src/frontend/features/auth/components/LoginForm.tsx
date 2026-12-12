"use client";

import { useState, type FormEvent } from "react";
import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { ErrorMessage } from "@/components/common/ErrorMessage";
import { FormField } from "@/components/forms/FormField";
import { authService } from "@/services/authService";
import { ApiError } from "@/services/errors";
import { fieldError } from "@/utils/formErrors";
import { required } from "@/utils/validation";
import styles from "./AuthForm.module.css";

// Only same-site relative paths are accepted to avoid open redirects.
function safeReturnUrl(value: string | null): string {
  return value && value.startsWith("/") && !value.startsWith("//") ? value : "/dashboard";
}

export function LoginForm() {
  const router = useRouter();
  const returnUrl = safeReturnUrl(useSearchParams().get("returnUrl"));
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [clientErrors, setClientErrors] = useState<Record<string, string>>({});
  const [serverError, setServerError] = useState<ApiError | null>(null);
  const [pending, setPending] = useState(false);

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    const errors: Record<string, string> = {};
    const emailError = required(email, "Email");
    const passwordError = required(password, "Password");
    if (emailError) errors.email = emailError;
    if (passwordError) errors.password = passwordError;
    setClientErrors(errors);
    if (Object.keys(errors).length > 0) return;

    setPending(true);
    setServerError(null);
    try {
      await authService.login({ email: email.trim(), password });
      router.replace(returnUrl);
      router.refresh();
    } catch (cause) {
      setServerError(cause instanceof ApiError ? cause : null);
      setPending(false);
    }
  }

  return (
    <form className={styles.form} onSubmit={onSubmit} noValidate>
      {serverError ? (
        <div className={styles.banner}>
          <ErrorMessage
            message={
              serverError.code === "invalid_credentials"
                ? "Invalid email or password."
                : serverError.message
            }
          />
        </div>
      ) : null}
      <FormField
        id="email"
        name="email"
        label="Email"
        type="email"
        autoComplete="email"
        value={email}
        onChange={(e) => setEmail(e.target.value)}
        error={clientErrors.email ?? fieldError(serverError?.fieldErrors, "email")}
      />
      <FormField
        id="password"
        name="password"
        label="Password"
        type="password"
        autoComplete="current-password"
        value={password}
        onChange={(e) => setPassword(e.target.value)}
        error={clientErrors.password ?? fieldError(serverError?.fieldErrors, "password")}
      />
      <button type="submit" className="btn btn-primary" disabled={pending}>
        {pending ? "Signing in…" : "Sign in"}
      </button>
      <p className={styles.footer}>
        No account? <Link href="/register">Create one</Link>
      </p>
    </form>
  );
}
