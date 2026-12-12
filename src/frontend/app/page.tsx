import { redirect } from "next/navigation";

// Signed-out visitors are sent on to /login by the session gate once authentication is implemented.
export default function HomePage() {
  redirect("/dashboard");
}
