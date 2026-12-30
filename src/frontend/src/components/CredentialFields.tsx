import type { Ref } from 'react'
import { PasswordField } from './PasswordField'

interface CredentialFieldsProps {
  userName: string
  password: string
  passwordAutoComplete: 'new-password' | 'current-password'
  passwordHelp?: string
  passwordRef: Ref<HTMLInputElement>
  onUserNameChange: (userName: string) => void
  onPasswordChange: (password: string) => void
}

export function CredentialFields({
  userName,
  password,
  passwordAutoComplete,
  passwordHelp,
  passwordRef,
  onUserNameChange,
  onPasswordChange,
}: CredentialFieldsProps) {
  return (
    <>
      <label className="text-field">
        <span>Username</span>
        <input
          value={userName}
          onChange={(event) => onUserNameChange(event.target.value)}
          autoComplete="username"
          autoCapitalize="none"
          spellCheck={false}
        />
      </label>
      <PasswordField
        value={password}
        autoComplete={passwordAutoComplete}
        help={passwordHelp}
        inputRef={passwordRef}
        onChange={onPasswordChange}
      />
    </>
  )
}
