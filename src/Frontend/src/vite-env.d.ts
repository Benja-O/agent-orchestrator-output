/**
 * Ambient typing for `import.meta.env`, declared locally instead of via a
 * `/// <reference types="vite/client" />` because that package's own typings are not
 * guaranteed to be present in this workspace's `node_modules`. Only the one variable this
 * app actually reads is declared — see `api.ts`.
 */
interface ImportMetaEnv {
  readonly VITE_API_URL?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
