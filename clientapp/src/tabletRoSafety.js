// The tablet queue returns the canonical RO number AND the internal ID. Never use one in place of the other.
const stages = new Set(['CRE','PRT','W4P','HPA','HRO','INGA','RPRD','CEND','PAID','FNS','REJ','NORE'])
const allowedTabletStages = new Set(['HPA','HRO','INGA','RPRD','CEND'])
const locked = new Set(['FNS','REJ'])
export const normalizeDealer = value => typeof value === 'string' ? value.trim().toUpperCase() : ''
// Session's dealerCode may be derived from the tenant DISPLAY slug by App.jsx.
// Never use it as the canonical scope for this queue; the signed server response supplies that.
export const tabletSessionKey = session => JSON.stringify([
  session?.authenticated === true, session?.userId || '', session?.tenant || '', session?.email || '',
  Array.isArray(session?.roles) ? [...session.roles].sort() : []
])
export function tabletQueueScope(result,session) {
  const scope=result?.raw?.scope
  if(!scope || typeof session?.userId!=='string' || !session.userId || scope.userId!==session.userId ||
      typeof scope.orgId!=='string' || !/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(scope.orgId) ||
      (scope.tenant ?? 'VinaCore') !== (session.tenant ?? 'VinaCore') ||
      (scope.dealerCode!==null && (typeof scope.dealerCode!=='string' || !scope.dealerCode || normalizeDealer(scope.dealerCode)!==scope.dealerCode))) return null
  return {dealerCode:scope.dealerCode,userId:scope.userId,orgId:scope.orgId,tenant:scope.tenant??'VinaCore'}
}
export function sameTabletScope(left,right,session) {
  const a=tabletQueueScope(left,session),b=tabletQueueScope(right,session)
  return !!a && !!b && a.dealerCode===b.dealerCode && a.userId===b.userId && a.orgId===b.orgId && a.tenant===b.tenant
}
export function canonicalRoIdentity(row) {
  const roID = row?.roID, roNo = row?.roNo, dealerCode = normalizeDealer(row?.dealerCode)
  if (!Number.isSafeInteger(roID) || roID <= 0 || typeof roNo !== 'string' || !roNo ||
      roNo !== roNo.trim() || roNo === '.' || roNo === '..' || /[\u0000-\u001f\u007f]/.test(roNo) || !dealerCode || dealerCode === 'ALL') return null
  return {roID, roNo, dealerCode}
}
export function sameRo(a, b) {
  const x = canonicalRoIdentity(a), y = canonicalRoIdentity(b)
  return !!x && !!y && x.roID === y.roID && x.roNo === y.roNo && x.dealerCode === y.dealerCode
}
export function tabletRoMutationRequest(suffix, body) {
  const identity = canonicalRoIdentity(body)
  if (!identity || !['pause-flag','status','stock-requisition'].includes(suffix)) throw new Error('Thiếu định danh lệnh sửa chữa hoặc đại lý. Hãy tải lại danh sách.')
  return {
    path: '/tablet-ro/' + encodeURIComponent(identity.roNo) + '/' + suffix,
    body: {...body, ...identity, expectedRoId: identity.roID}
  }
}
export function tabletQueueParams(session, query) {
  return {
    dealerCode: '',  // no dealer filter UI; the server uses the authenticated dealer
    keyword: query.keyword.trim(),
    status: query.status,
    ft_PageIndex: query.page - 1,
    ft_PageSize: query.pageSize
  }
}
// Validate the real envelope; extractList alone can turn malformed responses into an empty result.
export function validTabletQueue(result, params, session) {
  const d = result?.raw?.data, scope = tabletQueueScope(result,session)
  if (!scope || result?.raw?.ok !== true || !d || !Array.isArray(d.items) ||
      !Number.isSafeInteger(d.itemCount) || d.itemCount < 0 ||
      d.pageIndex !== params.ft_PageIndex || d.pageSize !== params.ft_PageSize ||
      d.pageCount !== Math.ceil(d.itemCount / d.pageSize) ||
      d.items.length > d.pageSize || d.items.length > d.itemCount) return false
  const ids = new Set(), names = new Set()
  for (const row of d.items) {
    if (!Number.isSafeInteger(row?.roID) || row.roID <= 0 || typeof row.roNo !== 'string' || !row.roNo ||
        ids.has(row.roID) || names.has(row.roNo) || !stages.has(row.status) || !Array.isArray(row.nextStatus) || row.nextStatus.some(s=>!s || !allowedTabletStages.has(s.code))) return false
    if (scope.dealerCode!==null && normalizeDealer(row.dealerCode) !== scope.dealerCode) return false
    if (params.status && row.status !== params.status) return false
    ids.add(row.roID); names.add(row.roNo)
  }
  return true
}
export function makeTabletCommand(row, kind, target) {
  const identity = canonicalRoIdentity(row)
  if (!identity || !stages.has(row.status) || !['0','1'].includes(row.flagPause) || locked.has(row.status)) return null
  const base = { identity, status: row.status, flagPause: row.flagPause, kind }
  if (kind === 'pause') {
    const next = row.flagPause === '1' ? '0' : '1'
    return { ...base, target: next, label: next === '1' ? 'Tạm dừng RO' : 'Tiếp tục RO' }
  }
  if (kind === 'stage') {
    const found = row.nextStatus?.find(s => s?.code === target)
    return allowedTabletStages.has(target) && found
      ? { ...base, target, label: found.name || target } : null
  }
  if (kind === 'requisition') return { ...base, target: '', label: 'Yêu cầu xuất kho' }
  return null
}
export function commandMatchesRow(command, row) {
  if (!command || !sameRo(command.identity,row) || command.status !== row.status || command.flagPause !== row.flagPause) return false
  const next = makeTabletCommand(row,command.kind,command.target)
  return !!next && next.target === command.target
}

// In-memory only: survive a route change, not a full page reload, never persist customer records.
const uncertain = new Map()
const uncertaintyKey = (identity,scope) => {
  const x=canonicalRoIdentity(identity)
  return x&&scope ? JSON.stringify([scope.userId,scope.orgId,scope.tenant,x.dealerCode,x.roID,x.roNo]) : ''
}
export function rememberUncertain(command,scope) {
  const key=uncertaintyKey(command.identity,scope)
  if(key) uncertain.set(key,{identity:command.identity,kind:command.kind,target:command.target})
}
export function uncertainFor(row,scope) {
  return uncertain.get(uncertaintyKey(row,scope))
}
export function clearUncertain(row,scope) {
  uncertain.delete(uncertaintyKey(row,scope))
}
export function reconciliationOrders(result,identity) {
  const id=canonicalRoIdentity(identity), items=result?.data?.lst_Ser_Inv_StockOutOrder
  if(!id || result?.ok!==true || !Array.isArray(items)) return null
  const out=[]
  for(const item of items){
    const roID=item?.roid??item?.roID??item?.ROID
    const roNo=item?.roNo??item?.rono??item?.RONo
    if(roID!==id.roID || roNo!==id.roNo || normalizeDealer(item.dealerCode)!==id.dealerCode ||
       typeof item.stockOutOrderNo!=='string' || !item.stockOutOrderNo || typeof item.status!=='string') return null
    out.push({number:item.stockOutOrderNo,status:item.status})
  }
  // This is the actual PartStock.OpenRequests criterion, not a guessed status label.
  return {orders:out,open:out.filter(x=>x.status!=='3' && x.status!=='7')}
}
