interface WarmerMeterProps {
  progress: number
}

export function WarmerMeter({ progress }: WarmerMeterProps) {
  const percent = Math.round(Math.min(1, Math.max(0, progress)) * 100)

  return (
    <div className="meter">
      <span>Getting warmer</span>
      <div
        className="meter-track"
        role="progressbar"
        aria-label="Getting warmer"
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={percent}
      >
        <div className="meter-fill" style={{ width: `${percent}%` }} />
      </div>
    </div>
  )
}
