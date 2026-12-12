"use client";

import { useEffect, useId, useRef, useState } from "react";

interface TaskActionsMenuProps {
  taskTitle: string;
  canEdit: boolean;
  canDelete: boolean;
  onEdit: () => void;
  onDelete: () => void;
}

/**
 * Three-dot row menu. The panel uses fixed positioning because the table wrapper scrolls
 * horizontally, which would otherwise clip an absolutely positioned dropdown.
 * Hiding actions is cosmetic; the API enforces permissions.
 */
export function TaskActionsMenu({
  taskTitle,
  canEdit,
  canDelete,
  onEdit,
  onDelete,
}: TaskActionsMenuProps) {
  const [position, setPosition] = useState<{ top: number; right: number } | null>(null);
  const buttonRef = useRef<HTMLButtonElement>(null);
  const menuRef = useRef<HTMLDivElement>(null);
  const menuId = useId();
  const open = position !== null;

  useEffect(() => {
    if (!open) return;
    const close = () => setPosition(null);
    function onPointerDown(e: PointerEvent) {
      const target = e.target as Node;
      if (!menuRef.current?.contains(target) && !buttonRef.current?.contains(target)) close();
    }
    function onKeyDown(e: KeyboardEvent) {
      if (e.key === "Escape") {
        close();
        buttonRef.current?.focus();
      }
    }
    document.addEventListener("pointerdown", onPointerDown);
    document.addEventListener("keydown", onKeyDown);
    window.addEventListener("resize", close);
    window.addEventListener("scroll", close, true);
    return () => {
      document.removeEventListener("pointerdown", onPointerDown);
      document.removeEventListener("keydown", onKeyDown);
      window.removeEventListener("resize", close);
      window.removeEventListener("scroll", close, true);
    };
  }, [open]);

  function toggle() {
    if (open) return setPosition(null);
    const rect = buttonRef.current?.getBoundingClientRect();
    if (rect) setPosition({ top: rect.bottom + 4, right: window.innerWidth - rect.right });
  }

  const itemClass =
    "flex w-full items-center gap-2 px-3 py-2 text-left text-sm hover:bg-slate-100 focus-visible:bg-slate-100";

  return (
    <>
      <button
        ref={buttonRef}
        type="button"
        aria-label={`Actions for ${taskTitle}`}
        aria-haspopup="menu"
        aria-expanded={open}
        aria-controls={open ? menuId : undefined}
        onClick={toggle}
        className="inline-flex h-9 w-9 items-center justify-center rounded-full text-slate-500 hover:bg-slate-100 hover:text-slate-900"
      >
        <svg viewBox="0 0 24 24" className="h-5 w-5" fill="currentColor" aria-hidden="true">
          <circle cx="12" cy="5" r="1.75" />
          <circle cx="12" cy="12" r="1.75" />
          <circle cx="12" cy="19" r="1.75" />
        </svg>
      </button>
      {open && (
        <div
          ref={menuRef}
          id={menuId}
          role="menu"
          style={{ top: position.top, right: position.right }}
          className="fixed z-30 w-40 overflow-hidden rounded-lg border border-slate-200 bg-white py-1 shadow-lg ring-1 ring-black/5"
        >
          {canEdit ? (
            <button
              type="button"
              role="menuitem"
              className={`${itemClass} text-slate-700`}
              onClick={() => {
                setPosition(null);
                onEdit();
              }}
            >
              Edit
            </button>
          ) : null}
          {canDelete ? (
            <button
              type="button"
              role="menuitem"
              className={`${itemClass} text-red-700 hover:bg-red-50`}
              onClick={() => {
                setPosition(null);
                onDelete();
              }}
            >
              Delete
            </button>
          ) : null}
          {!canEdit && !canDelete ? (
            <p className="px-3 py-2 text-sm text-slate-500">No actions available</p>
          ) : null}
        </div>
      )}
    </>
  );
}
