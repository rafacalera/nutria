import "@fontsource-variable/bricolage-grotesque";
import "@fontsource-variable/instrument-sans";
import "./index.css";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { createApp } from "./App";

createRoot(document.getElementById("root")!).render(<StrictMode>{createApp()}</StrictMode>);
