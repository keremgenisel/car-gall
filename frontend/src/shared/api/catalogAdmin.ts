import type { AppLocale } from '../lib/locale'
import { getJson, sendJson } from './client'
import type {
  BranchSummary,
  BulkListingOperation,
  BulkListingResult,
  CreateVehicleRequest,
  FieldFormState,
  FieldPublicVisibility,
  FieldSettingAdmin,
  ModelOption,
  PagedResult,
  ReferenceOption,
  UpdateVehicleRequest,
  VehicleAdminDetail,
  VehicleAdminField,
  VehicleAdminListItem,
  VehicleAdminSummary,
  ListingAction,
  ListingFeatureAction,
  SaleReversalOverview,
  SaleRevertTarget,
  VehicleMedia,
  VehicleSort,
} from './types'

/**
 * Panelin araç yüzeyi. Endpoint yolları YALNIZCA burada yazılır; bileşende URL dizesi
 * bulunmaz (docs/frontend.md § 2).
 *
 * Yönetim kökü oturum ister (0006 C18); referans okuma uçları istemez — referans veri
 * gizli değil ve vitrin de kasa tiplerini oradan okuyor.
 */
const ADMIN_VEHICLES = '/api/admin/vehicles'
const ADMIN_BRANCHES = '/api/admin/branches'
const ADMIN_VEHICLE_FIELDS = '/api/admin/vehicle-fields'
/** `0030` **D4** — yalnız Yönetici. Dize yalnız burada; vitrin girişinde geçmez (AC-64). */
const ADMIN_FIELD_SETTINGS = '/api/admin/catalog/field-settings'
const REFERENCE = '/api/reference'

/**
 * 0010b — liste artık sayfalı ve sıralı. Sayfa ve sıralama ADRESTEN geliyor; ikisi de
 * ekranın değil ziyaretçinin durumu ve paylaşılabilir olmalı.
 */
export function fetchVehicles(
  locale: AppLocale,
  page: number,
  sort: VehicleSort,
  signal?: AbortSignal,
  /**
   * 0012b **D19** — arşiv AÇIK bir filtreyle görünür. Varsayılan `false`: arşiv bu
   * projenin "silme"sidir ve varsayılan listede kalırsa liste sonsuz büyür, eylem de
   * hiçbir şey yapmamış görünür.
   */
  includeArchived = false,
  /** `0031` D16 — Pano'nun son araçlar kutusu (5). Verilmezse sunucunun varsayılanı. */
  pageSize?: number,
): Promise<PagedResult<VehicleAdminListItem>> {
  const size = pageSize === undefined ? '' : `&pageSize=${pageSize}`

  return getJson<PagedResult<VehicleAdminListItem>>(
    `${ADMIN_VEHICLES}?locale=${locale}&page=${page}&sort=${sort}&archived=${includeArchived}${size}`,
    locale,
    signal,
  )
}

/**
 * AC-23 — sayı TÜM araçlar üzerinden; bu yüzden sayfadan ayrı bir okuma.
 *
 * <p>0012b **D35** — arşiv bayrağı buraya da geliyor: sayaç listeyle **aynı evreni**
 * saymak zorunda. Bayraksız hâlinde personel arşiv modunda "3 araç" yazan bir özetin
 * altında beş satır görüyordu.</p>
 */
export function fetchVehicleSummary(
  locale: AppLocale,
  signal?: AbortSignal,
  includeArchived = false,
): Promise<VehicleAdminSummary> {
  return getJson<VehicleAdminSummary>(
    `${ADMIN_VEHICLES}/summary?archived=${includeArchived}`,
    locale,
    signal,
  )
}

