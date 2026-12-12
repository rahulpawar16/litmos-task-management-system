import type { Metadata } from "next";
import Link from "next/link";
import { PageHeader } from "@/components/common/PageHeader";
import { EmptyState } from "@/components/common/EmptyState";

export const metadata: Metadata = { title: "Create account" };

export default function RegisterPage() {
  return (
    <>
      <PageHeader title="Create account" />
      <EmptyState
        title="Registration coming soon"
        description="The registration form is built in the authentication phase."
      >
        <Link href="/login">Back to sign in</Link>
      </EmptyState>
    </>
  );
}
