const PATHS = {
  arrowLeft: 'M19 12H5M11 5l-7 7 7 7',
  arrowRight: 'M5 12h14M13 5l7 7-7 7',
  check: 'M5 13l5 5 9-11',
  close: 'M6 6l12 12M18 6L6 18',
  external: 'M8 16L18 6M9 6h9v9',
  menu: 'M4 6.5h16M4 12h16M4 17.5h16',
  pencil: 'M5 19l1-4L16 5l3 3L9 18z',
  plus: 'M12 5v14M5 12h14',
}

interface IconProps {
  name: keyof typeof PATHS
}

export function Icon({ name }: IconProps) {
  return (
    <svg
      className="icon"
      aria-hidden="true"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2.4"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <path d={PATHS[name]} />
    </svg>
  )
}
