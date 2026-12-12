import Link from "next/link";

interface StatCardProps {
  label: string;
  value: number;
  href?: string;
}

const base =
  "flex flex-col gap-1 rounded-lg border border-slate-200 bg-slate-50 p-4 text-slate-900 no-underline";

export function StatCard({ label, value, href }: StatCardProps) {
  const body = (
    <>
      <span className="text-3xl font-bold leading-none tracking-tight">{value}</span>
      <span className="text-sm text-slate-500">{label}</span>
    </>
  );
  return href ? (
    <Link
      href={href}
      className={`${base} transition hover:-translate-y-0.5 hover:border-blue-500 hover:bg-white hover:shadow-md`}
    >
      {body}
    </Link>
  ) : (
    <div className={base}>{body}</div>
  );
}
