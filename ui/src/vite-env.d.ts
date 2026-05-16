/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Se true, o Lab Mode (diagnóstico de controladoras SEC) é habilitado na navegação admin. */
  readonly VITE_ENABLE_LAB_MODE: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
