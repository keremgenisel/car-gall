import { useEffect, useId, useState } from 'react'
import { useLocale } from '../../../app/localeContext'
import { ApiError } from '../../../shared/api/client'
import { fetchFieldSettings, saveFieldSetting } from '../../../shared/api/catalogAdmin'
import type {
  FieldFormState,
  FieldPublicVisibility,
  FieldSettingAdmin,
} from '../../../shared/api/types'
import { Button, EmptyState, ErrorState, Skeleton } from '../../../shared/ui'
import { leaveIfSessionLost } from '../../../shared/lib/adminSession'
import './fieldSettings.css'

type Load =
  | { readonly kind: 'loading' }
  | { readonly kind: 'error' }
  | { readonly kind: 'ready'; readonly fields: readonly FieldSettingAdmin[] }

const FORM_STATES: readonly FieldFormState[] = ['closed', 'optional', 'required']
const VISIBILITIES: readonly FieldPublicVisibility[] = ['hidden', 'visible']

/** `0030` **D11** — çevirisi olan hata kodları; bilinmeyen kod genel metne düşer (AC-59). */
const KNOWN_ERRORS = new Set([
  'field_setting.public_unsupported',
  'field_setting.invalid_form_state',
  'field_setting.invalid_visibility',
  'request.invalid_body',
])

/**
 * `0030` **R1**, **D11** — "Araç alanları". Yalnız Yönetici açar (D5; menü ve "erişim yok" ekranı
 * `AdminApp`'te). Alan başına bir kart; iki eksen ayrı `fieldset`'lerde ve kart başına kayıt, çünkü uç
 * satır başınadır (D4): bir kartın çakışması öbürünü düşürmez.
 */
export function FieldSettingsPage() {
  const { locale, t } = useLocale()
  const [load, setLoad] = useState<Load>({ kind: 'loading' })
  const [reload, setReload] = useState(0)

  useEffect(() => {
    const controller = new AbortController()

    fetchFieldSettings(locale, controller.signal)
      .then((fields) => setLoad({ kind: 'ready', fields }))
      .catch((cause: unknown) => {
        if (leaveIfSessionLost(cause)) {
          return
        }

        if (!(cause instanceof DOMException && cause.name === 'AbortError')) {
          setLoad({ kind: 'error' })
        }
      })

    return () => controller.abort()
  }, [locale, reload])

  const again = () => {
    setLoad({ kind: 'loading' })
    setReload((value) => value + 1)
  }

  return (
    <div className="admin-page admin-page--narrow">
      <h1 className="admin-page__title">{t('fieldSettings.title')}</h1>

      {load.kind === 'loading' ? (
        <div className="field-settings__list" data-testid="field-settings-loading" role="status">
          {[0, 1].map((card) => (
            <div className="field-settings__card" key={card} data-testid="field-settings-skeleton">
              <Skeleton shape="line" />
              <Skeleton shape="line" />
              <Skeleton shape="line" />
            </div>
          ))}
        </div>
      ) : null}

      {load.kind === 'error' ? (
        <ErrorState
          testId="field-settings-error"
          title={t('fieldSettings.load.error.title')}
          description={t('fieldSettings.load.error.body')}
          retryLabel={t('fieldSettings.load.error.retry')}
          onRetry={again}
        />
      ) : null}

      {load.kind === 'ready' && load.fields.length === 0 ? (
        <EmptyState
          title={t('fieldSettings.empty.title')}
          description={t('fieldSettings.empty.body')}
          testId="field-settings-empty"
        />
      ) : null}

      {load.kind === 'ready' && load.fields.length > 0 ? (
        <div className="field-settings__list">
          {load.fields.map((field) => (
            // "Yeniden yükle" listeyi yeniden okur; kartlar yeni sunucu değeriyle yeniden kurulur (AC-58).
            <FieldSettingCard key={`${field.fieldKey}:${reload}`} field={field} onReload={again} />
          ))}
        </div>
      ) : null}
    </div>
  )
}

type Status =
  | { readonly kind: 'idle' }
  | { readonly kind: 'saving' }
  | { readonly kind: 'saved' }
  | { readonly kind: 'conflict' }
  | { readonly kind: 'failed'; readonly code: string }

