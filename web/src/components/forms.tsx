import { useId, type InputHTMLAttributes, type ReactNode, type SelectHTMLAttributes } from 'react'
import { button, num, panel } from './ui'

interface TextFieldProps extends Omit<InputHTMLAttributes<HTMLInputElement>, 'className'> {
  label: string
  helper?: string
  error?: string
  optional?: boolean
}

/** DESIGN.md §3 Form fields: label above, 44 px input, helper/error caption linked by aria-describedby. */
export function TextField({ label, helper, error, optional, id, ...input }: TextFieldProps) {
  return (
    <Field label={label} helper={helper} error={error} optional={optional} id={id}>
      {(control) => (
        <input
          {...control}
          // Numbers are never set in a proportional font (DESIGN.md §7).
          className={`${controlClass(error)} placeholder:text-ow-muted ${input.type === 'number' ? num : ''}`}
          {...input}
        />
      )}
    </Field>
  )
}

interface SelectFieldProps extends Omit<SelectHTMLAttributes<HTMLSelectElement>, 'className'> {
  label: string
  helper?: string
  error?: string
}

/** A `<select>` styled and described like the text inputs (DESIGN.md §3 Form fields). */
export function SelectField({ label, helper, error, id, children, ...select }: SelectFieldProps) {
  return (
    <Field label={label} helper={helper} error={error} id={id}>
      {(control) => (
        <select {...control} className={controlClass(error)} {...select}>
          {children}
        </select>
      )}
    </Field>
  )
}

const controlClass = (error: string | undefined) =>
  `h-11 rounded-control border bg-ow-bg px-3 text-ow-text ${error ? 'border-ow-danger' : 'border-ow-border'}`

interface ControlProps {
  id: string
  'aria-invalid': true | undefined
  'aria-describedby': string | undefined
}

/** Label, control, then helper and error captions that describe the control. */
function Field({
  label,
  helper,
  error,
  optional,
  id,
  children,
}: {
  label: string
  helper?: string
  error?: string
  optional?: boolean
  id?: string
  children: (control: ControlProps) => ReactNode
}) {
  const autoId = useId()
  const controlId = id ?? autoId
  const helperId = `${controlId}-help`
  const errorId = `${controlId}-error`
  const describedBy = [helper && helperId, error && errorId].filter(Boolean).join(' ') || undefined

  return (
    <div className="flex flex-col gap-1.5">
      <label htmlFor={controlId} className="font-semibold">
        {label}
        {optional && <span className="font-normal text-ow-muted"> (optional)</span>}
      </label>
      {children({ id: controlId, 'aria-invalid': error ? true : undefined, 'aria-describedby': describedBy })}
      {helper && (
        <p id={helperId} className="text-caption text-ow-muted">
          {helper}
        </p>
      )}
      {error && (
        <p id={errorId} className="text-caption text-ow-danger">
          {error}
        </p>
      )}
    </div>
  )
}

/** DESIGN.md §3 Checkbox card. */
export function CheckboxCard({
  title,
  description,
  ...input
}: { title: string; description?: string } & Omit<InputHTMLAttributes<HTMLInputElement>, 'type' | 'className'>) {
  return (
    <label className="flex cursor-pointer items-start gap-3 rounded-control border border-ow-border bg-ow-bg px-3.5 py-3">
      <input type="checkbox" className="mt-0.5 size-5 accent-ow-accent" {...input} />
      <span>
        <span className="block font-medium">{title}</span>
        {description && <span className="block text-body-sm text-ow-muted">{description}</span>}
      </span>
    </label>
  )
}

/** Form-level error (not tied to one field). Announced by screen readers. */
export function FormError({ message }: { message?: string }) {
  if (!message) return null
  return (
    <p role="alert" className="text-body-sm text-ow-danger">
      {message}
    </p>
  )
}

/** DESIGN.md §3 Load error: what couldn't be loaded, and a button to try again. */
export function LoadError({ message, retrying, onRetry }: { message: string; retrying: boolean; onRetry: () => void }) {
  return (
    <div className="flex flex-col items-start gap-3">
      <FormError message={message} />
      <button type="button" className={button.secondary} disabled={retrying} onClick={onRetry}>
        Try again
      </button>
    </div>
  )
}

/** DESIGN.md §3 Status / confirmation: cyan-bordered panel, h3 + muted body + optional action. */
export function StatusPanel({ title, children, action }: { title: string; children?: ReactNode; action?: ReactNode }) {
  return (
    <div role="status" className={panel.status}>
      <h3 className="text-h3">{title}</h3>
      {children && <div className="text-ow-muted">{children}</div>}
      {action && <div className="pt-2">{action}</div>}
    </div>
  )
}
