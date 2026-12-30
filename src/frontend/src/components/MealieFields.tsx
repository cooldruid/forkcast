import { useEffect, useRef, useState } from 'react'
import type { MealieSettings } from '../api/MealieSettings'
import { testMealieConnection } from '../api/client'
import { toMessage } from '../errors/toMessage'
import type { ConnectionTest } from '../settings/ConnectionTest'
import { buildMealieUpdate } from '../settings/buildMealieUpdate'
import { reusesSavedToken } from '../settings/reusesSavedToken'

const DEFAULT_URL_HELP =
  '"localhost" means the Forkcast container, so use the computer\'s network address. With Mealie on the same Docker ' +
  'network, use its service name, such as http://mealie:9000. Leave empty to remove the connection.'

interface MealieFieldsProps {
  url: string
  token: string
  allowUntrustedCertificates: boolean
  saved: MealieSettings | null
  urlHelp?: string
  onUrlChange: (url: string) => void
  onTokenChange: (token: string) => void
  onAllowUntrustedCertificatesChange: (allow: boolean) => void
  onError: (error: unknown) => void
}

export function MealieFields({
  url,
  token,
  allowUntrustedCertificates,
  saved,
  urlHelp,
  onUrlChange,
  onTokenChange,
  onAllowUntrustedCertificatesChange,
  onError,
}: MealieFieldsProps) {
  const [result, setResult] = useState<ConnectionTest | null>(null)
  const request = useRef<AbortController | null>(null)
  const tokenSaved = reusesSavedToken(url, allowUntrustedCertificates, saved)

  useEffect(() => () => request.current?.abort(), [])

  function change<T>(onChange: (value: T) => void, value: T) {
    request.current?.abort()
    setResult(null)
    onChange(value)
  }

  async function test() {
    request.current?.abort()
    const controller = new AbortController()
    request.current = controller
    setResult({ status: 'testing' })

    try {
      const connection = buildMealieUpdate(url, token, allowUntrustedCertificates)
      if (!connection) {
        setResult(null)
        return
      }
      const { userName } = await testMealieConnection(connection, controller.signal)
      if (!controller.signal.aborted) {
        setResult({ status: 'connected', userName })
      }
    } catch (error) {
      if (!controller.signal.aborted) {
        setResult({ status: 'failed', message: toMessage(error) })
        onError(error)
      }
    }
  }

  return (
    <fieldset className="mealie">
      <legend>Mealie</legend>
      <label className="text-field">
        <span>URL</span>
        <input
          type="url"
          value={url}
          onChange={(event) => change(onUrlChange, event.target.value)}
          placeholder="http://192.168.1.10:9000"
          autoComplete="off"
        />
        <small>{urlHelp ?? DEFAULT_URL_HELP}</small>
      </label>
      <label className="checkbox-field">
        <input
          type="checkbox"
          checked={allowUntrustedCertificates}
          onChange={(event) => change(onAllowUntrustedCertificatesChange, event.target.checked)}
        />
        <span>Allow untrusted certificates</span>
        <small>Someone on your network could then pose as Mealie.</small>
      </label>
      <label className="text-field">
        <span>API token</span>
        <input
          type="password"
          value={token}
          onChange={(event) => change(onTokenChange, event.target.value)}
          placeholder={tokenSaved ? 'Saved' : undefined}
          autoComplete="new-password"
        />
        <small>Create one in Mealie under /user/profile/api-tokens.</small>
      </label>
      <div className="connection-test">
        <button
          type="button"
          className="secondary"
          disabled={!url.trim() || result?.status === 'testing'}
          onClick={() => void test()}
        >
          Test connection
        </button>
        <span role="status" className={result?.status}>
          {result?.status === 'testing' && 'Testing…'}
          {result?.status === 'connected' && `Connected as ${result.userName}`}
          {result?.status === 'failed' && result.message}
        </span>
      </div>
    </fieldset>
  )
}
