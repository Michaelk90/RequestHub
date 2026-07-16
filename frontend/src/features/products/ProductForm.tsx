import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { useTranslation } from 'react-i18next'
import { useMutation, useQueryClient } from '@tanstack/react-query'

// The Zod schema is the SINGLE SOURCE OF TRUTH: it drives both the runtime
// validation AND the TypeScript type (via z.infer). Change one, both update.
const schema = z.object({
  name: z.string().min(1),
  sku: z.string().min(1),
  price: z.number().min(0),
})
type ProductInput = z.infer<typeof schema>

async function createProduct(input: ProductInput) {
  const res = await fetch('/api/products', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(input),
  })
  if (!res.ok) throw new Error(`API ${res.status}`)
  return res.json()
}

export function ProductForm() {
  const { t } = useTranslation()
  const queryClient = useQueryClient()

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<ProductInput>({
    resolver: zodResolver(schema), // zod validates; RHF surfaces the errors
    defaultValues: { name: '', sku: '', price: 0 },
  })

  const mutation = useMutation({
    mutationFn: createProduct,
    onSuccess: () => {
      // Tell TanStack Query the product list is stale → it refetches automatically.
      void queryClient.invalidateQueries({ queryKey: ['products'] })
      reset()
    },
  })

  return (
    <form
      onSubmit={handleSubmit((data) => mutation.mutate(data))}
      className="flex max-w-sm flex-col gap-3"
    >
      <label className="flex flex-col gap-1">
        <span className="text-sm font-medium">{t('form.name')}</span>
        <input className="rounded border px-2 py-1" {...register('name')} />
        {errors.name && <span className="text-sm text-red-600">{t('errors.required')}</span>}
      </label>

      <label className="flex flex-col gap-1">
        <span className="text-sm font-medium">{t('form.sku')}</span>
        <input className="rounded border px-2 py-1" {...register('sku')} />
        {errors.sku && <span className="text-sm text-red-600">{t('errors.required')}</span>}
      </label>

      <label className="flex flex-col gap-1">
        <span className="text-sm font-medium">{t('form.price')}</span>
        <input
          type="number"
          step="0.01"
          className="rounded border px-2 py-1"
          // valueAsNumber: RHF stores a number, not a string, so zod's z.number() passes.
          {...register('price', { valueAsNumber: true })}
        />
        {errors.price && <span className="text-sm text-red-600">{t('errors.priceMin')}</span>}
      </label>

      <button
        type="submit"
        disabled={mutation.isPending}
        className="rounded bg-black px-3 py-2 text-white disabled:opacity-50"
      >
        {mutation.isPending ? t('form.saving') : t('form.submit')}
      </button>
    </form>
  )
}
