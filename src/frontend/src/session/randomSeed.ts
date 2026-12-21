const MAX_SEED = 2 ** 31

export function randomSeed(): number {
  return Math.floor(Math.random() * MAX_SEED)
}
