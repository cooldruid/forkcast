import { getProgressLabel } from './progressLabel'

interface WarmerMeterProps {
  progress: number
}

export function WarmerMeter({ progress }: WarmerMeterProps) {
  const percent = Math.round(Math.min(1, Math.max(0, progress)) * 100)

  return (
    <div className="meter">
      <span>{getProgressLabel(progress)}</span>
      <div
        className="meter-track"
        role="progressbar"
        aria-label="How sure Forkcast is"
        aria-valuetext={`${getProgressLabel(progress)}, ${percent}%`}
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={percent}
      >
        <div className="meter-fill" style={{ width: `${percent}%` }} />
      </div>
    </div>
  )
}
