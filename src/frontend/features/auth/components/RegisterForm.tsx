"use client";

import { useState, type FormEvent } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { ErrorMessage } from "@/components/common/ErrorMessage";
import { FormField } from "@/components/forms/FormField";
import { authService } from "@/services/authService";
import { ApiError } from "@/services/errors";
import { fieldError } from "@/utils/formErrors";
import { PASSWORD_HINT, looksLikeEmail, maxLength, required } from "@/utils/validation";
import styles from "./AuthForm.module.css";

export function RegisterForm() {
  const router = useRouter();
  const [fullName, setFullName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [clientErrors, setClientErrors] = useState<Record<string, string>>({});
  const [serverError, setServerError] = useState<ApiError | null>(null);
  const [pending, setPending] = useState(false);

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    const errors: Record<string, string> = {};
    const nameError = required(fullName, "Full name") ?? maxLength(fullName, 100, "Full name");
    const emailError = required(email, "Email") ?? looksLikeEmail(email);
    const passwordError = required(password, "Password");
    if (nameError) errors.fullName = nameError;
    if (emailError) errors.email = emailError;
    if (passwordError) errors.password = passwordError;
    setClientErrors(errors);
    if (Object.keys(errors).length > 0) return;

    setPending(true);
    setServerError(null);
    try {
      await authService.register({ fullName: fullName.trim(), email: email.trim(), password });
      router.replace("/login");
    } catch (cause) {
      setServerError(cause instanceof ApiError ? cause : null);
      setPending(false);
    }
  }

  const fe = serverError?.fieldErrors;
  return (
    <form className={styles.form} onSubmit={onSubmit} noValidate>
      {serverError ? (
        <div className={styles.banner}>
          <ErrorMessage message={serverError.message} />
        </div>
      ) : null}
      <FormField
        id="fullName"
        name="fullName"
        label="Full name"
        autoComplete="name"
        value={fullName}
        onChange={(e) => setFullName(e.target.value)}
        error={clientErrors.fullName ?? fieldError(fe, "fullName")}
      />
      <FormField
        id="email"
        name="email"
        label="Email"
        type="email"
        autoComplete="email"
        value={email}
        onChange={(e) => setEmail(e.target.value)}
        error={clientErrors.email ?? fieldError(fe, "email")}
      />
      <FormField
        id="password"
        name="password"
        label="Password"
        type="password"
        autoComplete="new-password"
        hint={PASSWORD_HINT}
        value={password}
        onChange={(e) => setPassword(e.target.value)}
        error={clientErrors.password ?? fieldError(fe, "password")}
      />
      <button type="submit" className="btn btn-primary" disabled={pending}>
        {pending ? "Creating account…" : "Create account"}
      </button>
      <p className={styles.footer}>
        Already registered? <Link href="/login">Sign in</Link>
      </p>
    </form>
  );
}
