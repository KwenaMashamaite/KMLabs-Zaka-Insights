import { createPortal } from "react-dom";
import { useCallback, useLayoutEffect, useState } from "react";
import type { CSSProperties, ReactNode } from "react";

type FloatingWidth = number | "anchor";
type FloatingAlign = "start" | "end";

interface FloatingPortalProps {
  readonly anchor: HTMLElement | null;
  readonly children: ReactNode;
  readonly className: string;
  readonly role?: string;
  readonly estimatedHeight?: number;
  readonly width?: FloatingWidth;
  readonly align?: FloatingAlign;
  readonly gap?: number;
}

/**
 * Renders a menu outside clipping ancestors and keeps it aligned with its
 * trigger while the page or an internal scroll area moves.
 */
export function FloatingPortal({
  anchor,
  children,
  className,
  role,
  estimatedHeight = 280,
  width = "anchor",
  align = "end",
  gap = 6,
}: FloatingPortalProps) {
  const [position, setPosition] = useState<CSSProperties>({
    visibility: "hidden",
  });

  const updatePosition = useCallback(() => {
    if (!anchor || typeof window === "undefined") {
      setPosition({ visibility: "hidden" });
      return;
    }

    const rect = anchor.getBoundingClientRect();
    const viewportPadding = 8;
    const availableWidth = Math.max(
      0,
      window.innerWidth - viewportPadding * 2,
    );
    const desiredWidth = width === "anchor" ? rect.width : width;
    const renderedWidth = Math.min(desiredWidth, availableWidth);
    const opensBelow =
      rect.bottom + gap + estimatedHeight <=
      window.innerHeight - viewportPadding;
    const top = opensBelow
      ? rect.bottom + gap
      : Math.max(viewportPadding, rect.top - gap - estimatedHeight);
    const preferredLeft = align === "start" ? rect.left : rect.right - renderedWidth;
    const left = Math.min(
      Math.max(viewportPadding, preferredLeft),
      Math.max(viewportPadding, window.innerWidth - renderedWidth - viewportPadding),
    );

    setPosition({
      position: "fixed",
      top,
      left,
      right: "auto",
      bottom: "auto",
      width: renderedWidth,
      maxWidth: `calc(100vw - ${viewportPadding * 2}px)`,
      zIndex: 1600,
      visibility: "visible",
    });
  }, [align, anchor, estimatedHeight, gap, width]);

  useLayoutEffect(() => {
    updatePosition();
    window.addEventListener("resize", updatePosition);
    window.addEventListener("scroll", updatePosition, true);
    return () => {
      window.removeEventListener("resize", updatePosition);
      window.removeEventListener("scroll", updatePosition, true);
    };
  }, [updatePosition]);

  if (!anchor || typeof document === "undefined") return null;

  return createPortal(
    <div
      className={className}
      style={position}
      data-floating-portal="true"
      role={role}
    >
      {children}
    </div>,
    document.body,
  );
}

/** Returns true when an event originated inside any viewport-level popover. */
export function isFloatingPortalTarget(target: EventTarget | null) {
  return target instanceof Element && Boolean(target.closest("[data-floating-portal]"));
}
