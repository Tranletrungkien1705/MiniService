import { ServicePending } from '../components/serviceMotion.jsx'
import React, { useEffect, useRef, useState } from 'react'
import { ArrowRight, Building2, ChevronRight, ClipboardList, PackageCheck, Pause, Play, RefreshCw, Search, ShieldCheck, Wrench, X } from 'lucide-react'
import { fmtDateTime, fmtMoney } from '../api'
import { Flash, Modal, Pager } from '../components/UiKit'
import { canonicalRoIdentity, makeTabletCommand, uncertainFor } from '../tabletRoSafety.js'

// Selection is read-only and keyed to the current scope + exact identity. No command holds this presentation state.
const exactRow = (a,b) => a?.roID===b?.roID && a?.roNo===b?.roNo && a?.dealerCode===b?.dealerCode
const compactQuery = '(max-width: 1099px)'
const empty = {keyword:'',status:''}
const stageOptions = [ ['', 'Tất cả trạng thái'], ['CRE','Mới tạo (CRE)'], ['HRO','Lệnh SC (HRO)'], ['INGA','Đang sửa (INGA)'], ['RPRD','Sửa xong (RPRD)'], ['CEND','KCS xong (CEND)'], ['PAID','Đã thanh toán (PAID)'], ['FNS','Hoàn tất (FNS)'] ]
const statusTone = row => row.status==='REJ'?'stop':row.flagPause==='1'?'wait':['FNS','PAID'].includes(row.status)?'done':row.status==='INGA'?'active':'neutral'
const shown = value => value==null || value==='' ? '—' : String(value)
function RowStatus({row}) {
  return <span className="msw-stage" data-tone={statusTone(row)}><i aria-hidden="true"/>{row.statusName || row.status}</span>
}
function Inspector({row, ready, enabled, canonicalScope, stageDraft, onStage, onCommand, onInspectUncertain}) {
  const unresolved=uncertainFor(row,canonicalScope)
  const locked=!!unresolved || !enabled || !canonicalRoIdentity(row) || ['FNS','REJ'].includes(row.status) || !['0','1'].includes(row.flagPause)
  const isPaused=row.flagPause==='1'
  const fields=[['Biển số',row.plateNo],['Model',row.modelName],['VIN / số khung',row.frameNo],['Khách hàng',row.cusName],['Cố vấn dịch vụ',row.serviceAdvisor],['Kỹ thuật viên',row.technician],['Vào xưởng',fmtDateTime(row.intakeAt)],['Dự kiến giao',fmtDateTime(row.expectedDelivery)]]
  return <div className="msw-inspector-content" data-current={ready}>
    <div className="msw-inspector-title">
      <span className="msw-inspector-glyph"><Wrench size={23} aria-hidden="true"/></span>
      <div><h3>{row.roNo}</h3><p>{shown(row.plateNo)}{row.modelName ? ' · '+row.modelName : ''}</p><small>{shown(row.dealerCode)} · ID {row.roID}</small></div>
    </div>
    <div className="msw-inspector-state"><RowStatus row={row}/><span className="msw-stage-code">{row.status}</span><span className="msw-pause" data-paused={isPaused}>{row.flagPause==='1'?'Tạm dừng (1)':row.flagPause==='0'?'Vận hành (0)':'Chưa rõ tạm dừng'}</span></div>
    <section className="msw-controls" aria-label={'Thao tác RO '+row.roNo}>
      <h4>Điều khiển lệnh</h4>
      {unresolved && <div className="msw-uncertain"><p>Chưa rõ kết quả lần gửi trước. Không tự gửi lại.</p><button type="button" className="msw-btn" disabled={!enabled} onClick={()=>onInspectUncertain(row)}><ShieldCheck size={17} aria-hidden="true"/> Kiểm tra kết quả</button></div>}
      <div className="msw-action-pair">
        <button type="button" className="msw-btn msw-pause-btn" disabled={locked} onClick={()=>onCommand(row,'pause')}>{isPaused?<Play size={17} aria-hidden="true"/>:<Pause size={17} aria-hidden="true"/>}{isPaused?'Tiếp tục RO':'Tạm dừng RO'}</button>
        <button type="button" className="msw-btn" disabled={locked} onClick={()=>onCommand(row,'requisition')}><PackageCheck size={17} aria-hidden="true"/>YC Xuất kho</button>
      </div>
      <label className="msw-stage-label">Bước tiếp theo
        <select aria-label={'Chuyển trạng thái '+row.roNo} value={stageDraft[row.roID]||''} disabled={locked || !row.nextStatus?.length} onChange={e=>onStage(row.roID,e.target.value)}>
          <option value="">{row.nextStatus?.length?'Chọn bước…':'Không có bước được phép'}</option>
          {(row.nextStatus||[]).map(s=><option key={s.code} value={s.code}>{s.name} ({s.code})</option>)}
        </select>
      </label>
      <button type="button" className="msw-btn msw-primary msw-stage-submit" disabled={locked || !makeTabletCommand(row,'stage',stageDraft[row.roID])} onClick={()=>onCommand(row,'stage',stageDraft[row.roID])}>Chuyển bước <ArrowRight size={17} aria-hidden="true"/></button>
      <p className="msw-hint">{['FNS','REJ'].includes(row.status)?'Lệnh đã kết thúc; không còn thao tác Tablet.':'Chọn bước chỉ để xem xét; máy chủ chỉ nhận yêu cầu sau xác nhận.'}</p>
    </section>
    <dl className="msw-facts">
      {fields.map(([label,value])=><div key={label}><dt>{label}</dt><dd>{shown(value)}</dd></div>)}
      <div className="msw-money"><dt>Tổng tiền sau VAT</dt><dd>{fmtMoney(row.totalAfterVat)}</dd></div>
    </dl>
  </div>
}

