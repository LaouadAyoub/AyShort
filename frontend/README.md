# AyShort frontend

Run the existing development infrastructure and configure the backend connection
string as described in the repository README. From the repository root, start the API:

```powershell
dotnet run --project src/Adapters/In/WebApi/WebApi.csproj --launch-profile http
```

In a second terminal:

```powershell
cd frontend
npm ci
npm run dev
```

Open the URL Vite prints. The form sends `POST /api/links`; Vite's development
proxy forwards it to `http://localhost:5142/links`. Keep both servers running.
If the API port changes, update `server.proxy` in `vite.config.ts`.

### Statistics example

**Try an example** on `/stats` looks up the saved `ayshort-demo` code. If you
start with a fresh local database, create the example once while the API is running:

```powershell
$example = @{
    url = 'https://github.com/LaouadAyoub/AyShort#readme'
    alias = 'ayshort-demo'
} | ConvertTo-Json
Invoke-RestMethod -Uri 'http://localhost:5142/links' -Method Post `
    -ContentType 'application/json' -Body $example
```

`npm test` runs API-helper tests using Node's built-in test runner and TypeScript
stripping (verified with Node 22.14). These tests simulate HTTP and network responses;
run both servers to check the real browser-to-backend flow as well.

`npm run lint` checks code quality; `npm run build` checks TypeScript and builds
the production bundle. The Vite proxy only runs during development. A production
host must route `/api` requests to the backend with the prefix removed, or the
API URL strategy must be configured for that deployment.

## Original scaffold reference

### React + TypeScript + Vite

This template provides a minimal setup to get React working in Vite with HMR and some ESLint rules.

Currently, two official plugins are available:

- [@vitejs/plugin-react](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react) uses [Oxc](https://oxc.rs)
- [@vitejs/plugin-react-swc](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react-swc) uses [SWC](https://swc.rs/)

## React Compiler

The React Compiler is not enabled on this template because of its impact on dev & build performances. To add it, see [this documentation](https://react.dev/learn/react-compiler/installation).

## Expanding the ESLint configuration

If you are developing a production application, we recommend updating the configuration to enable type-aware lint rules:

```js
export default defineConfig([
  globalIgnores(['dist']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      // Other configs...

      // Remove tseslint.configs.recommended and replace with this
      tseslint.configs.recommendedTypeChecked,
      // Alternatively, use this for stricter rules
      tseslint.configs.strictTypeChecked,
      // Optionally, add this for stylistic rules
      tseslint.configs.stylisticTypeChecked,

      // Other configs...
    ],
    languageOptions: {
      parserOptions: {
        project: ['./tsconfig.node.json', './tsconfig.app.json'],
        tsconfigRootDir: import.meta.dirname,
      },
      // other options...
    },
  },
])

```

You can also install [eslint-plugin-react-x](https://npmx.dev/package/eslint-plugin-react-x) and [eslint-plugin-react-dom](https://npmx.dev/package/eslint-plugin-react-dom) for React-specific lint rules:

```js
// eslint.config.js
import reactX from 'eslint-plugin-react-x'
import reactDom from 'eslint-plugin-react-dom'

export default defineConfig([
  globalIgnores(['dist']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      // Other configs...
      // Enable lint rules for React
      reactX.configs['recommended-typescript'],
      // Enable lint rules for React DOM
      reactDom.configs.recommended,
    ],
    languageOptions: {
      parserOptions: {
        project: ['./tsconfig.node.json', './tsconfig.app.json'],
        tsconfigRootDir: import.meta.dirname,
      },
      // other options...
    },
  },
])

```
