export interface QuestionTrace {
  id: string
  text: string
  confidenceGain: number
  informationGain: number
  effort: number
  score: number
  isEligible: boolean
}
