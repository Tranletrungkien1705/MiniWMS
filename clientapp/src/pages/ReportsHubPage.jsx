import React, { useEffect, useMemo, useState } from 'react'
import { api, exportRowsToCsv, extractList } from '../api'
import { REPORTS_CATALOG } from '../data/reportsCatalog'
import { Flash, PickerField } from '../components/UiKit'

function detectRptPicker(name = '') {
  const n = name.toLowerCase()
  if (n === 'invcodes' || n === 'invcode') return 'mstInventory'
  if (n === 'productcode' || n === 'productcodeuser') return 'product'
  return null
}

export default function ReportsHubPage() {
  const [search, setSearch] = useState('')
  const [selectedId, setSelectedId] = useState(REPORTS_CATALOG[0]?.id || '')
  const [filters, setFilters] = useState({})
  const [result, setResult] = useState(null)
  const [loading, setLoading] = useState(false)
  const [err, setErr] = useState('')

  const filteredList = useMemo(() => {
    const q = search.trim().toLowerCase()
    return REPORTS_CATALOG.filter(r => {
      if (!q) return true
      return r.code.toLowerCase().includes(q) || r.title.toLowerCase().includes(q) || r.path.toLowerCase().includes(q)
    })
  }, [search])

  const active = useMemo(() => REPORTS_CATALOG.find(r => r.id === selectedId) || filteredList[0], [selectedId, filteredList])

  const runReport = async (rpt = active, flt = filters) => {
    if (!rpt) return
    setLoading(true); setErr('')
    try {
      const data = await api.report(rpt.path, flt)
      setResult(data)
    } catch (e) { setErr(e.message); setResult(null) }
    finally { setLoading(false) }
  }

  useEffect(() => {
    setFilters({}); setResult(null); setErr('')
    if (active) runReport(active, {})
  }, [active?.id])

  const rows = useMemo(() => {
    if (!result) return []
    const ext = extractList(result)
    if (ext.items.length > 0) return ext.items
    if (typeof result === 'object') {
      for (const k of Object.keys(result)) {
        if (Array.isArray(result[k])) return result[k]
      }
    }
    return []
  }, [result])

  const cols = useMemo(() => {
    if (rows.length === 0) return []
    return Object.keys(rows[0]).filter(k => rows[0][k] === null || typeof rows[0][k] !== 'object').slice(0, 12)
  }, [rows])

  return (
    <div style={{ display: 'grid', gridTemplateColumns: '300px 1fr', gap: 16, alignItems: 'start' }}>
      <div className="card" style={{ padding: 12, position: 'sticky', top: 68, maxHeight: 'calc(100vh - 90px)', display: 'flex', flexDirection: 'column' }}>
        <h3 className="card-title" style={{ marginBottom: 8 }}>Báo cáo WMS ({filteredList.length})</h3>
        <input
          placeholder="Tìm tên hoặc mã báo cáo Rpt*..."
          value={search}
          onChange={e => setSearch(e.target.value)}
          style={{ marginBottom: 8 }}
        />
        <div style={{ overflowY: 'auto', flex: 1, display: 'flex', flexDirection: 'column', gap: 3 }}>
          {filteredList.map(r => (
            <button
              key={r.id}
              type="button"
              onClick={() => setSelectedId(r.id)}
              style={{
                textAlign: 'left', padding: '7px 9px', borderRadius: 6, border: '1px solid',
                borderColor: active?.id === r.id ? 'var(--primary)' : 'transparent',
                background: active?.id === r.id ? '#eff6ff' : 'transparent',
                cursor: 'pointer'
              }}
            >
              <div className="mono" style={{ fontWeight: 700, fontSize: 12, color: active?.id === r.id ? 'var(--primary)' : 'var(--ink)' }}>{r.code}</div>
              <div className="muted" style={{ fontSize: 11.5, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>{r.title}</div>
            </button>
          ))}
        </div>
      </div>

      <div>
        {active && (
          <div className="card">
            <div className="card-header">
              <div>
                <h2 className="card-title">{active.title} <span className="pill">{active.code}</span></h2>
                <div className="muted">API: <span className="mono">/api/v1{active.path}</span></div>
              </div>
              <div className="row">
                <button className="btn sm" onClick={() => runReport(active, filters)}>Chạy báo cáo</button>
                {rows.length > 0 && (
                  <button className="btn ghost sm" onClick={() => exportRowsToCsv(`${active.id}.csv`, rows, cols)}>Xuất CSV</button>
                )}
              </div>
            </div>

            {active.filters.length > 0 && (
              <div className="filter-bar">
                {active.filters.map(f => {
                  const pk = detectRptPicker(f.name)
                  if (pk) {
                    return (
                      <div className="f-item" key={f.name} style={{ minWidth: 195 }}>
                        <PickerField label={f.label} type={pk} value={filters[f.name] || ''}
                          onChange={v => setFilters(p => ({ ...p, [f.name]: v }))} />
                      </div>
                    )
                  }
                  return (
                    <div className="f-item" key={f.name}>
                      <label>{f.label}</label>
                      <input
                        type={f.type === 'date' ? 'date' : f.type === 'number' ? 'number' : 'text'}
                        value={filters[f.name] || ''}
                        onChange={e => setFilters(p => ({ ...p, [f.name]: e.target.value }))}
                      />
                    </div>
                  )
                })}
              </div>
            )}

            <Flash msg={err ? { ok: false, text: err } : null} onClose={() => setErr('')} />

            <div className="table-wrap">
              <table>
                <thead>
                  <tr>
                    {cols.length > 0 ? cols.map(c => <th key={c}>{c}</th>) : <th>Kết quả</th>}
                  </tr>
                </thead>
                <tbody>
                  {loading && <tr><td colSpan={Math.max(1, cols.length)} className="center muted" style={{ padding: 24 }}>Đang tổng hợp dữ liệu...</td></tr>}
                  {!loading && rows.length === 0 && (
                    <tr><td colSpan={Math.max(1, cols.length)} className="center muted" style={{ padding: 24 }}>Không có dữ liệu phù hợp bộ lọc.</td></tr>
                  )}
                  {!loading && rows.map((row, i) => (
                    <tr key={i}>
                      {cols.map(c => {
                        const v = row[c]
                        return <td key={c}>{v === null || v === undefined ? '—' : String(v)}</td>
                      })}
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        )}
      </div>
    </div>
  )
}
