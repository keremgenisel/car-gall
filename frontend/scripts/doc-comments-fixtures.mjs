/**
 * `0034` D8 — `check:comments`'in fikstürleri: 22 sabotaj biçimi (temiz eşleriyle) ve yeşil kalması gereken
 * yanlış pozitifler. Kendi-testi (`check-doc-comments-self.mjs`) ve tek seferlik klasör sabotajı aynı listeyi
 * kullanır.
 */
const K = '**R4**/**D6**'
const T = '**R4** · **D6**'
const blok = (ic) => `/**\n * Bkz. ${ic}.\n */\nexport const a = 1\n`
const tek = (ic) => `/** ${ic} */\nexport const a = 1\n`

/** [no, açıklama, dosya, kusurlu, temiz] */
export const katalog = [
  ['1', 'blok içinde ayraç', 'src/a.ts', blok(K), blok(T)],
  ['2', 'açılış satırında tek satırlık JSDoc (FN1)', 'src/a.ts', tek(K), tek(T)],
  [
    '3',
    'düz /* */ (FN2)',
    'src/a.ts',
    '/* **a**/**b** */\nexport const a = 1\n',
    '/* **a** · **b** */\nexport const a = 1\n',
  ],
  [
    '4',
    'JSDoc içinde src/*/index.ts (FN3)',
    'src/a.ts',
    '/**\n * Bkz. src/*/index.ts\n */\nexport const a = 1\n',
    '/**\n * Bkz. src/<modül>/index.ts\n */\nexport const a = 1\n',
  ],
  [
    '5',
    'JSDoc içinde a*/b',
    'src/a.ts',
    '/**\n * a*/b\n */\nexport const a = 1\n',
    '/**\n * a*b\n */\nexport const a = 1\n',
  ],
  ['6', '.mjs dosyası (FN4)', 'scripts/a.mjs', blok(K), blok(T)],
  ['7', '.cjs dosyası', 'a.cjs', blok(K), blok(T)],
  ['8', '.js dosyası', 'src/a.js', blok(K), blok(T)],
  ['9', 'scripts/ altında', 'scripts/b.mjs', blok(K), blok(T)],
  ['10', 'vite.config.ts', 'vite.config.ts', blok(K), blok(T)],
  ['11', 'playwright.config.ts', 'playwright.config.ts', blok(K), blok(T)],
  [
    '12',
    ".tsx içinde JSX'ten önce",
    'src/A.tsx',
    `/**\n * ${K}\n */\nexport function A() {\n  return <p>a</p>\n}\n`,
    `/**\n * ${T}\n */\nexport function A() {\n  return <p>a</p>\n}\n`,
  ],
  ['13', 'CRLF', 'src/a.ts', blok(K).replaceAll('\n', '\r\n'), blok(T).replaceAll('\n', '\r\n')],
  [
    '14',
    'sekme girintili',
    'src/a.ts',
    `export function f() {\n\t/**\n\t * ${K}\n\t */\n\treturn 1\n}\n`,
    `export function f() {\n\t/**\n\t * ${T}\n\t */\n\treturn 1\n}\n`,
  ],
  [
    '15',
    '/*** ile açılan',
    'src/a.ts',
    `/***\n * ${K}\n */\nexport const a = 1\n`,
    `/***\n * ${T}\n */\nexport const a = 1\n`,
  ],
  [
    '16',
    'yorum içinde **/**',
    'src/a.ts',
    '/**\n * a **/** b\n */\nexport const a = 1\n',
    '/**\n * a ** /** b\n */\nexport const a = 1\n',
  ],
  [
    '17',
    'iç içe görünen /* /** */ sonrası metin',
    'src/a.ts',
    '/* /** */ kuyruk */\nexport const a = 1\n',
    '/* /** */\nexport const a = 1\n',
  ],
  [
    '18',
    'şablon dizesinden hemen sonra',
    'src/a.ts',
    `const s = \`a\${1}\`\n/** ${K} */\nexport const a = s\n`,
    `const s = \`a\${1}\`\n/** ${T} */\nexport const a = s\n`,
  ],
  [
    '19',
    "regex'ten hemen sonra",
    'src/a.ts',
    `const r = /a\\/b/\n/** ${K} */\nexport const a = r\n`,
    `const r = /a\\/b/\n/** ${T} */\nexport const a = r\n`,
  ],
  [
    '20',
    'son satırda kapanışsız',
    'src/a.ts',
    'export const a = 1\n/** son',
    'export const a = 1\n/** son */\n',
  ],
  ['21', 'e2e/ altında', 'e2e/a.spec.ts', blok(K), blok(T)],
  [
    '22',
    'satır sonunda erken kapanış, sonraki satır * ile',
    'src/a.ts',
    '/**\n * bkz. src/**/\n * devam\n */\nexport const a = 1\n',
    '/**\n * bkz. src/<modül>/\n */\nexport const a = 1\n',
  ],
]

/** Yeşil kalması gereken yanlış pozitif fikstürleri (AC-21, AC-40). */
export const yesiller = [
  [
    'FP1',
    "dizede '**/admin/**' sonrası '**/media/**' (PR #145)",
    'e2e/a.ts',
    "const a = '**/admin/**'\nconst b = '**/media/**'\nexport { a, b }\n",
  ],
  [
    'FP2',
    "' * metin **/' ile biten meşru yorum",
    'src/a.ts',
    '/**\n * metin **/\nexport const a = 1\n',
  ],
  [
    'YP1',
    'JSX yorumu {/* not */}',
    'src/A.tsx',
    'export const A = () => (\n  <div>\n    {/* not */}\n  </div>\n)\n',
  ],
  [
    'YP2',
    'JSX metninde kesme işareti',
    'src/A.tsx',
    "export const A = () => <p>Galeri'nin ilanı</p>\n/** sonraki yorum */\nexport const b = 1\n",
  ],
  ['YP3', 'regex içinde /\\*/', 'src/a.ts', 'export const r = /\\*/\n'],
  [
    'YP4',
    'şablon dizesinde `/** ${x} */`',
    'src/a.ts',
    'const x = 1\nexport const t = `/** ${x} */`\n',
  ],
  [
    'YP5',
    'satır içi yorum a /* not */ + b',
    'src/a.ts',
    'const a = 1\nconst b = 2\nexport const c = a /* not */ + b\n',
  ],
  [
    'YP6',
    "JSX metni '//' ile başlıyor",
    'src/A.tsx',
    'export const A = () => (\n  <p>\n    // metin, yorum değil\n  </p>\n)\n',
  ],
]
