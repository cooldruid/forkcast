import { useState } from 'react'

interface RecipeImageProps {
  url: string | null
}

export function RecipeImage({ url }: RecipeImageProps) {
  const [failed, setFailed] = useState(false)

  if (!url || failed) {
    return (
      <div className="recipe-image placeholder" aria-hidden="true">
        🍽
      </div>
    )
  }

  return (
    <img
      className="recipe-image"
      src={url}
      alt=""
      draggable={false}
      referrerPolicy="no-referrer"
      onError={() => setFailed(true)}
    />
  )
}
