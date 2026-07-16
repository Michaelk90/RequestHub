import { useTranslation } from 'react-i18next'
import { useQuery } from '@tanstack/react-query'
import { ProductForm } from './features/products/ProductForm'

type Product = { publicId: string; name: string; sku: string; price: number }

async function fetchProducts(): Promise<Product[]> {
  const res = await fetch('/api/products')
  if (!res.ok) throw new Error(`API ${res.status}`)
  return res.json()
}

export function App() {
  const { t, i18n } = useTranslation()

  // Server state lives in TanStack Query, not useState. It handles loading,
  // caching, and refetch-on-invalidate for you.
  const { data: products = [], isLoading } = useQuery({
    queryKey: ['products'],
    queryFn: fetchProducts,
  })

  const toggleLang = () => i18n.changeLanguage(i18n.language.startsWith('es') ? 'en' : 'es')

  return (
    <main className="flex flex-col gap-6 p-8">
      <header className="flex items-center justify-between">
        <h1 className="text-2xl font-semibold">{t('app.title')}</h1>
        <button className="text-sm underline" onClick={toggleLang}>
          {i18n.language.startsWith('es') ? 'EN' : 'ES'}
        </button>
      </header>

      <ProductForm />

      <section>
        {isLoading ? (
          <p className="text-sm text-gray-500">…</p>
        ) : (
          <ul className="flex flex-col gap-1">
            {products.map((p) => (
              <li key={p.publicId} className="text-sm">
                <span className="font-medium">{p.name}</span> — {p.sku} — ${p.price.toFixed(2)}
              </li>
            ))}
          </ul>
        )}
      </section>
    </main>
  )
}
