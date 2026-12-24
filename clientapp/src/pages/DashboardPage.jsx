/**
 * DashboardPage.jsx — Bảng điều hành xưởng: cảnh sáu cầu nâng (mỗi cầu một khâu, số thật) đứng yên một bên,
 * bên kia là việc cần làm ngay, doanh thu 12 tháng và lệnh mới nhất. Mỗi phần tự tải và tự báo lỗi.
 */
import React, { useCallback, useEffect, useMemo, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, fmtMoney, fmtNum, getSession, roStatusLabel } from '../api'
import { PickerField } from '../components/UiKit'
import { VinaScene } from '../scene/VinaScene'
import './dashboard.css'

const loadScene = () => import('../scene/workshop.js')
const STAGE_LABELS = ['Chờ duyệt giá', 'Chờ phụ tùng', 'Chờ vào xưởng', 'Đang sửa', 'Chờ kiểm tra', 'Chờ giao xe']
const TONES = { CRE: 'wait', PRT: 'wait', W4P: 'wait', HPA: 'wait', HRO: 'wait', INGA: 'fix', RPRD: 'check', CEND: 'check', PAID: 'done', FNS: 'done' }

/** Việc kế tiếp để xe trễ hẹn ra khỏi xưởng. */
const NEXT = { CRE: 'Gửi báo giá', PRT: 'Chốt báo giá', W4P: 'Giục phụ tùng', HPA: 'Lập lệnh sửa', HRO: 'Đưa xe vào xưởng', INGA: 'Sửa xong xe', RPRD: 'Kiểm tra xe', CEND: 'Thu tiền', PAID: 'Giao xe' }

/** Tải một phần của trang; giữ số cũ khi tải lại, lỗi thì báo tại chỗ. */
function usePart(fn, deps) {
  const [st, setSt] = useState({ data: null, err: '', busy: true })
  // eslint-disable-next-line react-hooks/exhaustive-deps
  const load = useCallback(() => {
    let live = true
    setSt(s => ({ ...s, err: '', busy: true }))
    fn().then(data => live && setSt({ data, err: '', busy: false }), e => live && setSt({ data: null, err: e.message || 'Không tải được dữ liệu.', busy: false }))
    return () => { live = false }
  }, deps)
  useEffect(load, [load])
  return { ...st, reload: load }
}

function Part({ part, lines = 3, children }) {
  if (part.err) return <div className="wd-err" role="alert"><p>Chưa tải được phần này. {part.err}</p><button type="button" onClick={part.reload}>Thử lại</button></div>
  if (!part.data) return <div className="wd-wait" role="status" aria-label="Đang tải">{Array.from({ length: lines }, (_, i) => <i key={i} />)}</div>
  return children(part.data)
}

const ago = d => {
  const h = Math.max(0, (Date.now() - new Date(d)) / 36e5)
  return h < 1 ? 'dưới 1 giờ' : h < 24 ? `${Math.floor(h)} giờ` : `${Math.floor(h / 24)} ngày`
}
const short = v => v >= 1e9 ? `${(v / 1e9).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} tỷ` : v >= 1e6 ? `${(v / 1e6).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} tr` : fmtNum(v)
/** Mốc trên của trục theo bước 1-2-5. */
const niceTop = v => { const p = 10 ** Math.floor(Math.log10(v)); return [1, 2, 5, 10].map(k => k * p).find(k => k >= v) }

function MonthBars({ rows }) {
  const now = new Date().getMonth()
  const [on, setOn] = useState(now)
  const max = Math.max(...rows.map(r => Number(r.totalAmount) || 0))
  if (!max) return <p className="wd-none">Năm nay chưa có lệnh nào quyết toán.</p>
  const top = niceTop(max)
  const cur = rows[on]
  return (
    <figure className="wd-chart">
      <figcaption>Tháng {on + 1}: <strong>{fmtMoney(cur.totalAmount)}</strong>, {fmtNum(cur.qtyROFinished)} xe xong</figcaption>
      <div className="wd-plot" onPointerLeave={() => setOn(now)}>
        {[1, 0.5].map(k => <span key={k} className="wd-tick" style={{ bottom: `${k * 100}%` }}>{short(top * k)}</span>)}
        <ol>
          {rows.map((r, i) => (
            <li key={i} className={i === on ? 'is-on' : ''}>
              <button type="button" aria-label={`Tháng ${i + 1}: ${fmtMoney(r.totalAmount)}, ${fmtNum(r.qtyROFinished)} xe xong`} onPointerEnter={() => setOn(i)} onFocus={() => setOn(i)} onClick={() => setOn(i)}>
                <i style={{ height: `${Math.max(Number(r.totalAmount) > 0 ? 1.2 : 0, (Number(r.totalAmount) / top) * 100)}%` }} />
              </button>
              <span>{i + 1}</span>
            </li>
          ))}
        </ol>
      </div>
    </figure>
  )
}