export function fetchVehicle(
  vehicleId: string,
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<VehicleAdminDetail> {
  return getJson<VehicleAdminDetail>(
    `${ADMIN_VEHICLES}/${encodeURIComponent(vehicleId)}?locale=${locale}`,
    locale,
    signal,
  )
}

/**
 * 0012b — bir ilanın durum geçişi (rota kuralı `docs/conventions.md` § 2). Yanıt `204`: gövde yok ve istemci onu JSON diye
 * okumaya çalışmaz (`sendJson`'ın gövdesizlik kontrolü `0012a`'nın dış bulgusuyla geldi).
 *
 * <p>Reddin HTTP karşılığı SABİT (**D26**): `422` koşullar eksik, `409` ilan o durumda
 * değil, `404` araç yok. Panelin tepkisi üçünde de farklı ve `ApiError.status` onu
 * taşıyor.</p>
 */
export async function applyListingAction(
  vehicleId: string,
  action: ListingAction,
  locale: AppLocale,
): Promise<void> {
  await sendJson<null>(
    'POST',
    `${ADMIN_VEHICLES}/${encodeURIComponent(vehicleId)}/${action}`,
    undefined,
    locale,
  )
}

/**
 * 0023 — satışı geri alma penceresinin önizlemesi ve ilanın geri alma kayıtları. Uç yalnız
 * Yöneticiye açık; başka rol `403` alır ve ekran bu okumayı ona hiç yapmaz.
 */
export function fetchSaleReversals(
  vehicleId: string,
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<SaleReversalOverview> {
  return getJson<SaleReversalOverview>(
    `${ADMIN_VEHICLES}/${encodeURIComponent(vehicleId)}/sale-reversals`,
    locale,
    signal,
  )
}

/**
 * 0023 — satışı geri alır. İstek pencerenin GÖSTERDİĞİ hedefi taşır (**D16**): sunucu
 * farklı hesaplarsa `409` + `listing.sale_reversal.target_changed` döner ve güncel hedef
 * `targetStatus` parametresindedir. Yanıt `204`.
 */
export async function revertListingSale(
  vehicleId: string,
  reason: string,
  expectedStatus: SaleRevertTarget,
  locale: AppLocale,
): Promise<void> {
  await sendJson<null>(
    'POST',
    `${ADMIN_VEHICLES}/${encodeURIComponent(vehicleId)}/revert-sale`,
    { reason, expectedStatus },
    locale,
  )
}

/**
 * 0012c **R5** — bir ilanı öne çıkarır ya da öne çıkarmayı kaldırır.
 *
 * <p>Geçişlerden AYRI bir fonksiyon: öne çıkarma bir durum geçişi değil. Reddin kodu da
 * ayrı (`listing.cannot_feature.archived` → `409`, **D49**) ve panel onu kendi
 * anahtarından çeviriyor.</p>
 */
export async function applyListingFeature(
  vehicleId: string,
  featured: boolean,
  locale: AppLocale,
): Promise<void> {
  const action: ListingFeatureAction = featured ? 'feature' : 'unfeature'

  await sendJson<null>(
    'POST',
    `${ADMIN_VEHICLES}/${encodeURIComponent(vehicleId)}/${action}`,
    undefined,
    locale,
  )
}

/**
 * 0012c **R4** · **D6** — toplu eylem. Yanıt `200` ve gövdesi **araç başına sonuç
 * listesidir**; hepsi başarısız olsa bile.
 *
 * <p><b>Başarı HTTP kodundan okunamaz</b> ve bedel açıkça kabul edildi
 * (`docs/conventions.md` § 5): çağıran gövdeyi okumak zorunda. İstek düzeyi reddi
 * (boş seçim, sınır aşımı) `422` ile gelir ve `ApiError` olarak fırlar.</p>
 */
export async function applyBulkListingAction(
  operation: BulkListingOperation,
  vehicleIds: readonly string[],
  locale: AppLocale,
): Promise<BulkListingResult> {
  const sonuc = await sendJson<BulkListingResult>(
    'POST',
    `${ADMIN_VEHICLES}/bulk/${operation}`,
    { vehicleIds },
    locale,
  )

  // Gövdesiz bir `200` sözleşmeye aykırı; boş liste ile "yanıt yok"u ayırmak çağıranın
  // işi olmasın diye burada normalleştiriliyor.
  return sonuc ?? { results: [] }
}

/** 0012a/AC-24 — aracın sıralı medyası, `Media`'nın durumlarıyla birleştirilmiş hâlde. */
export function fetchVehicleMedia(
  vehicleId: string,
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<VehicleMedia> {
  return getJson<VehicleMedia>(
    `${ADMIN_VEHICLES}/${encodeURIComponent(vehicleId)}/media`,
    locale,
    signal,
  )
}

/**
 * 0012a **D12** — sıralı kimlik listesinin TAMAMINI yerine koyar: bağlama, sıralama ve
 * çıkarma tek istek. Kapak sıranın SONUCU (**D2**), ayrı bir eylem değil.
 *
 * Boş liste geçerli: "bütün fotoğrafları çıkar" demek ve varlıkları silmiyor (R3).
 */
export async function updateVehicleMedia(
  vehicleId: string,
  mediaAssetIds: readonly string[],
  locale: AppLocale,
): Promise<void> {
  await sendJson<null>(
    'PUT',
    `${ADMIN_VEHICLES}/${encodeURIComponent(vehicleId)}/media`,
    { mediaAssetIds },
    locale,
  )
}

/** R7 — formun basacağı AÇIK opsiyonel alanlar ve tipleri. */
export function fetchVehicleFields(
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<readonly VehicleAdminField[]> {
  return getJson<readonly VehicleAdminField[]>(ADMIN_VEHICLE_FIELDS, locale, signal)
}

export async function updateVehicle(
  vehicleId: string,
  request: UpdateVehicleRequest,
  locale: AppLocale,
): Promise<void> {
  await sendJson<null>('PUT', `${ADMIN_VEHICLES}/${encodeURIComponent(vehicleId)}`, request, locale)
}

export async function createVehicle(
  request: CreateVehicleRequest,
  locale: AppLocale,
): Promise<string | null> {
  const created = await sendJson<{ readonly vehicleId: string }>(
    'POST',
    ADMIN_VEHICLES,
    request,
    locale,
  )

  // Uç `201` ile gövde döner; gövdesiz bir yanıt da başarıdır ve ekran için fark etmez.
  return created === null ? null : created.vehicleId
}

/**
 * Şube listesi `Dealership`'in ucundan gelir. Yönetim kökü altında ve oturum ister;
 * referans uçlarının aksine panel verisidir.
 */
export function fetchBranches(
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<readonly BranchSummary[]> {
  return getJson<readonly BranchSummary[]>(`${ADMIN_BRANCHES}?locale=${locale}`, locale, signal)
}

/**
 * Altı referans kümesi. Model ve kasa tipi kendi biçimlerini taşıyor; dört terim türü
 * aynı şekle sahip olduğu için tek dönüştürücüden geçiyor — dört ayrı eşleme dört ayrı
 * yerde bakım demekti.
 */
export async function fetchReferenceOptions(
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<ReferenceOptions> {
  const [brands, models, bodyTypes, fuelTypes, transmissions, drivetrains, trimLevels] =
    await Promise.all([
      getJson<readonly { id: string; label: string }[]>(
        `${REFERENCE}/brands?locale=${locale}`,
        locale,
        signal,
      ),
      getJson<readonly { id: string; brandId: string; label: string }[]>(
        `${REFERENCE}/models?locale=${locale}`,
        locale,
        signal,
      ),
      getJson<readonly { slug: string; label: string }[]>(
        `${REFERENCE}/body-types?locale=${locale}`,
        locale,
        signal,
      ),
      terms('fuel-types', locale, signal),
      terms('transmission-types', locale, signal),
      terms('drivetrain-types', locale, signal),
      terms('trim-levels', locale, signal),
    ])

  return {
    brands: brands.map((brand) => ({ value: brand.id, label: brand.label })),
    models: models.map((model) => ({
      value: model.id,
      label: model.label,
      brandId: model.brandId,
    })),
    bodyTypes: bodyTypes.map((type) => ({ value: type.slug, label: type.label })),
    fuelTypes,
    transmissions,
    drivetrains,
    trimLevels,
  }
}

export type ReferenceSetName =
  'bodyTypes' | 'fuelTypes' | 'transmissions' | 'drivetrains' | 'trimLevels'

/**
 * `0021` R8 · D24 — araç formunun seçenekleri. Marka ve model oturumsuz referans uçlarından
 * gelir ve YALNIZ aktif kayıtları içerir (AC-14, AC-21, AC-22); model etiketi markasızdır
 * ("Corolla"), form onu markaya göre süzer.
 */
export type ReferenceOptions = Record<ReferenceSetName, readonly ReferenceOption[]> & {
  readonly brands: readonly ReferenceOption[]
  readonly models: readonly ModelOption[]
}

async function terms(
  segment: string,
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<readonly ReferenceOption[]> {
  const rows = await getJson<readonly { slug: string; label: string }[]>(
    `${REFERENCE}/${segment}?locale=${locale}`,
    locale,
    signal,
  )

  return rows.map((row) => ({ value: row.slug, label: row.label }))
}

/** `0030` **D4** — "Araç alanları" ekranının listesi: defterdeki opsiyonel alanlar, `fieldKey` sırasıyla. */
export async function fetchFieldSettings(
  locale: AppLocale,
  signal?: AbortSignal,
): Promise<readonly FieldSettingAdmin[]> {
  const body = await getJson<{ readonly fields: readonly FieldSettingAdmin[] }>(
    ADMIN_FIELD_SETTINGS,
    locale,
    signal,
  )
  return body.fields
}

/**
 * `0030` **D4**, **D7** — tek alanın iki ekseni, okunan sürümle. Yanıt satırın yeni hâlidir (yeni
 * `version` ile); `409` başka bir oturumun değişikliğidir.
 */
export async function saveFieldSetting(
  fieldKey: string,
  formState: FieldFormState,
  publicVisibility: FieldPublicVisibility,
  version: number,
  locale: AppLocale,
): Promise<FieldSettingAdmin> {
  const saved = await sendJson<FieldSettingAdmin>(
    'PUT',
    `${ADMIN_FIELD_SETTINGS}/${encodeURIComponent(fieldKey)}`,
    { formState, publicVisibility, version },
    locale,
  )
  if (saved === null) {
    throw new Error('field-settings: boş yanıt')
  }
  return saved
}