export default function WorkshopTabletWorkspace({scopeKey,canonicalScope,phase,error,rows,total,page,pageSize,filters,onFilters,onApply,onRetry,onPage,onPageSize,ready,draftMatches,enabled,posting,allowSelect,stageDraft,onStage,onCommand,onInspectUncertain,commandActive,message,onDismissMessage}) {
  const [selection,setSelection]=useState(null)
  const [compact,setCompact]=useState(()=>window.matchMedia(compactQuery).matches)
  const listRef=useRef(null), opener=useRef(null), inspectorRef=useRef(null)
  const selectionScope=JSON.stringify([scopeKey,canonicalScope?.dealerCode,canonicalScope?.userId,canonicalScope?.tenant,canonicalScope?.orgId])
  useEffect(()=>{const mq=window.matchMedia(compactQuery);const change=()=>setCompact(mq.matches);mq.addEventListener('change',change);return()=>mq.removeEventListener('change',change)},[])
  // A changed applied filter/page/session immediately invalidates selection; a same-scope refresh keeps its identity.
  useEffect(()=>{if(selection&&selection.scopeKey!==selectionScope){setSelection(null);requestAnimationFrame(()=>{if(document.activeElement===document.body)document.querySelector('.msw-search input')?.focus({preventScroll:true})})}},[selectionScope])
  const scopedSelection=selection?.scopeKey===selectionScope?selection:null
  const current=scopedSelection&&rows.find(r=>exactRow(r,scopedSelection))
  const canSelect=ready && draftMatches && !posting
  const visible=current&&ready&&draftMatches?current:null
  const select=(row,event)=>{if(!canSelect||!allowSelect())return;opener.current=event.currentTarget;setSelection({scopeKey:selectionScope,roID:row.roID,roNo:row.roNo,dealerCode:row.dealerCode});if(!compact&&event.detail===0)requestAnimationFrame(()=>inspectorRef.current?.focus({preventScroll:true}))}
  const close=()=>{setSelection(null);requestAnimationFrame(()=>{if(opener.current?.isConnected&&!opener.current.disabled)opener.current.focus({preventScroll:true})})}
  const listKey=e=>{
    if(!['ArrowDown','ArrowUp','Home','End'].includes(e.key)||!e.target.matches('button.msw-row'))return
    const btns=[...listRef.current.querySelectorAll('button.msw-row:not(:disabled)')],at=btns.indexOf(e.target)
    const next=e.key==='Home'?0:e.key==='End'?btns.length-1:Math.min(btns.length-1,Math.max(0,at+(e.key==='ArrowDown'?1:-1)))
    if(btns[next]){e.preventDefault();btns[next].focus()}
  }
  const stateText=phase==='pending'?(rows.length?'Đang kiểm tra lại dữ liệu; thao tác tạm khóa.':'Đang tải danh sách RO…'):phase==='error'?'Chưa tải được danh sách RO. '+(error||'')+(rows.length?' Dữ liệu trước đó chỉ để đối chiếu; thao tác bị khóa.':''):!draftMatches?'Bộ lọc chưa áp dụng; tạm khóa thao tác và xuất.':posting?'Đang kiểm tra hoặc xử lý yêu cầu…':'Danh sách hiện tại. Chọn một RO để xem chi tiết.'
  const scopeLabel=ready&&canonicalScope?canonicalScope.dealerCode||'Tất cả đại lý trong phạm vi':'Chưa xác minh phạm vi'
  // Keep an already-open compact inspector during command/review so the existing modal stack restores focus.
  // If the selection became stale while fetching, show only a placeholder and no fields/actions.
  const inspector=visible?<Inspector row={visible} ready={ready} enabled={enabled} canonicalScope={canonicalScope} stageDraft={stageDraft} onStage={onStage} onCommand={onCommand} onInspectUncertain={onInspectUncertain}/>:<div className="msw-inspector-empty"><ClipboardList size={31} aria-hidden="true"/><h3>{scopedSelection?'Đang đối chiếu lệnh':'Chọn một lệnh sửa chữa'}</h3><p>{scopedSelection?(ready?'Lệnh không còn trong kết quả hiện tại.':'Chưa có dữ liệu hiện tại để hiển thị.'):'Thông tin xe, trạng thái thật và bước xử lý được phép sẽ ở đây.'}</p></div>
  return <section className="msw-workspace" aria-label="Không gian điều hành xưởng" data-compact={compact} onKeyDown={e=>{if(e.key==='Escape'&&!compact&&!commandActive&&scopedSelection){e.preventDefault();close()}}}>
    <div className="msw-toolbar">
      <label className="msw-search"><span>Tìm lệnh</span><span className="msw-search-field"><Search size={17} aria-hidden="true"/><input aria-label="Tìm RO / Biển số / VIN / KH" value={filters.keyword} placeholder="Số RO, biển số, VIN, khách hàng…" onChange={e=>onFilters(f=>({...f,keyword:e.target.value}))} onKeyDown={e=>{if(e.key==='Enter'){e.preventDefault();onApply()}}}/></span></label>
      <label className="msw-filter"><span>Trạng thái RO</span><select aria-label="Trạng thái RO" value={filters.status} onChange={e=>onFilters(f=>({...f,status:e.target.value}))}>{stageOptions.map(([v,t])=><option key={v} value={v}>{t}</option>)}</select></label>
      <button type="button" className="msw-btn msw-primary" data-suite-action="read" onClick={()=>onApply()}>Lọc RO Tablet <ArrowRight size={16} aria-hidden="true"/></button>
      <button type="button" className="msw-btn msw-clear" data-suite-action="read" onClick={()=>{onFilters(empty);onApply(empty)}}><RefreshCw size={17} aria-hidden="true"/> Làm mới</button>
    </div>
    <div className="msw-readout">
      <div className="msw-scope"><Building2 size={18} aria-hidden="true"/><span><strong>{scopeLabel}</strong>{ready&&canonicalScope&&<small>{canonicalScope.tenant}</small>}</span></div>
      <div className="msw-count"><strong>{ready?total.toLocaleString('vi-VN'):'—'}</strong><span>lệnh theo bộ lọc<small>{ready?rows.length+' lệnh trên trang':'Chưa có số liệu hiện tại'}</small></span></div>
    </div>
    <div className="msw-feedback" data-phase={phase}>
      <div role={phase==='error'?'alert':'status'}><span>{stateText}</span>{phase==='error'&&<button type="button" className="msw-btn" onClick={onRetry}>Thử lại</button>}</div>
      {message&&<Flash msg={message} onClose={onDismissMessage}/>}
    </div>
    <div className="msw-split">
      <div className="msw-queue">
        <div className="msw-list-head"><span><ClipboardList size={17} aria-hidden="true"/> Lệnh sửa chữa</span><small>Chọn để xem và điều khiển</small></div>
        <ul className="msw-list" ref={listRef} onKeyDown={listKey} aria-label="Danh sách RO" aria-busy={phase==='pending'}>
          {!rows.length&&<li className="msw-list-empty">{phase==='pending'?<ServicePending compact announce={false} label="Đang tải danh sách…" />:phase==='error'?'Danh sách chưa sẵn sàng.':'Không có lệnh sửa chữa nào.'}</li>}
          {rows.map(row=>{const active=!!scopedSelection&&exactRow(row,scopedSelection);return <li key={row.roID} data-ro-id={row.roID}>
            <button type="button" className="msw-row" data-suite-action="inspect" aria-label={'Chi tiết RO '+row.roNo} aria-pressed={active} aria-controls={!compact?'msw-inspector':undefined} disabled={!canSelect} onClick={e=>select(row,e)}>
              <span className="msw-row-key"><strong>{row.roNo}</strong><small>{shown(row.dealerCode)} · {shown(row.plateNo)}</small></span>
              <span className="msw-row-person"><strong>{shown(row.cusName)}</strong><small>{row.serviceAdvisor||'Chưa có CVDV'}</small></span>
              <span className="msw-row-state"><RowStatus row={row}/>{row.flagPause==='1'&&<small>Tạm dừng</small>}{uncertainFor(row,canonicalScope)&&<small className="msw-review-flag">Cần đối chiếu</small>}</span>
              <ChevronRight size={18} className="msw-chevron" aria-hidden="true"/>
            </button>
          </li>})}
        </ul>
        <div className="msw-pager">{ready&&draftMatches&&!posting?<Pager page={page} pageSize={pageSize} total={total} onPage={onPage} onPageSize={onPageSize}/>:<span role="status">Chờ danh sách hiện tại để phân trang.</span>}</div>
      </div>
      {!compact&&<aside id="msw-inspector" ref={inspectorRef} tabIndex={-1} className="msw-inspector" aria-label="Chi tiết RO đã chọn">
        <div className="msw-inspect-head"><span>Chi tiết RO</span>{scopedSelection&&<button type="button" className="msw-icon" aria-label="Đóng chi tiết RO" onClick={close}><X size={18} aria-hidden="true"/></button>}</div>
        <div className="msw-inspect-scroll" key={scopedSelection?.roID||'empty'}>{inspector}</div>
      </aside>}
    </div>
    {compact&&scopedSelection&&<Modal size="msw-inspector-dialog" title="Chi tiết lệnh sửa chữa" onClose={commandActive||posting?()=>{}:close}>{inspector}</Modal>}
  </section>
}
