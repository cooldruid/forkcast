import { useEffect, useRef } from 'react'
import type { FormEvent, ReactNode } from 'react'
import { Fork } from './Fork'

const STEPS = 3

interface EntryFormProps {
  title: string
  titleId?: string
  compact?: boolean
  step?: number
  intro?: string
  wideIntro?: string
  disabled: boolean
  actions: ReactNode
  onSubmit: () => void
  children: ReactNode
}

export function EntryForm({
  title,
  titleId,
  compact,
  step,
  intro,
  wideIntro,
  disabled,
  actions,
  onSubmit,
  children,
}: EntryFormProps) {
  const heading = useRef<HTMLHeadingElement>(null)

  useEffect(() => {
    window.scrollTo(0, 0)
    heading.current?.focus({ preventScroll: true })
  }, [])

  function submit(event: FormEvent) {
    event.preventDefault()
    if (!disabled) {
      onSubmit()
    }
  }

  return (
    <form className="entry" noValidate onSubmit={submit}>
      {step !== undefined && (
        <div className="entry-step">
          <p>
            Step {step} of {STEPS}
          </p>
          <div className="meter">
            <Fork level={step / STEPS} />
          </div>
        </div>
      )}
      <div className={compact ? 'entry-title compact' : 'entry-title'}>
        <h1 ref={heading} id={titleId} tabIndex={-1}>
          {title}
        </h1>
        {intro && <p>{intro}</p>}
        {wideIntro && <p className="wide-only">{wideIntro}</p>}
      </div>
      <fieldset className="entry-fields" disabled={disabled}>
        {children}
      </fieldset>
      <div className="entry-actions">{actions}</div>
    </form>
  )
}
