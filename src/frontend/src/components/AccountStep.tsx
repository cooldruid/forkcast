import { useRef, useState } from 'react'
import { flushSync } from 'react-dom'
import { createAccount } from '../api/client'
import { AccountExistsError } from '../errors/AccountExistsError'
import { CredentialFields } from './CredentialFields'
import { EntryForm } from './EntryForm'

interface AccountStepProps {
  onCreated: () => void
  onAccountExists: () => void
  onError: (error: unknown) => void
}

export function AccountStep({ onCreated, onAccountExists, onError }: AccountStepProps) {
  const [userName, setUserName] = useState('')
  const [password, setPassword] = useState('')
  const [sending, setSending] = useState(false)
  const passwordInput = useRef<HTMLInputElement>(null)

  async function send() {
    setSending(true)
    try {
      await createAccount({ userName, password }, new AbortController().signal)
      onCreated()
    } catch (error) {
      flushSync(() => setSending(false))
      passwordInput.current?.focus()
      onError(error)
      if (error instanceof AccountExistsError) {
        onAccountExists()
      }
    }
  }

  return (
    <EntryForm
      step={1}
      title="Create your account"
      intro="Everyone at home shares this one account."
      disabled={sending}
      onSubmit={() => void send()}
      actions={
        <button type="submit" className="primary big" disabled={sending}>
          Create account
        </button>
      }
    >
      <CredentialFields
        userName={userName}
        password={password}
        passwordAutoComplete="new-password"
        passwordHelp="At least 8 characters. It can only be reset on the server, so keep it somewhere safe."
        passwordRef={passwordInput}
        onUserNameChange={setUserName}
        onPasswordChange={setPassword}
      />
    </EntryForm>
  )
}
