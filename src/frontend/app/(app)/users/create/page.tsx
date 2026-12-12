import type { Metadata } from "next";
import { PageHeader } from "@/components/common/PageHeader";
import { AddUserForm } from "@/features/users/components/AddUserForm";

export const metadata: Metadata = { title: "Add user" };

// Simple onboarding form only: no user list, edit or delete screens exist or are planned.
export default function CreateUserPage() {
  return (
    <>
      <PageHeader
        title="Add user"
        description="Create an additional user. New users get the standard User role."
      />
      <AddUserForm />
    </>
  );
}
