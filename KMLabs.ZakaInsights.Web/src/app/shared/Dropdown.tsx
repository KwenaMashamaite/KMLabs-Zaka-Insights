import KeyboardArrowDownRounded from "@mui/icons-material/KeyboardArrowDownRounded";
import { useEffect, useMemo, useRef, useState } from "react";

import { FloatingPortal, isFloatingPortalTarget } from "./FloatingPortal";

export interface DropdownOption {
  readonly value: string;
  readonly label: string;
  readonly disabled?: boolean;
}

interface DropdownBaseProps {
  readonly value: string;
  readonly options: readonly DropdownOption[];
  readonly onChange: (value: string) => void;
  readonly ariaLabel: string;
  readonly label?: string;
  readonly placeholder?: string;
  readonly emptyLabel?: string;
  readonly className?: string;
  readonly triggerClassName?: string;
  readonly menuClassName?: string;
  readonly optionClassName?: string;
  readonly width?: number | "anchor";
  readonly align?: "start" | "end";
}

interface SearchableDropdownProps extends DropdownBaseProps {
  readonly searchPlaceholder?: string;
}

interface MultiSelectDropdownProps {
  readonly value: readonly string[];
  readonly options: readonly DropdownOption[];
  readonly allLabel: string;
  readonly summary: string;
  readonly onChange: (value: string[]) => void;
  readonly ariaLabel: string;
  readonly label?: string;
  readonly className?: string;
  readonly triggerClassName?: string;
  readonly menuClassName?: string;
  readonly optionClassName?: string;
  readonly searchPlaceholder?: string;
  readonly width?: number | "anchor";
  readonly align?: "start" | "end";
}

function useDropdownState() {
  const [open, setOpen] = useState(false);
  const [anchor, setAnchor] = useState<HTMLButtonElement | null>(null);
  const rootRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const close = (event: MouseEvent) => {
      if (
        rootRef.current?.contains(event.target as Node) ||
        isFloatingPortalTarget(event.target)
      ) {
        return;
      }
      setOpen(false);
      setAnchor(null);
    };
    const escape = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        setOpen(false);
        setAnchor(null);
      }
    };
    document.addEventListener("mousedown", close);
    document.addEventListener("keydown", escape);
    return () => {
      document.removeEventListener("mousedown", close);
      document.removeEventListener("keydown", escape);
    };
  }, []);

  const toggle = (button: HTMLButtonElement) => {
    setOpen((current) => {
      const next = !current;
      setAnchor(next ? button : null);
      return next;
    });
  };

  const close = () => {
    setOpen(false);
    setAnchor(null);
  };

  return { anchor, close, open, rootRef, toggle };
}

function optionClassName(base: string | undefined, selected: boolean) {
  return `${base ?? "zi-dropdown-option"}${selected ? " selected" : ""}`;
}

/** A consistent single-value dropdown with a scrollable option list. */
export function Dropdown({
  value,
  options,
  onChange,
  ariaLabel,
  label,
  placeholder = "Select an option",
  emptyLabel = "No options available.",
  className,
  triggerClassName,
  menuClassName,
  optionClassName: optionClass,
  width = "anchor",
  align = "end",
}: DropdownBaseProps) {
  const { anchor, close, open, rootRef, toggle } = useDropdownState();
  const selected = options.find((option) => option.value === value);
  return (
    <div className={`zi-dropdown ${className ?? ""}`.trim()} ref={rootRef}>
      {label && <span className="zi-dropdown-label">{label}</span>}
      <button
        type="button"
        className={`zi-dropdown-trigger ${triggerClassName ?? ""}`.trim()}
        aria-label={ariaLabel}
        aria-haspopup="listbox"
        aria-expanded={open}
        onClick={(event) => toggle(event.currentTarget)}
      >
        <span>{selected?.label ?? placeholder}</span>
        <KeyboardArrowDownRounded fontSize="small" />
      </button>
      {open && anchor && (
        <FloatingPortal
          anchor={anchor}
          className={`zi-dropdown-floating ${menuClassName ?? ""}`.trim()}
          estimatedHeight={290}
          width={width}
          align={align}
          role="listbox"
        >
          <div className="zi-dropdown-menu-list">
            {options.map((option) => (
              <button
                key={option.value}
                type="button"
                role="option"
                aria-selected={option.value === value}
                disabled={option.disabled}
                className={optionClassName(optionClass, option.value === value)}
                onClick={() => {
                  if (option.disabled) return;
                  onChange(option.value);
                  close();
                }}
              >
                {option.label}
              </button>
            ))}
            {!options.length && (
              <p className="zi-dropdown-empty">{emptyLabel}</p>
            )}
          </div>
        </FloatingPortal>
      )}
    </div>
  );
}

