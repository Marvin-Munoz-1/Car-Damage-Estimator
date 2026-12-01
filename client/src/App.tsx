import { useEffect, useState, type FormEvent } from 'react'
import { api, type Vehicle, type VehicleInput } from './api'

const emptyForm: VehicleInput = { year: new Date().getFullYear(), make: '', model: '', vin: '' }

function App() {
  const [health, setHealth] = useState<string>('checking…')
  const [vehicles, setVehicles] = useState<Vehicle[]>([])
  const [form, setForm] = useState<VehicleInput>(emptyForm)
  const [editingId, setEditingId] = useState<number | null>(null)
  const [error, setError] = useState<string | null>(null)

  async function load() {
    try {
      setVehicles(await api.listVehicles())
      setError(null)
    } catch (e) {
      setError((e as Error).message)
    }
  }

  useEffect(() => {
    api
      .health()
      .then((h) => setHealth(`${h.status} (${h.environment})`))
      .catch(() => setHealth('API unreachable'))
    load()
  }, [])

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    if (!form.make.trim() || !form.model.trim()) {
      setError('Make and model are required.')
      return
    }
    const payload = { ...form, vin: form.vin?.trim() || null }
    try {
      if (editingId === null) await api.createVehicle(payload)
      else await api.updateVehicle(editingId, payload)
      setForm(emptyForm)
      setEditingId(null)
      await load()
    } catch (e) {
      setError((e as Error).message)
    }
  }

  function startEdit(v: Vehicle) {
    setEditingId(v.id)
    setForm({ year: v.year, make: v.make, model: v.model, vin: v.vin ?? '' })
  }

  async function handleDelete(id: number) {
    try {
      await api.deleteVehicle(id)
      await load()
    } catch (e) {
      setError((e as Error).message)
    }
  }

  return (
    <main className="container">
      <header>
        <h1>Car Damage Estimator</h1>
        <p className="muted">API status: {health}</p>
      </header>

      <section className="card">
        <h2>{editingId === null ? 'Add vehicle' : `Edit vehicle #${editingId}`}</h2>
        <form onSubmit={handleSubmit} className="form">
          <input
            type="number"
            aria-label="Year"
            value={form.year}
            onChange={(e) => setForm({ ...form, year: Number(e.target.value) })}
          />
          <input
            placeholder="Make"
            value={form.make}
            onChange={(e) => setForm({ ...form, make: e.target.value })}
          />
          <input
            placeholder="Model"
            value={form.model}
            onChange={(e) => setForm({ ...form, model: e.target.value })}
          />
          <input
            placeholder="VIN (optional)"
            value={form.vin ?? ''}
            onChange={(e) => setForm({ ...form, vin: e.target.value })}
          />
          <button type="submit">{editingId === null ? 'Add' : 'Save'}</button>
          {editingId !== null && (
            <button
              type="button"
              className="secondary"
              onClick={() => {
                setEditingId(null)
                setForm(emptyForm)
              }}
            >
              Cancel
            </button>
          )}
        </form>
        {error && <p className="error">{error}</p>}
      </section>

      <section className="card">
        <h2>Vehicles</h2>
        {vehicles.length === 0 ? (
          <p className="muted">No vehicles yet.</p>
        ) : (
          <table>
            <thead>
              <tr>
                <th>Year</th>
                <th>Make</th>
                <th>Model</th>
                <th>VIN</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {vehicles.map((v) => (
                <tr key={v.id}>
                  <td>{v.year}</td>
                  <td>{v.make}</td>
                  <td>{v.model}</td>
                  <td>{v.vin ?? '—'}</td>
                  <td className="actions">
                    <button className="secondary" onClick={() => startEdit(v)}>
                      Edit
                    </button>
                    <button className="danger" onClick={() => handleDelete(v.id)}>
                      Delete
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>
    </main>
  )
}

export default App
