import type { Metadata } from "next";
import { PageHeader } from "@/components/common/PageHeader";
import { RegisterForm } from "@/features/auth/components/RegisterForm";

export const metadata: Metadata = { title: "Create account" };

export default function RegisterPage() {
  return (
    <>
      <PageHeader title="Create account" />
      <RegisterForm />
    </>
  );
}
