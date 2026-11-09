import { CircularProgress } from "@mui/material";

export function LoadingView({
  label = "Loading your financial workspace…",
}: {
  readonly label?: string;
}) {
  return (
    <div className="loading-view" role="status">
      <CircularProgress size={28} />
      <span>{label}</span>
    </div>
  );
}
