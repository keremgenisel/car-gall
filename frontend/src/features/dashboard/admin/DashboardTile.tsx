import type { ReactNode } from 'react'
import { useLocale } from '../../../app/localeContext'
import { ErrorState, Skeleton } from '../../../shared/ui'
import type { TileState } from './useTileData'

/**
 * `0031` D18 — kutunun çerçevesi: başlık, kendi iskeleti, kendi hata hâli. `hidden` hâlinde
 * kutu hiç basılmaz (`403`, X4). Hata metni teknik ayrıntı taşımaz (C7, AC-62).
 */
export function DashboardTile<T>({
  testId,
  title,
  errorTitle,
  state,
  onRetry,
  children,
}: {
  readonly testId: string
  readonly title: string
  readonly errorTitle: string
  readonly state: TileState<T>
  readonly onRetry: () => void
  readonly children: (data: T) => ReactNode
}) {
  const { t } = useLocale()

  if (state.kind === 'hidden') {
    return null
  }

  return (
    <section
      className="dashboard__tile"
      data-testid={testId}
      data-state={state.kind}
      aria-busy={state.kind === 'loading'}
    >
      <h2 className="dashboard__tile-title">{title}</h2>
      {state.kind === 'loading' ? (
        <div data-testid={`${testId}-loading`}>
          <Skeleton shape="line" />
          <Skeleton shape="line" />
          <Skeleton shape="line" />
        </div>
      ) : null}
      {state.kind === 'error' ? (
        <ErrorState
          testId={`${testId}-error`}
          title={errorTitle}
          description={t('admin.dashboard.error.body')}
          retryLabel={t('admin.dashboard.retry')}
          onRetry={onRetry}
        />
      ) : null}
      {state.kind === 'ready' ? children(state.data) : null}
    </section>
  )
}
