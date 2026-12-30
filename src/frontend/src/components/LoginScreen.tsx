import { useRef, useState } from 'react'
import { flushSync } from 'react-dom'
import type { SessionResponse } from '../api/SessionResponse'
import { logIn } from '../api/client'
import { AppHeader } from './AppHeader'
import { CredentialFields } from './CredentialFields'
import { EntryForm } from './EntryForm'

interface LoginScreenProps {
  onLoggedIn: (session: SessionResponse) => void
  onError: (error: unknown) => void
}

export function LoginScreen({ onLoggedIn, onError }: LoginScreenProps) {
  const [userName, setUserName] = useState('')
  const [password, setPassword] = useState('')
  const [sending, setSending] = useState(false)
  const passwordInput = useRef<HTMLInputElement>(null)

  async function send() {
    setSending(true)
    try {
      onLoggedIn(await logIn({ userName, password }, new AbortController().signal))
    } catch (error) {
      flushSync(() => setSending(false))
      passwordInput.current?.focus()
      onError(error)
    }
  }

  return (
    <div className="app">
      <AppHeader />
      <main>
        <EntryForm
          title="Welcome back"
          disabled={sending}
          onSubmit={() => void send()}
          actions={
            <button type="submit" className="primary big" disabled={sending}>
              Log in
            </button>
          }
        >
          <CredentialFields
            userName={userName}
            password={password}
            passwordAutoComplete="current-password"
            passwordRef={passwordInput}
            onUserNameChange={setUserName}
            onPasswordChange={setPassword}
          />
        </EntryForm>
      </main>
    </div>
  )
}
