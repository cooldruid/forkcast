import { Icon } from './Icon'
import { Modal } from './Modal'

interface SideMenuProps {
  onClose: () => void
  onSettings: () => void
  onLogOut: () => void
}

export function SideMenu({ onClose, onSettings, onLogOut }: SideMenuProps) {
  return (
    <Modal label="Menu" className="side-menu" onClose={onClose}>
      <button type="button" className="side-menu-close" aria-label="Close menu" onClick={onClose}>
        <Icon name="close" />
      </button>
      <nav>
        <button type="button" className="side-menu-item" onClick={onSettings}>
          Settings
        </button>
        <button type="button" className="side-menu-item" onClick={onLogOut}>
          Log out
        </button>
      </nav>
    </Modal>
  )
}
