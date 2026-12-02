import type { ReactNode } from 'react'

interface MessageScreenProps {
  title: string
  text: string
  children: ReactNode
}

export function MessageScreen({ title, text, children }: MessageScreenProps) {
  return (
    <div className="message" role="status">
      <h1>{title}</h1>
      <p>{text}</p>
      <div className="actions">{children}</div>
    </div>
  )
}
