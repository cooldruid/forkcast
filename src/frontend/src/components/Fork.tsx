import { useId } from 'react'

interface ForkProps {
  level?: number
}

export function Fork({ level }: ForkProps) {
  const clip = useId()

  return (
    <svg className="fork" aria-hidden="true" viewBox="0 0 342 40">
      <clipPath id={clip}>
        <path d="M6 14H214C232 14 236 4 252 4H336V9H276V13H336V18H276V22H336V27H276V31H336V36H252C236 36 232 26 214 26H6A6 6 0 0 1 6 14Z" />
      </clipPath>
      <g clipPath={`url(#${clip})`}>
        <rect className="fork-body" width="342" height="40" />
        <rect
          className="fork-fill"
          width="342"
          height="40"
          style={level === undefined ? undefined : { transform: `scaleX(${level})` }}
        />
      </g>
    </svg>
  )
}
