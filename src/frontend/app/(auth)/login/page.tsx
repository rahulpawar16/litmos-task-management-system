import { Suspense } from "react";
import type { Metadata } from "next";
import { PageHeader } from "@/components/common/PageHeader";
import { LoginForm } from "@/features/auth/components/LoginForm";

export const metadata: Metadata = { title: "Sign in" };

export default function LoginPage() {
  return (
    <>
      <PageHeader title="Sign in" />
      <Suspense>
        <LoginForm />
      </Suspense>
    </>
  );
}
