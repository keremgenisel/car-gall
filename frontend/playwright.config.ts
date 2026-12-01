import { defineConfig, devices } from '@playwright/test'

/**
 * Kanıt görüntüleri ve kritik akış testleri çalışan Host'a karşı koşar.
 * Host'u `scripts/dev-up.sh` ayağa kaldırır (Postgres + seed + frontend build).
 */
/**
 * `0030` D17 — ortak alan ayarını değiştiren e2e'ler. Tüm yığının paylaştığı ayarı değiştirirler; öbür
 * e2e'lerle paralel koşarlarsa onların gördüğü vitrini değiştirirler. Bu yüzden ayrı projede, öbür
 * projelerin HEPSİNDEN SONRA, tek işçiyle ve yalnız masaüstünde koşarlar. Her dosya `afterAll`'da ayarı
 * uçtan tohuma döndürür. `Architecture.Tests` (`AyarYalitimiKapisiTests`, AC-79, AC-83) bu yapıyı ve ayar
 * yazan her e2e dosyasının bu klasörde olduğunu denetler.
 *
 * Bedel: Playwright bağımlı projeyi, bağımlılıklardan biri düşerse koşturmaz; kırmızı bir koşuda bu
 * testler atlanmış görünür (koşu zaten kırmızıdır).
 */
const OrtakAyar = /ortak-ayar\/.*\.spec\.ts$/

export default defineConfig({
  testDir: './e2e',
  /**
   * Kurulum hesabının parolasını bir kez çalışır hâle getirir. Testler bunu kendi
   * başlarına yapsaydı her deneme bir başarısız giriş sayılır ve hesap kilitlenirdi
   * (0006 R6) — CI'da tam olarak bu oldu.
   */
  globalSetup: './e2e/global-setup.ts',
  fullyParallel: false,
  forbidOnly: !!process.env.CI,
  retries: 0,
  /**
   * `0034` D7 — kırmızı bir e2e nedenini gösteren kayıt bırakır: iz, ekran görüntüsü ve (CI'da) HTML rapor.
   * Yeşil test iz ve görüntü bırakmaz. CI bunları yüklemeden önce maskeler ve tarar (D12,
   * `scripts/e2e-yapit-maskele.mjs`); yerelde rapor üretilmez.
   */
  reporter: process.env.CI ? [['list'], ['html', { open: 'never' }]] : [['list']],
  use: {
    baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:5080',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [
    // Kanıt görüntüleri tek profilde üretilir; iki profil aynı dosyaları üzerine yazardı.
    {
      name: 'mobil',
      use: { ...devices['Pixel 7'] },
      testIgnore: [/evidence.*\.spec\.ts/, OrtakAyar],
    },
    { name: 'masaustu', use: { ...devices['Desktop Chrome'] }, testIgnore: OrtakAyar },
    {
      name: 'ortak-ayar',
      use: { ...devices['Desktop Chrome'] },
      testMatch: OrtakAyar,
      workers: 1,
      dependencies: ['mobil', 'masaustu'],
    },
  ],
})
