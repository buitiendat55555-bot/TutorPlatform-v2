import js from '@eslint/js'
import prettier from 'eslint-config-prettier'
import reactHooks from 'eslint-plugin-react-hooks'
import { reactRefresh } from 'eslint-plugin-react-refresh'
import { defineConfig, globalIgnores } from 'eslint/config'
import globals from 'globals'
import tseslint from 'typescript-eslint'

// Ký tự có dấu tiếng Việt (Latin-1 Supplement → Latin Extended Additional).
const VIETNAMESE = '/[À-ỹ]/u'

export default defineConfig([
  globalIgnores(['dist', 'coverage', 'src/api/generated', 'playwright-report', 'test-results']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      js.configs.recommended,
      tseslint.configs.recommended,
      reactHooks.configs.flat.recommended,
      reactRefresh.configs.vite(),
    ],
    languageOptions: {
      ecmaVersion: 2023,
      globals: globals.browser,
    },
    rules: {
      // W13: cấm render HTML thô — mọi nội dung người dùng hiển thị dạng text React.
      'no-restricted-syntax': [
        'error',
        {
          selector: "JSXAttribute[name.name='dangerouslySetInnerHTML']",
          message: 'Cấm dangerouslySetInnerHTML (W13 — chống XSS). Render dạng text React.',
        },
      ],
    },
  },
  {
    // W6: chuỗi hiển thị nằm trong src/lib/i18n, không hard-code trong component.
    files: ['src/**/*.tsx'],
    ignores: ['src/**/*.test.tsx', 'src/test/**'],
    rules: {
      'no-restricted-syntax': [
        'error',
        {
          selector: "JSXAttribute[name.name='dangerouslySetInnerHTML']",
          message: 'Cấm dangerouslySetInnerHTML (W13 — chống XSS). Render dạng text React.',
        },
        {
          selector: `JSXText[value=${VIETNAMESE}]`,
          message: 'Chuỗi tiếng Việt phải nằm trong src/lib/i18n (W6).',
        },
        {
          selector: `JSXAttribute > Literal[value=${VIETNAMESE}]`,
          message: 'Chuỗi tiếng Việt phải nằm trong src/lib/i18n (W6).',
        },
      ],
    },
  },
  prettier,
])
