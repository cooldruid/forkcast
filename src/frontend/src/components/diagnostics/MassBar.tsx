import { formatPercent } from '../../diagnostics/format'

interface MassBarProps {
  label: string
  value: number
}

export function MassBar({ label, value }: MassBarProps) {
  return (
    <div className="mass-bar">
      <span className="mass-bar-label" title={label}>
        {label}
      </span>
      <span className="mass-bar-track">
        <span className="mass-bar-fill" style={{ width: `${Math.min(1, Math.max(0, value)) * 100}%` }} />
      </span>
      <span className="mass-bar-value">{formatPercent(value)}</span>
    </div>
  )
}
