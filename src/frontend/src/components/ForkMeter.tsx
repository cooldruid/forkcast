import { Fork } from './Fork'
import { getProgressLabel } from './progressLabel'

const SMALLEST_FILL = 0.04

interface ForkMeterProps {
  progress: number
}

export function ForkMeter({ progress }: ForkMeterProps) {
  const level = Math.min(1, Math.max(0, progress))
  const percent = Math.round(level * 100)

  return (
    <div
      className="meter"
      role="progressbar"
      aria-label="How sure Forkcast is"
      aria-valuetext={`${getProgressLabel(progress)}, ${percent}%`}
      aria-valuemin={0}
      aria-valuemax={100}
      aria-valuenow={percent}
    >
      <Fork level={Math.max(level, SMALLEST_FILL)} />
    </div>
  )
}
