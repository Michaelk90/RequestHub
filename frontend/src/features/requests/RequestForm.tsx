import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useTranslation } from 'react-i18next'
import { useCreateRequest } from './api'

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

  return (
    <form
      onSubmit={handleSubmit((data) => mutation.mutate(data, { onSuccess: () => reset() }))}
      className="flex max-w-md flex-col gap-3"
    >
      <label className="flex flex-col gap-1">
        <span className="text-sm font-medium">{t('requests.form.title')}</span>
        <input className="rounded border px-2 py-1" {...register('title')} />
        {errors.title && (
          <span className="text-sm text-red-600">
            {/* too_big → over 200 chars; otherwise it's the empty/required case */}
            {t(errors.title.type === 'too_big' ? 'requests.errors.titleMax' : 'requests.errors.titleRequired')}
          </span>
        )}
      </label>

      <label className="flex flex-col gap-1">
        <span className="text-sm font-medium">{t('requests.form.content')}</span>
        <textarea rows={4} className="rounded border px-2 py-1" {...register('content')} />
        {errors.content && (
          <span className="text-sm text-red-600">{t('requests.errors.contentRequired')}</span>
        )}
      </label>

      <button
        type="submit"
        disabled={mutation.isPending}
        className="rounded bg-black px-3 py-2 text-white disabled:opacity-50"
      >
        {mutation.isPending ? t('requests.form.saving') : t('requests.form.submit')}
      </button>

      {/* Basic error feedback so a failed POST never breaks the UI (polished states = #10). */}
      {mutation.isError && (
        <span className="text-sm text-red-600">{t('requests.errors.createFailed')}</span>
      )}
    </form>
  )
}
