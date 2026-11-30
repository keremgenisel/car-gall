import { describe, expect, it } from 'vitest'
import { canAccess } from './adminAccess'
import {
  ADMIN_VIEWS,
  AUTHENTICATED_VIEWS,
  CONTENT_VIEWS,
  LEADS_VIEWS,
  MANAGER_VIEWS,
  type AdminView,
} from './adminViews'

const ROLLER = ['manager', 'sales_advisor', 'content_editor', 'auditor'] as const
const KUMELER = { AUTHENTICATED_VIEWS, MANAGER_VIEWS, CONTENT_VIEWS, LEADS_VIEWS } as const

/** Her görünümün içinde bulunduğu küme adları. */
function kumeleri(
  view: AdminView,
  kumeler: Record<string, ReadonlySet<AdminView>> = KUMELER,
): string[] {
  return Object.entries(kumeler)
    .filter(([, kume]) => kume.has(view))
    .map(([ad]) => ad)
}

describe('0032 D26 — canAccess kapalı başlar; her görünüm tam bir kümededir', () => {
  it('0032/AC-111: ADMIN_VIEWS’in her değeri dört kümeden TAM BİRİNDE', () => {
    expect(ADMIN_VIEWS.length).toBeGreaterThanOrEqual(20)
    for (const view of ADMIN_VIEWS) {
      expect(kumeleri(view), view).toHaveLength(1)
    }
  })

  it('0032/AC-111 (pozitif kontrol): kümesi olmayan ya da iki kümede olan görünüm ölçüde kırmızı verir', () => {
    const yeni = 'leads-export' as AdminView
    expect(kumeleri(yeni)).toHaveLength(0)

    const ikiKumede = { ...KUMELER, EK: new Set<AdminView>(['leads']) }
    expect(kumeleri('leads', ikiKumede)).toHaveLength(2)
  })

  it('0032/AC-110: hiçbir kümede olmayan görünüm her rolde false', () => {
    for (const rol of ROLLER) {
      expect(canAccess(rol, 'leads-export' as AdminView), rol).toBe(false)
      expect(canAccess(rol, 'bilinmeyen' as AdminView), rol).toBe(false)
    }
  })

  it('0032/AC-112: yedi her-rol görünümü dört rolde de true', () => {
    const yedi: readonly AdminView[] = [
      'dashboard',
      'password',
      'vehicles',
      'vehicle-new',
      'vehicle-edit',
      'vehicle-media',
      'two-factor',
    ]
    expect([...AUTHENTICATED_VIEWS].sort()).toEqual([...yedi].sort())
    for (const view of yedi) {
      for (const rol of ROLLER) {
        expect(canAccess(rol, view), `${rol} · ${view}`).toBe(true)
      }
    }
  })

  it('0032 D2: talepler yalnız Yönetici ve Satış Danışmanına açık; İçerik Editörü ve tanınmayan rol kapalı', () => {
    for (const view of LEADS_VIEWS) {
      expect(canAccess('manager', view)).toBe(true)
      expect(canAccess('sales_advisor', view)).toBe(true)
      expect(canAccess('content_editor', view)).toBe(false)
      expect(canAccess('auditor', view)).toBe(false)
    }
  })
})