/** A single-value dropdown with a searchable, scrollable option list. */
export function SearchableDropdown({
  value,
  options,
  onChange,
  ariaLabel,
  label,
  placeholder = "Select an option",
  searchPlaceholder = "Search",
  emptyLabel = "No options found.",
  className,
  triggerClassName,
  menuClassName,
  optionClassName: optionClass,
  width = "anchor",
  align = "end",
}: SearchableDropdownProps) {
  const { anchor, close, open, rootRef, toggle } = useDropdownState();
  const [query, setQuery] = useState("");
  const selected = options.find((option) => option.value === value);
  const visibleOptions = useMemo(
    () =>
      options.filter((option) =>
        option.label.toLowerCase().includes(query.toLowerCase()),
      ),
    [options, query],
  );
  useEffect(() => {
    if (!open) {
      setQuery("");
    }
  }, [open]);
  return (
    <div className={`zi-dropdown ${className ?? ""}`.trim()} ref={rootRef}>
      {label && <span className="zi-dropdown-label">{label}</span>}
      <button
        type="button"
        className={`zi-dropdown-trigger ${triggerClassName ?? ""}`.trim()}
        aria-label={ariaLabel}
        aria-haspopup="listbox"
        aria-expanded={open}
        onClick={(event) => {
          toggle(event.currentTarget);
          if (open) setQuery("");
        }}
      >
        <span>{selected?.label ?? placeholder}</span>
        <KeyboardArrowDownRounded fontSize="small" />
      </button>
      {open && anchor && (
        <FloatingPortal
          anchor={anchor}
          className={`zi-dropdown-floating zi-searchable-dropdown-floating ${menuClassName ?? ""}`.trim()}
          estimatedHeight={300}
          width={width}
          align={align}
          role="listbox"
        >
          <input
            className="zi-dropdown-search"
            value={query}
            placeholder={searchPlaceholder}
            aria-label={`${ariaLabel} search`}
            onChange={(event) => setQuery(event.target.value)}
          />
          <div className="zi-dropdown-menu-list">
            {visibleOptions.map((option) => (
              <button
                key={option.value}
                type="button"
                role="option"
                aria-selected={option.value === value}
                disabled={option.disabled}
                className={optionClassName(optionClass, option.value === value)}
                onClick={() => {
                  if (option.disabled) return;
                  onChange(option.value);
                  setQuery("");
                  close();
                }}
              >
                {option.label}
              </button>
            ))}
            {!visibleOptions.length && (
              <p className="zi-dropdown-empty">{emptyLabel}</p>
            )}
          </div>
        </FloatingPortal>
      )}
    </div>
  );
}

/** A checkbox dropdown for filters that allow selecting several values. */
export function MultiSelectDropdown({
  value,
  options,
  allLabel,
  summary,
  onChange,
  ariaLabel,
  label,
  className,
  triggerClassName,
  menuClassName,
  optionClassName: optionClass,
  searchPlaceholder,
  width = "anchor",
  align = "end",
}: MultiSelectDropdownProps) {
  const { anchor, open, rootRef, toggle } = useDropdownState();
  const [query, setQuery] = useState("");
  const allSelected =
    value.length === 0 ||
    (options.length > 0 && value.length === options.length);
  const visibleOptions = useMemo(
    () =>
      options.filter((option) =>
        option.label.toLowerCase().includes(query.toLowerCase()),
      ),
    [options, query],
  );

  useEffect(() => {
    if (!open) {
      setQuery("");
    }
  }, [open]);

  const select = (selected: string) => {
    if (selected === "") {
      onChange([]);
      return;
    }
    const next = value.includes(selected)
      ? value.filter((item) => item !== selected)
      : [...value, selected];
    onChange(next.length === options.length ? [] : next);
  };
  return (
    <div className={`zi-dropdown ${className ?? ""}`.trim()} ref={rootRef}>
      {label && <span className="zi-dropdown-label">{label}</span>}
      <button
        type="button"
        className={`zi-dropdown-trigger ${triggerClassName ?? ""}`.trim()}
        aria-label={ariaLabel}
        aria-haspopup="listbox"
        aria-expanded={open}
        onClick={(event) => toggle(event.currentTarget)}
      >
        <span>{summary}</span>
        <KeyboardArrowDownRounded fontSize="small" />
      </button>
      {open && anchor && (
        <FloatingPortal
          anchor={anchor}
          className={`zi-dropdown-floating zi-multi-select-dropdown-floating ${menuClassName ?? ""}`.trim()}
          estimatedHeight={290}
          width={width}
          align={align}
          role="listbox"
        >
          {searchPlaceholder && (
            <input
              className="zi-dropdown-search"
              value={query}
              placeholder={searchPlaceholder}
              aria-label={`${ariaLabel} search`}
              onChange={(event) => setQuery(event.target.value)}
            />
          )}
          <div className="zi-dropdown-menu-list">
            <button
              type="button"
              role="option"
              aria-selected={allSelected}
              className={optionClassName(optionClass, allSelected)}
              onClick={() => select("")}
            >
              <span
                className={`zi-dropdown-checkbox${allSelected ? " checked" : ""}`}
              >
                {allSelected ? "✓" : ""}
              </span>
              <span>{allLabel}</span>
            </button>
            {visibleOptions.map((option) => {
              const selected = value.includes(option.value) || allSelected;
              return (
                <button
                  key={option.value}
                  type="button"
                  role="option"
                  aria-selected={selected}
                  disabled={option.disabled}
                  className={optionClassName(optionClass, selected)}
                  onClick={() => select(option.value)}
                >
                  <span
                    className={`zi-dropdown-checkbox${selected ? " checked" : ""}`}
                  >
                    {selected ? "✓" : ""}
                  </span>
                  <span>{option.label}</span>
                </button>
              );
            })}
          </div>
        </FloatingPortal>
      )}
    </div>
  );
}
