declare module "@mui/icons-material/*" {
  import type SvgIcon from "@mui/material/SvgIcon";

  type SvgIconComponent = typeof SvgIcon;
  const Icon: SvgIconComponent;
  export default Icon;
}
