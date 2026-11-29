import { useLocale } from '../../../app/localeContext'
import { canAccess } from '../../../shared/lib/adminAccess'
import { EmptyState } from '../../../shared/ui'
import { DASHBOARD_TILES, type DashboardTileEntry } from './registry'
import './dashboard.css'

/**
 * `0031` R1/R2 — panelin kökü. Kutuları BİLMEZ: kayıt defterini okur (D4) ve her kutuyu yalnız,
 * verisinin geldiği ekran o role açıksa basar (D2). Görünmeyen kutunun isteği gitmez, çünkü
 * bileşeni hiç bağlanmaz.
 *
 * <p>Başlık kutuları beklemeden basılır; her kutu kendi yanıtı gelince hazır olur (D18).</p>
 */
export function DashboardPage({
  role,
  tiles = DASHBOARD_TILES,
}: {
  readonly role: string
  /** AC-60/AC-61 — test kendi kayıt defterini verebilir. */
  readonly tiles?: readonly DashboardTileEntry[]
}) {
  const { t } = useLocale()
  const visible = tiles.filter((tile) => canAccess(role, tile.view))

  return (
    <div className="admin-page" data-testid="dashboard">
      <h1 className="admin-page__title">{t('admin.dashboard.title')}</h1>
      {visible.length === 0 ? (
        <EmptyState
          title={t('admin.dashboard.empty.title')}
          description={t('admin.dashboard.empty.body')}
          testId="dashboard-empty"
        />
      ) : (
        <div className="dashboard__grid">
          {visible.map(({ key, Component }) => (
            <Component key={key} />
          ))}
        </div>
      )}
    </div>
  )
}
