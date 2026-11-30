import type { ComponentType } from 'react'
import type { AdminView } from '../../../shared/lib/route'
import { LeadsTile } from './LeadsTile'
import { DraftContentTile, RecentVehiclesTile, VehicleCountsTile } from './tiles'

/**
 * `0031` D4 — Pano bir kutu kayıt defteridir. Her kayıt: anahtar, verisinin ait olduğu ekran (D2'nin
 * ölçütü, `canAccess(role, view)`) ve kendi verisini çekip kendi dört durumunu basan bileşen.
 *
 * <p>Yeni bir kutu (ör. `0032`'nin talep kutusu) BİR KAYIT eklenerek gelir; Pano bileşeni ve öbür
 * kutular değişmez. `0032` D16: dördüncü ve son kayıt talep ve bülten kutusu.</p>
 */
export interface DashboardTileEntry {
  readonly key: string
  readonly view: AdminView
  readonly Component: ComponentType
}

export const DASHBOARD_TILES: readonly DashboardTileEntry[] = [
  { key: 'vehicle-counts', view: 'vehicles', Component: VehicleCountsTile },
  { key: 'recent-vehicles', view: 'vehicles', Component: RecentVehiclesTile },
  { key: 'draft-content', view: 'content', Component: DraftContentTile },
  { key: 'leads', view: 'leads', Component: LeadsTile },
]
