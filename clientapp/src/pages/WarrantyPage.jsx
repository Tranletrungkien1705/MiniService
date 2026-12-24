/**
 * WarrantyPage.jsx — Danh sách Báo cáo Bảo hành Đại lý & Nhà phân phối (Ser_ROWarrantyReport).
 * Mọi thao tác Tạo mới / Xem chi tiết / Thẩm định điều hướng thẳng sang không gian Toàn trang 5-Tab (/warranty/new & /warranty/:rowId).
 */
import React, { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, downloadExportFile, exportTablePdf, fmtMoney, warStatusLabel } from '../api'
import { Flash, Pager, PickerField, StatusBadge } from '../components/UiKit'
import { useVinaPageExport } from '../vinacore-ui'

export default function WarrantyPage() {
  const navigate = useNavigate()
  const [rows, setRows] = useState([])
  const [total, setTotal] = useState(0)
  const [filter, setFilter] = useState({ dealerCode: '', frameNo: '', plateNo: '', ft_PageIndex: 0, ft_PageSize: 15 })
  const [loading, setLoading] = useState(false)
  const [msg, setMsg] = useState(null)

  const flash = (ok, text) => {
    const m = { ok, text }
    setMsg(m)
    if (ok) setTimeout(() => setMsg(cur => (cur === m ? null : cur)), 4500)
  }

  const load = async (f = filter) => {
    setLoading(true)
    try {
      const r = await api.warSearch(f)
      setRows(r.items || [])
      setTotal(r.total || 0)
    } catch (e) {
      flash(false, e.message)
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    load(filter)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filter.ft_PageIndex, filter.ft_PageSize])

  const warrantyExport = useMemo(() => ({
    title: 'Báo cáo Bảo hành Đại lý & Nhà phân phối',
    fileNameBase: 'MiniService-BaoCaoBaoHanh',
    onExportExcel: () => downloadExportFile('/export/warranty.xlsx', {
      dealerCode: filter.dealerCode,
      plateNo: filter.plateNo,
      frameNo: filter.frameNo
    }, 'BaoCaoBaoHanh.xlsx'),
    onExportPdf: () => exportTablePdf({
      title: 'Danh sách Báo cáo Bảo hành',
      sheetName: 'BaoCaoBaoHanh',
      fileName: 'BaoCaoBaoHanh',
      columns: ['ID', 'Số BCBH', 'Số RO', 'Biển số', 'Số khung (VIN)', 'Loại BH', 'Tổng tiền', 'Trạng thái'],
      rows: rows.map(r => [
        r.rowID,
        r.rowNo || '',
        r.roNo || '',
        r.plateNo || '',
        r.frameNo || '',
        r.rowTypeName || r.rowTypeCode || '',
        r.totalAmount ?? 0,
        warStatusLabel(r.warrantyStatus)
      ])
    })
  }), [filter.dealerCode, filter.plateNo, filter.frameNo, rows])
  useVinaPageExport(warrantyExport, [warrantyExport])

  return (
    <div>
      <div className="card">
        <div className="card-header">
          <div>
            <h2 className="card-title">Báo cáo Bảo hành Đại lý &amp; Nhà phân phối</h2>
            <div className="muted">Nhấp mã BCBH, nút Xem chi tiết hoặc nhấp đúp dòng để mở Không gian Bảo hành Toàn trang 5-Tab</div>
          </div>
          <div className="row">
            <button type="button" className="btn sm" onClick={() => navigate('/warranty/new')}>
              + Lập Báo cáo Bảo hành
            </button>
          </div>
        </div>

        <Flash msg={msg} onClose={() => setMsg(null)} />

        <div className="filter-bar">
          <div className="f-item" style={{ minWidth: 185 }}><PickerField label="Đại lý" type="dealer" value={filter.dealerCode} onChange={v => setFilter({ ...filter, dealerCode: v })} /></div>
          <div className="f-item"><label>Biển số</label><input value={filter.plateNo} onChange={e => setFilter({ ...filter, plateNo: e.target.value })} placeholder="30A-..." /></div>
          <div className="f-item"><label>Số khung (VIN)</label><input value={filter.frameNo} onChange={e => setFilter({ ...filter, frameNo: e.target.value })} placeholder="VIN..." /></div>
          <button type="button" className="btn sm" onClick={() => { const nf = { ...filter, ft_PageIndex: 0 }; setFilter(nf); load(nf) }}>Tìm kiếm</button>
          <button type="button" className="btn gray sm" onClick={() => { const nf = { dealerCode: '', frameNo: '', plateNo: '', ft_PageIndex: 0, ft_PageSize: 15 }; setFilter(nf); load(nf) }}>Làm mới</button>
        </div>

        <div className="table-wrap" data-no-row-detail="true">
          <table>
            <thead>
              <tr>
                <th>ID</th>
                <th>Số BCBH</th>
                <th>Số RO / Biển số</th>
                <th>Loại BH</th>
                <th className="right">Tổng tiền</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              {loading && <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Đang tải...</td></tr>}
              {!loading && rows.length === 0 && <tr><td colSpan={7} className="center muted" style={{ padding: 18 }}>Chưa có báo cáo bảo hành.</td></tr>}
              {!loading && rows.map(r => (
                <tr
                  key={r.rowID}
                  className="clickable"
                  data-no-row-detail="true"
                  onDoubleClick={() => navigate(`/warranty/${r.rowID}`)}
                  title="Nhấp đúp để mở Báo cáo Bảo hành toàn trang"
                >
                  <td className="mono">{r.rowID}</td>
                  <td className="mono">
                    <Link
                      to={`/warranty/${r.rowID}`}
                      className="msv-code-link"
                      onClick={e => e.stopPropagation()}
                    >
                      <b>{r.rowNo}</b>
                    </Link>
                  </td>
                  <td>{r.roNo} · <span className="mono">{r.plateNo}</span></td>
                  <td>{r.rowTypeName || r.rowTypeCode}</td>
                  <td className="right mono"><b>{fmtMoney(r.totalAmount)}</b></td>
                  <td><StatusBadge value={r.warrantyStatus} text={warStatusLabel(r.warrantyStatus)} /></td>
                  <td>
                    <button
                      type="button"
                      className="btn ghost xs"
                      onClick={e => { e.stopPropagation(); navigate(`/warranty/${r.rowID}`) }}
                    >
                      Xem chi tiết
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pager
          page={filter.ft_PageIndex + 1}
          pageSize={filter.ft_PageSize}
          total={total}
          onPage={p => setFilter({ ...filter, ft_PageIndex: p - 1 })}
          onPageSize={s => setFilter({ ...filter, ft_PageIndex: 0, ft_PageSize: s })}
        />
      </div>
    </div>
  )
}