export default function DashboardPage() {
  const navigate = useNavigate()
  const sess = getSession()
  const own = sess?.dealerCode && sess.dealerCode.toUpperCase() !== 'HTC' ? sess.dealerCode : ''
  const [dealer, setDealer] = useState('')
  const [code, setCode] = useState('')
  useEffect(() => { const t = setTimeout(() => setCode(dealer.trim()), 400); return () => clearTimeout(t) }, [dealer])

  const shop = usePart(() => api.dashboardWorkshop(code).then(r => r.data), [code])
  const year = usePart(() => api.dashboardCanonical(code).then(r => r.data), [code])
  const newest = usePart(() => api.roSearch({ dealerCode: code, ft_PageIndex: 0, ft_PageSize: 8 }).then(r => r.items), [code])

  const stages = shop.data?.stages
  const scene = useMemo(() => (stages || []).map(s => ({ count: s.count, plate: s.oldest?.plateNo })), [stages])
  const items = STAGE_LABELS.map((label, i) => {
    const s = stages?.[i]
    return { label, note: !s ? 'chưa có số liệu' : s.count ? `${fmtNum(s.count)} xe${s.oldest ? `, lâu nhất ${s.oldest.plateNo || s.oldest.roNo}` : ''}` : 'không có xe' }
  })
  const openStage = i => navigate(`/repair-orders${stages?.[i] ? `?status=${stages[i].codes}` : ''}`)
  const n = i => stages?.[i]?.count || 0
  const month = year.data?.list_Dashboard?.find(x => x.type === 'MONTH')

  return (
    <div className="wd" data-dash="cot-dung">
      <section className="wd-shop">
        <VinaScene load={loadScene} data={scene} items={items} onPick={openStage} label="Xe trong xưởng theo khâu" />
        <ul className="wd-plain">
          {STAGE_LABELS.map((l, i) => <li key={l}><strong>{stages ? fmtNum(n(i)) : '...'}</strong> {l}</li>)}
        </ul>
      </section>

      <div className="wd-main">
        <header className="wd-hero">
          <h1>Lệnh đang sửa</h1>
          <Part part={shop} lines={2}>{() => (
            <>
              <p className="wd-big">{fmtNum(n(3))}</p>
              <p className="wd-line">
                {n(1) > 0 ? `${fmtNum(n(1))} xe chờ phụ tùng, ` : 'Không xe nào chờ phụ tùng, '}
                {n(5) > 0 ? `${fmtNum(n(5))} xe chờ giao.` : 'không xe nào chờ giao.'}
                {month && (month.totalAmount > 0 ? ` Tháng này thu ${fmtMoney(month.totalAmount)}.` : ' Tháng này chưa thu lệnh nào.')}
              </p>
            </>
          )}</Part>
          <div className="wd-go">
            <Link className="wd-btn" to="/repair-orders/new">Tiếp nhận xe</Link>
            <Link className="wd-text" to="/appointments">Lịch hẹn</Link>
          </div>
          {!own && <div className="wd-dealer"><PickerField label="Đại lý" type="dealer" value={dealer} onChange={setDealer} placeholder="Tất cả đại lý" /></div>}
        </header>

        <section>
          <h2>Cần làm ngay</h2>
          <Part part={shop} lines={5}>{d => {
            const seen = new Set(d.late.items.map(r => r.id))
            const wait = d.waitPart.items.filter(r => !seen.has(r.id))
            if (!d.late.count && !d.waitPart.count && !d.lowStock.count) return <p className="wd-none">Không có lệnh trễ hẹn, không thiếu phụ tùng.</p>
            return (
              <ul className="wd-todo">
                {d.late.items.map(r => <li key={r.id}><Link to={`/repair-orders/${r.id}`}><b>{r.plateNo || r.roNo}</b><span><strong>{NEXT[r.status] || 'Xem lệnh'}.</strong> {r.cusName}, {roStatusLabel(r.status).toLowerCase()}</span><em className="is-late">Trễ {ago(r.expectedDelivery)}</em></Link></li>)}
                {wait.map(r => <li key={r.id}><Link to={`/repair-orders/${r.id}`}><b>{r.plateNo || r.roNo}</b><span><strong>Giục phụ tùng.</strong> {r.cusName}, vào xưởng {ago(r.checkInDate)} trước</span><em className="is-wait">Chờ phụ tùng</em></Link></li>)}
                {d.lowStock.items.map(p => <li key={`p${p.id}`}><Link to="/inventory-stock"><b>{p.name}</b><span><strong>Đặt thêm.</strong> {p.code}, mức tối thiểu {fmtNum(p.minStock)} {p.unit}</span><em className={p.onHand > 0 ? 'is-wait' : 'is-late'}>{p.onHand > 0 ? `Còn ${fmtNum(p.onHand)} ${p.unit}` : 'Hết hàng'}</em></Link></li>)}
              </ul>
            )
          }}</Part>
          {shop.data && (
            <p className="wd-more">
              {shop.data.late.count > shop.data.late.items.length && <Link to="/repair-orders">Cả {fmtNum(shop.data.late.count)} lệnh trễ hẹn</Link>}
              {shop.data.waitPart.count > shop.data.waitPart.items.length && <Link to="/repair-orders?status=W4P">Cả {fmtNum(shop.data.waitPart.count)} xe chờ phụ tùng</Link>}
              {shop.data.lowStock.count > shop.data.lowStock.items.length && <Link to="/inventory-stock">Cả {fmtNum(shop.data.lowStock.count)} phụ tùng sắp hết</Link>}
            </p>
          )}
        </section>

        <section>
          <h2>Doanh thu năm {new Date().getFullYear()}</h2>
          <Part part={year} lines={4}>{d => <MonthBars rows={d.list_Dashboard_Month || []} />}</Part>
        </section>

        <section>
          <h2>Lệnh mới nhất</h2>
          <Part part={newest} lines={6}>{rows => rows.length === 0 ? <p className="wd-none">Chưa có lệnh sửa chữa nào.</p> : (
            <ul className="wd-new">
              {rows.map(r => <li key={r.roID}><Link to={`/repair-orders/${r.roID}`}><b>{r.plateNo || r.roNo}</b><span>{r.cusName}</span><em className={`is-${TONES[r.status] || 'off'}`}>{roStatusLabel(r.status, r.statusName)}</em><strong>{fmtMoney(r.totalAfterVat)}</strong></Link></li>)}
            </ul>
          )}</Part>
          <p className="wd-more"><Link to="/repair-orders">Tất cả lệnh sửa chữa</Link></p>
        </section>
      </div>
    </div>
  )
}
