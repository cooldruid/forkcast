import { Fork } from './Fork'

interface LoadingScreenProps {
  text: string
}

export function LoadingScreen({ text }: LoadingScreenProps) {
  return (
    <div className="loading" role="status">
      <p>{text}</p>
      <Fork />
    </div>
  )
}
