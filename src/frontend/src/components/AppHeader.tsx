import type { Ref } from 'react'
import { Icon } from './Icon'

interface AppHeaderProps {
  menuButton?: Ref<HTMLButtonElement>
  onBack?: () => void
  onMenu?: () => void
}

export function AppHeader({ menuButton, onBack, onMenu }: AppHeaderProps) {
  return (
    <header className="app-header">
      {onBack && (
        <button type="button" className="header-button header-back" onClick={onBack}>
          <Icon name="arrowLeft" />
          Back
        </button>
      )}
      <span className="brand">
        <img src="/favicon.svg" alt="" />
        Forkcast
      </span>
      {onMenu && (
        <button ref={menuButton} type="button" className="header-button header-menu" aria-label="Menu" onClick={onMenu}>
          <Icon name="menu" />
        </button>
      )}
    </header>
  )
}
