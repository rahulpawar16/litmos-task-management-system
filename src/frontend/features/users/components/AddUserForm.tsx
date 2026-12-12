import { FormField } from "@/components/forms/FormField";
import styles from "./AddUserForm.module.css";

/**
 * Static scaffold of the additional-user onboarding form (Full Name, Email, Password).
 * Submission to POST /api/users, validation and server errors are wired in the users feature phase.
 */
export function AddUserForm() {
  return (
    <form className={styles.form} noValidate>
      <FormField id="fullName" name="fullName" label="Full name" autoComplete="off" required />
      <FormField id="email" name="email" label="Email" type="email" autoComplete="off" required />
      <FormField
        id="password"
        name="password"
        label="Password"
        type="password"
        autoComplete="new-password"
        hint="At least 8 characters with upper-case, lower-case and a digit."
        required
      />
      <button type="submit" className={styles.submit} disabled>
        Create user
      </button>
    </form>
  );
}
