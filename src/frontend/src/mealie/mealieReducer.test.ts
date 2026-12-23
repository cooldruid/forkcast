import { describe, expect, test } from 'vitest'
import type { MealieState } from './MealieState'
import { initialMealieState, mealieReducer } from './mealieReducer'

const recipeUrl = 'https://example.com/stew'
const otherUrl = 'https://example.com/soup'
const connected: MealieState = { address: 'http://mealie.lan/', connected: true, generation: 1, statuses: {} }
const adding: MealieState = { ...connected, statuses: { [recipeUrl]: 'adding' } }

describe('mealieReducer', () => {
  test('mealieReducer_FirstSettingsWithMealie_Connects', () => {
    // Arrange
    const state = initialMealieState

    // Act
    const next = mealieReducer(state, { type: 'settingsLoaded', address: 'http://mealie.lan/' })

    // Assert
    expect(next).toEqual(connected)
  })

  test('mealieReducer_AddStarted_MarksOnlyThatRecipeAsAdding', () => {
    // Arrange
    const state: MealieState = { ...connected, statuses: { [otherUrl]: 'adding' } }

    // Act
    const next = mealieReducer(state, { type: 'addStarted', recipeUrl })

    // Assert
    expect(next.statuses).toEqual({ [otherUrl]: 'adding', [recipeUrl]: 'adding' })
  })

  test('mealieReducer_AddSucceeded_MarksTheRecipeAsAdded', () => {
    // Arrange
    const state = adding

    // Act
    const next = mealieReducer(state, { type: 'addSucceeded', recipeUrl, generation: 1, alreadyInMealie: false })

    // Assert
    expect(next.statuses[recipeUrl]).toBe('added')
  })

  test('mealieReducer_RecipeAlreadyThere_MarksTheRecipeAsAlreadyInMealie', () => {
    // Arrange
    const state = adding

    // Act
    const next = mealieReducer(state, { type: 'addSucceeded', recipeUrl, generation: 1, alreadyInMealie: true })

    // Assert
    expect(next.statuses[recipeUrl]).toBe('alreadyInMealie')
  })

  test('mealieReducer_AddFailed_ClearsTheStatus', () => {
    // Arrange
    const state = adding

    // Act
    const next = mealieReducer(state, { type: 'addFailed', recipeUrl, generation: 1 })

    // Assert
    expect(next.statuses[recipeUrl]).toBeUndefined()
  })

  test('mealieReducer_AnotherMealieAddress_ClearsTheStatuses', () => {
    // Arrange
    const state = adding

    // Act
    const next = mealieReducer(state, { type: 'settingsLoaded', address: 'http://other.lan/' })

    // Assert
    expect(next).toEqual({ address: 'http://other.lan/', connected: true, generation: 2, statuses: {} })
  })

  test('mealieReducer_ConnectionRemoved_DisconnectsAndClearsTheStatuses', () => {
    // Arrange
    const state = adding

    // Act
    const next = mealieReducer(state, { type: 'settingsLoaded', address: null })

    // Assert
    expect(next).toEqual({ address: null, connected: false, generation: 2, statuses: {} })
  })

  test('mealieReducer_SameMealieAddress_KeepsTheStatuses', () => {
    // Arrange
    const state = adding

    // Act
    const next = mealieReducer(state, { type: 'settingsLoaded', address: 'http://mealie.lan/' })

    // Assert
    expect(next).toEqual(adding)
  })

  test('mealieReducer_SettingsFailed_DisconnectsAndKeepsTheStatuses', () => {
    // Arrange
    const state = adding

    // Act
    const next = mealieReducer(state, { type: 'settingsFailed' })

    // Assert
    expect(next).toEqual({ ...adding, connected: false })
  })

  test('mealieReducer_SuccessFromAPreviousAddress_SetsNoStatus', () => {
    // Arrange
    const state: MealieState = { ...connected, address: 'http://other.lan/', generation: 2 }

    // Act
    const next = mealieReducer(state, { type: 'addSucceeded', recipeUrl, generation: 1, alreadyInMealie: false })

    // Assert
    expect(next).toBe(state)
  })

  test('mealieReducer_FailureFromAPreviousAddress_KeepsTheNewImport', () => {
    // Arrange
    const state: MealieState = { ...adding, address: 'http://other.lan/', generation: 2 }

    // Act
    const next = mealieReducer(state, { type: 'addFailed', recipeUrl, generation: 1 })

    // Assert
    expect(next).toBe(state)
  })

  test('mealieReducer_StartedOver_KeepsOnlyRunningImports', () => {
    // Arrange
    const state: MealieState = { ...connected, statuses: { [recipeUrl]: 'adding', [otherUrl]: 'added' } }

    // Act
    const next = mealieReducer(state, { type: 'startedOver' })

    // Assert
    expect(next.statuses).toEqual({ [recipeUrl]: 'adding' })
  })
})
