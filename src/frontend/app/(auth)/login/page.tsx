import type { Metadata } from "next";
import Link from "next/link";
import { PageHeader } from "@/components/common/PageHeader";
import { EmptyState } from "@/components/common/EmptyState";

export const metadata: Metadata = { title: "Sign in" };

export default function LoginPage() {
  return (
    <>
      <PageHeader title="Sign in" />
      <EmptyState
        title="Sign-in coming soon"
        description="The login form is built in the authentication phase."
      >
        <Link href="/register">Create an account</Link>
      </EmptyState>
    </>
  );
}
