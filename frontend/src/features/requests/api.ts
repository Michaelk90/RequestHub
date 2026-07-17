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

// --- Detail · analyze · save-response (feature #9) ---

// Raised when analyze returns the backend's controlled 502 (AI temporarily unavailable),
// so the UI can show a specific, friendly message instead of a generic failure.
export class AnalyzeUnavailableError extends Error {
  constructor() {
    super('AI_UNAVAILABLE')
    this.name = 'AnalyzeUnavailableError'
  }
}

async function fetchRequest(publicId: string): Promise<RequestItem> {
  const res = await fetch(`/api/requests/${encodeURIComponent(publicId)}`)
  if (!res.ok) throw new Error(`API ${res.status}`)
  return res.json()
}

async function analyzeRequest(publicId: string): Promise<void> {
  const res = await fetch(`/api/requests/${encodeURIComponent(publicId)}/analyze`, {
    method: 'POST',
  })
  // Controlled 502 when the analyzer is down (see AnalyzeRequestEndpoint) — not a crash.
  if (res.status === 502) throw new AnalyzeUnavailableError()
  if (!res.ok) throw new Error(`API ${res.status}`)
}

async function saveResponse(publicId: string, finalResponse: string): Promise<void> {
  const res = await fetch(`/api/requests/${encodeURIComponent(publicId)}/response`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ finalResponse }),
  })
  if (!res.ok) throw new Error(`API ${res.status}`)
}

// The detail key is nested under the list key, so invalidating ['requests'] refetches BOTH
// the list and any open detail in one call.
const requestKey = (publicId: string) => ['requests', publicId] as const

export function useRequest(publicId: string) {
  return useQuery({
    queryKey: requestKey(publicId),
    queryFn: () => fetchRequest(publicId),
  })
}

export function useAnalyze(publicId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: () => analyzeRequest(publicId),
    onSuccess: () => {
      // List (status/category changed) and this detail (AI fields filled) both go stale.
      void queryClient.invalidateQueries({ queryKey: requestsKey })
    },
  })
}

export function useSaveResponse(publicId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (finalResponse: string) => saveResponse(publicId, finalResponse),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: requestsKey })
    },
  })
}
