"use client";

import { useState, type FormEvent } from "react";
import { EmptyState } from "@/components/common/EmptyState";
import { ErrorMessage } from "@/components/common/ErrorMessage";
import { FormField } from "@/components/forms/FormField";
import { useCurrentUser } from "@/features/auth/hooks/useCurrentUser";
import { ApiError } from "@/services/errors";
import { userService } from "@/services/userService";
import { fieldError } from "@/utils/formErrors";
import { PASSWORD_HINT, looksLikeEmail, maxLength, required } from "@/utils/validation";
import styles from "./AddUserForm.module.css";

/** Onboarding form only (POST /api/users): no user list, edit or delete exists. */
export function AddUserForm() {
  const currentUser = useCurrentUser();
  const [fullName, setFullName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [clientErrors, setClientErrors] = useState<Record<string, string>>({});
  const [serverError, setServerError] = useState<ApiError | null>(null);
  const [createdName, setCreatedName] = useState<string | null>(null);
  const [pending, setPending] = useState(false);

  // Cosmetic: the API returns 403 for non-admins regardless of what the UI shows.
  if (currentUser.role !== "Admin") {
    return (
      <EmptyState
        title="Administrators only"
        description="Only an administrator can add users. Ask an administrator if someone needs access."
      />
    );
  }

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
    setCreatedName(null);
    if (Object.keys(errors).length > 0) return;

    setPending(true);
    setServerError(null);
    try {
      const created = await userService.create({
        fullName: fullName.trim(),
        email: email.trim(),
        password,
      });
      setCreatedName(created.fullName);
      setFullName("");
      setEmail("");
      setPassword("");
    } catch (cause) {
      setServerError(cause instanceof ApiError ? cause : null);
    } finally {
      setPending(false);
    }
  }

  const fe = serverError?.fieldErrors;
  return (
    <form className={styles.form} onSubmit={onSubmit} noValidate>
      {createdName ? (
        <p role="status" className={styles.success}>
          User {createdName} was created and can now sign in and receive tasks.
        </p>
      ) : null}
      {serverError ? (
        <div className={styles.banner}>
          <ErrorMessage
            message={
              serverError.status === 403
                ? "You do not have permission to add users."
                : serverError.message
            }
          />
        </div>
      ) : null}
      <FormField
        id="fullName"
        name="fullName"
        label="Full name"
        autoComplete="off"
        value={fullName}
        onChange={(e) => setFullName(e.target.value)}
        error={clientErrors.fullName ?? fieldError(fe, "fullName")}
      />
      <FormField
        id="email"
        name="email"
        label="Email"
        type="email"
        autoComplete="off"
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
        {pending ? "Creating…" : "Create user"}
      </button>
    </form>
  );
}
