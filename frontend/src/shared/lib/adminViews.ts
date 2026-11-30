/**
 * `0032` **D26** — panel görünümlerinin TEK listesi ve erişim kümeleri. Her görünüm dört kümeden TAM BİRİNDEDİR;
 * `adminViews.test.ts` bunu ölçer. `canAccess` kümede olmayan görünüme kapalıdır: yeni ekranı unutmak "herkese
 * açık" değil "kimseye açık değil" olur ve ilk testte görünür (Tuzak 4).
 *
 * <p><b>Yalnız panel parçasında</b> (D20): `route.ts` `AdminView`'ı buradan YALNIZ TİP olarak alır; dizi vitrinin
 * ilk paketine girmez.</p>
 */
export const ADMIN_VIEWS = [
  /** `0031` D1 — Pano: panelin kökü (`/admin`), her rol için aynı ekran. */
  'dashboard',
  'staff',
  'password',
  'vehicles',
  'vehicle-new',
  /** `0010b` — `/admin/vehicles/{id}`. */
  'vehicle-edit',
  /** `0012a` D17 — aracın medya yüzeyi: `/admin/vehicles/{id}/media`. */
  'vehicle-media',
  /** `0013` D44 — personelin kendi ikinci adım ekranı: `/admin/two-factor`. */
  'two-factor',
  /** `0017` R24 — "İçerik" bölümü (`/admin/content`). */
  'content',
  /** `0017` — bir içerik sayfasının düzenlemesi (`/admin/content/{id}`). */
  'content-edit',
  /** `0022` D9 — ana sayfa metinleri (`/admin/content/home`). */
  'content-home',
  /** `0020` R1 — galeri profili (`/admin/gallery`). */
  'gallery',
  /** `0020` R8 — şubeler listesi (`/admin/branches`). */
  'branches',
  /** `0020` R9 — yeni şube (`/admin/branches/new`). */
  'branch-new',
  /** `0020` R10–R12 — bir şubenin düzenlemesi (`/admin/branches/{id}`). */
  'branch-edit',
  /** `0021` R5 — markalar ve modeller (`/admin/brands`). */
  'brands',
  /** `0021` — bir markanın ekranı (`/admin/brands/{id}`). */
  'brand-edit',
  /** `0030` R1 — araç alanları (`/admin/field-settings`). */
  'field-settings',
  /** `0032` D13 — talep listesi (`/admin/leads`). */
  'leads',
  /** `0032` D13 — talep detayı (`/admin/leads/{id}`). */
  'lead-detail',
] as const

export type AdminView = (typeof ADMIN_VIEWS)[number]

/** `0032` D26 — her rol (tanınmayan rol dâhil). */
export const AUTHENTICATED_VIEWS: ReadonlySet<AdminView> = new Set<AdminView>([
  'dashboard',
  'password',
  'vehicles',
  'vehicle-new',
  'vehicle-edit',
  'vehicle-media',
  'two-factor',
])

/** `0008` AC-4, `0020` D2, `0021` D4, `0030` D5 — yalnız Yönetici. */
export const MANAGER_VIEWS: ReadonlySet<AdminView> = new Set<AdminView>([
  'staff',
  'gallery',
  'branches',
  'branch-new',
  'branch-edit',
  'brands',
  'brand-edit',
  'field-settings',
])

/** `0017` D24/D25, `0022` D9 — İçerik bölümü: Yönetici ve İçerik Editörü. */
export const CONTENT_VIEWS: ReadonlySet<AdminView> = new Set<AdminView>([
  'content',
  'content-edit',
  'content-home',
])

/** `0032` D2 — talepler: Yönetici ve Satış Danışmanı (SS1). */
export const LEADS_VIEWS: ReadonlySet<AdminView> = new Set<AdminView>(['leads', 'lead-detail'])
