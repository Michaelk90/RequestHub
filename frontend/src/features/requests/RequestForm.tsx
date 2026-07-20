import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useTranslation } from 'react-i18next'
import { Eraser, FilePlus, Send } from 'lucide-react'
import { useCreateRequest } from './api'
import { InlineError } from './states'

// The Zod schema is the SINGLE SOURCE OF TRUTH: it drives both the runtime validation
// AND the TypeScript type (via z.infer). The rules MIRROR the backend validator
// (title required + max 200, content required) — defence in depth, not a replacement:
// the server stays the authority.
const schema = z.object({
  title: z.string().min(1).max(200),
  content: z.string().min(1),
})
type RequestInput = z.infer<typeof schema>

export function RequestForm() {
  const { t } = useTranslation()
  const mutation = useCreateRequest()

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<RequestInput>({
    resolver: zodResolver(schema), // zod validates; RHF surfaces the errors
    defaultValues: { title: '', content: '' },
  })

  const inputClass =
    'w-full rounded-xl border border-slate-300 px-3.5 py-3 text-sm outline-none placeholder:text-slate-400 focus:border-blue-500 focus:ring-2 focus:ring-blue-500/20'

  return (
    <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-card sm:p-6">
      <div className="mb-5 flex items-center justify-between gap-3">
        <h2 className="flex items-center gap-2 text-lg font-bold text-slate-900">
          <FilePlus className="h-5 w-5 text-blue-600" aria-hidden="true" />
          {t('dashboard.create.title')}
        </h2>
        {/* Clear form is a purely LOCAL action — it resets the fields, nothing more. */}
        <button
          type="button"
          onClick={() => reset({ title: '', content: '' })}
          className="inline-flex items-center gap-1.5 rounded-xl border border-slate-200 px-3 py-2 text-sm font-medium text-slate-600 hover:bg-slate-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-500/50"
        >
          <Eraser className="h-4 w-4" aria-hidden="true" />
          {t('dashboard.create.clear')}
        </button>
      </div>

      <form
        onSubmit={handleSubmit((data) => mutation.mutate(data, { onSuccess: () => reset() }))}
        className="flex flex-col gap-4"
      >
        <label className="flex flex-col gap-2">
          <span className="text-sm font-semibold text-slate-700">{t('requests.form.title')}</span>
          <input
            className={inputClass}
            placeholder={t('dashboard.create.titlePlaceholder')}
            {...register('title')}
          />
          {errors.title && (
            // too_big → over 200 chars; otherwise it's the empty/required case
            <InlineError
              messageKey={
                errors.title.type === 'too_big'
                  ? 'requests.errors.titleMax'
                  : 'requests.errors.titleRequired'
              }
            />
          )}
        </label>

        <label className="flex flex-col gap-2">
          <span className="text-sm font-semibold text-slate-700">
            {t('requests.form.content')}
          </span>
          <textarea
            rows={5}
            className={`${inputClass} min-h-30 resize-y`}
            placeholder={t('dashboard.create.contentPlaceholder')}
            {...register('content')}
          />
          {errors.content && <InlineError messageKey="requests.errors.contentRequired" />}
        </label>

        <div className="flex flex-col items-stretch gap-2 sm:flex-row sm:items-center sm:justify-end">
          {/* A failed POST never breaks the UI — same inline style as the field/detail errors. */}
          {mutation.isError && <InlineError messageKey="requests.errors.createFailed" />}
          <button
            type="submit"
            disabled={mutation.isPending}
            className="inline-flex items-center justify-center gap-2 rounded-xl bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-blue-500/50 disabled:opacity-50"
          >
            <Send className="h-4 w-4" aria-hidden="true" />
            {mutation.isPending ? t('requests.form.saving') : t('requests.form.submit')}
          </button>
        </div>
      </form>
    </section>
  )
}