function FieldSettingCard({
  field,
  onReload,
}: {
  readonly field: FieldSettingAdmin
  readonly onReload: () => void
}) {
  const { locale, t } = useLocale()
  const id = useId()
  // Kartın bildiği sunucu hâli: başarılı kayıttan sonra yanıttaki satır (yeni `version`, AC-57).
  const [saved, setSaved] = useState<FieldSettingAdmin>(field)
  const [formState, setFormState] = useState<FieldFormState>(field.formState)
  const [visibility, setVisibility] = useState<FieldPublicVisibility>(field.publicVisibility)
  const [status, setStatus] = useState<Status>({ kind: 'idle' })

  const dirty = formState !== saved.formState || visibility !== saved.publicVisibility
  // D3 / D11 — kanalsız alanda ve Kapalı iken görünürlük devre dışı; seçili değer KORUNUR (AC-53).
  const visibilityNote = !saved.canBePublic
    ? t('fieldSettings.visibility.unsupported')
    : formState === 'closed'
      ? t('fieldSettings.visibility.closed')
      : null
  const noteId = `${id}-visibility-note`

  const save = async () => {
    setStatus({ kind: 'saving' })
    try {
      const next = await saveFieldSetting(
        saved.fieldKey,
        formState,
        visibility,
        saved.version,
        locale,
      )
      setSaved(next)
      setFormState(next.formState)
      setVisibility(next.publicVisibility)
      setStatus({ kind: 'saved' })
    } catch (cause: unknown) {
      if (leaveIfSessionLost(cause)) {
        return
      }

      if (cause instanceof ApiError && cause.status === 409) {
        setStatus({ kind: 'conflict' })
      } else {
        setStatus({
          kind: 'failed',
          code:
            cause instanceof ApiError && KNOWN_ERRORS.has(cause.errorCode)
              ? cause.errorCode
              : 'generic',
        })
      }
    }
  }

  return (
    <section
      className="field-settings__card"
      aria-labelledby={`${id}-title`}
      data-testid={`field-setting-${saved.fieldKey}`}
    >
      <h2 className="field-settings__name" id={`${id}-title`}>
        {t(`vehicle.field.${saved.fieldKey}`)}
      </h2>

      <fieldset className="field-settings__group" data-testid="field-setting-form-state">
        <legend className="field-settings__legend">{t('fieldSettings.formState.legend')}</legend>
        {FORM_STATES.map((value) => (
          <label className="field-settings__option" key={value}>
            <input
              type="radio"
              name={`${id}-form`}
              value={value}
              checked={formState === value}
              onChange={() => {
                setFormState(value)
                setStatus({ kind: 'idle' })
              }}
            />
            <span>{t(`fieldSettings.formState.${value}`)}</span>
          </label>
        ))}
      </fieldset>

      <fieldset
        className="field-settings__group"
        data-testid="field-setting-visibility"
        disabled={visibilityNote !== null}
        aria-describedby={visibilityNote === null ? undefined : noteId}
      >
        <legend className="field-settings__legend">{t('fieldSettings.visibility.legend')}</legend>
        {VISIBILITIES.map((value) => (
          <label className="field-settings__option" key={value}>
            <input
              type="radio"
              name={`${id}-visibility`}
              value={value}
              checked={visibility === value}
              onChange={() => {
                setVisibility(value)
                setStatus({ kind: 'idle' })
              }}
            />
            <span>{t(`fieldSettings.visibility.${value}`)}</span>
          </label>
        ))}
        {visibilityNote === null ? null : (
          <p className="admin-form__hint" id={noteId} data-testid="field-setting-visibility-note">
            {visibilityNote}
          </p>
        )}
      </fieldset>

      <p className="field-settings__info" data-testid="field-setting-count">
        {t('fieldSettings.count', { count: saved.vehiclesWithValue })}
      </p>
      {formState === 'required' ? (
        <p className="field-settings__info" data-testid="field-setting-required-note">
          {t('fieldSettings.requiredNote')}
        </p>
      ) : null}

      <div className="field-settings__actions">
        <Button
          data-testid="field-setting-save"
          disabled={!dirty}
          loading={status.kind === 'saving'}
          onClick={() => void save()}
        >
          {t('fieldSettings.save')}
        </Button>
      </div>

      {/* Canlı bölge kartın içinde: bir kartın sonucu öbür kartta görünmez (AC-60). */}
      <div aria-live="polite" data-testid="field-setting-live">
        {status.kind === 'saved' ? (
          <p className="admin-form__notice-body" data-testid="field-setting-saved">
            {t('fieldSettings.saved')}
          </p>
        ) : null}
      </div>

      {status.kind === 'conflict' ? (
        <div className="admin-form__error" role="alert" data-testid="field-setting-conflict">
          <p className="admin-form__error-body">{t('fieldSettings.conflict')}</p>
          <div className="admin-form__banner-action">
            <Button variant="secondary" data-testid="field-setting-reload" onClick={onReload}>
              {t('fieldSettings.reload')}
            </Button>
          </div>
        </div>
      ) : null}

      {status.kind === 'failed' ? (
        <div className="admin-form__error" role="alert" data-testid="field-setting-error">
          <p className="admin-form__error-body">{t(`fieldSettings.error.${status.code}`)}</p>
        </div>
      ) : null}
    </section>
  )
}
