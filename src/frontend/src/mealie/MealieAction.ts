export type MealieAction =
  | { type: 'settingsLoaded'; address: string | null }
  | { type: 'settingsFailed' }
  | { type: 'addStarted'; recipeUrl: string }
  | { type: 'addSucceeded'; recipeUrl: string; generation: number; alreadyInMealie: boolean }
  | { type: 'addFailed'; recipeUrl: string; generation: number }
  | { type: 'startedOver' }
