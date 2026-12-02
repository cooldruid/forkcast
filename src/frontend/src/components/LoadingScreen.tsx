interface LoadingScreenProps {
  text: string
}

export function LoadingScreen({ text }: LoadingScreenProps) {
  return (
    <div className="message" role="status">
      <div className="spinner" aria-hidden="true" />
      <p>{text}</p>
    </div>
  )
}
