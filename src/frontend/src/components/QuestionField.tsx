import type { Question } from '../api/Question'

interface QuestionFieldProps {
  question: Question
  selected: string | null
  onSelect: (optionId: string | null) => void
}

export function QuestionField({ question, selected, onSelect }: QuestionFieldProps) {
  const choices = [...question.options, { id: null, label: "I'm not sure" }]

  return (
    <fieldset>
      <legend>{question.text}</legend>
      <div className="choices">
        {choices.map((choice) => (
          <label key={choice.id ?? ''} className="choice">
            <input
              type="radio"
              name={question.id}
              checked={selected === choice.id}
              onChange={() => onSelect(choice.id)}
            />
            <span>{choice.label}</span>
          </label>
        ))}
      </div>
    </fieldset>
  )
}
