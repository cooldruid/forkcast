import type { ReactNode } from 'react'

interface MessageScreenProps {
  title: string
  text: string
  children: ReactNode
}

export function MessageScreen({ title, text, children }: MessageScreenProps) {
  return (
    <div className="message" role="status">
      <div className="message-text">
        <h1>{title}</h1>
        <p>{text}</p>
      </div>
      <div className="actions">{children}</div>
    </div>
  )
}
