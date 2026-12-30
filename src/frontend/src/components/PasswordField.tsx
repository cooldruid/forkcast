import { useId, useState } from 'react'
import type { Ref } from 'react'

interface PasswordFieldProps {
  value: string
  autoComplete: 'new-password' | 'current-password'
  help?: string
  inputRef: Ref<HTMLInputElement>
  onChange: (value: string) => void
}

export function PasswordField({ value, autoComplete, help, inputRef, onChange }: PasswordFieldProps) {
  const [shown, setShown] = useState(false)
  const id = useId()
  const helpId = useId()

  return (
    <div className="text-field">
      <label htmlFor={id}>
        <span>Password</span>
      </label>
      <div className="password-input">
        <input
          ref={inputRef}
          id={id}
          type={shown ? 'text' : 'password'}
          value={value}
          onChange={(event) => onChange(event.target.value)}
          autoComplete={autoComplete}
          autoCapitalize="none"
          spellCheck={false}
          aria-describedby={help ? helpId : undefined}
        />
        <button type="button" aria-label="Show password" aria-pressed={shown} onClick={() => setShown(!shown)}>
          {shown ? 'Hide' : 'Show'}
        </button>
      </div>
      {help && <small id={helpId}>{help}</small>}
    </div>
  )
}
