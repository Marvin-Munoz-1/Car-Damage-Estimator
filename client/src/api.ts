// Base URL of the ASP.NET Core API.
// Local dev: falls back to http://localhost:5080
// Dev/Prod: set VITE_API_URL at build time (GitHub Actions variable).
const API_URL = (import.meta.env.VITE_API_URL ?? 'http://localhost:5080').replace(/\/$/, '')

export interface Vehicle {
  id: number
  year: number
  make: string
  model: string
  vin: string | null
  createdAt: string
}

export type VehicleInput = Omit<Vehicle, 'id' | 'createdAt'>

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(`${API_URL}${path}`, {
    headers: { 'Content-Type': 'application/json' },
    ...init,
  })
  if (!res.ok) {
    throw new Error(`${init?.method ?? 'GET'} ${path} failed: ${res.status}`)
  }
  return res.status === 204 ? (undefined as T) : ((await res.json()) as T)
}

export const api = {
  health: () => request<{ status: string; environment: string }>('/health'),
  listVehicles: () => request<Vehicle[]>('/api/vehicles'),
  createVehicle: (v: VehicleInput) =>
    request<Vehicle>('/api/vehicles', { method: 'POST', body: JSON.stringify(v) }),
  updateVehicle: (id: number, v: VehicleInput) =>
    request<void>(`/api/vehicles/${id}`, { method: 'PUT', body: JSON.stringify(v) }),
  deleteVehicle: (id: number) => request<void>(`/api/vehicles/${id}`, { method: 'DELETE' }),
}
