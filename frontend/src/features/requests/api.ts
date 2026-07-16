import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

// Shape returned by the backend. publicId is the ONLY identity the client ever uses —
// the internal numeric id never crosses the API. The AI fields and finalResponse are
// null until analysis / a saved response fill them in.
export type RequestItem = {
  publicId: string
  title: string
  content: string
  category: string | null
  priority: string | null
  summary: string | null
  suggestedResponse: string | null
  finalResponse: string | null
  status: string
}

// Only the submitter-provided fields are sent on create; the backend rejects anything else.
export type CreateRequestInput = {
  title: string
  content: string
}

async function fetchRequests(): Promise<RequestItem[]> {
  const res = await fetch('/api/requests')
  if (!res.ok) throw new Error(`API ${res.status}`)
  return res.json()
}

async function createRequest(input: CreateRequestInput): Promise<RequestItem> {
  const res = await fetch('/api/requests', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(input),
  })
  if (!res.ok) throw new Error(`API ${res.status}`)
  return res.json()
}

// Server state lives in TanStack Query — never in useState. One shared query key so a
// successful create can invalidate the list and trigger a refetch.
const requestsKey = ['requests'] as const

export function useRequests() {
  return useQuery({ queryKey: requestsKey, queryFn: fetchRequests })
}

export function useCreateRequest() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: createRequest,
    onSuccess: () => {
      // Mark the list stale → TanStack Query refetches it automatically (no manual reload).
      void queryClient.invalidateQueries({ queryKey: requestsKey })
    },
  })
}
