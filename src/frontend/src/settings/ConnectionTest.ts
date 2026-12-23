export type ConnectionTest =
  | { status: 'testing' }
  | { status: 'connected'; userName: string }
  | { status: 'failed'; message: string }
