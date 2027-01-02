// Appointment reads retain the native query, record and local session presentation boundaries.
export const appointmentFilters = () => ({ appNo: '', plateNo: '', cusName: '', appStatus: '' })
export const appointmentQuery = (draft, page = 0, size = 15) => ({
  appNo: draft.appNo, plateNo: draft.plateNo, cusName: draft.cusName, appStatus: draft.appStatus,
  ft_PageIndex: page, ft_PageSize: size
})
const nonblank = v => typeof v === 'string' && v.trim().length > 0
export function appointmentSessionIdentity(s) {
  if (s?.authenticated !== true || (!nonblank(s.userId) && !nonblank(s.email))) return null
  const sorted = v => Array.isArray(v) ? [...v].map(String).sort() : []
  return JSON.stringify([s.userId ?? null, s.email ?? null, s.name ?? null, s.tenant ?? null,
    s.dealerCode ?? null, s.orgId ?? null, sorted(s.roles), sorted(s.appAccess)])
}
export function appointmentStorageInvalidates(owner, newValue) {
  let incoming = null
  try { incoming = appointmentSessionIdentity(JSON.parse(newValue)) } catch {}
  return owner === null || incoming !== owner
}
export function appointmentId(value) {
  const text = String(value ?? '')
  const id = Number(text)
  return /^[1-9]\d*$/.test(text) && Number.isSafeInteger(id) && id <= 2147483647 ? id : null
}
const finiteNumber = v => typeof v === 'number' && Number.isFinite(v)
const nativeId = v => typeof v === 'number' && appointmentId(v) !== null
const nullableText = v => v == null || typeof v === 'string'
const textFields = (o, fields) => fields.every(k => nullableText(o[k]))
const displayFields = ['plateNo','cusName','appDateTimeFrom','appTimeFrom','cavityName','cavityID','appTypeName','appTypeCode']
const rowShape = row => nativeId(row?.appId) && nonblank(row.appNo) && typeof row.appStatus === 'string' && textFields(row, displayFields)

export function appointmentDetailMatches(data, id) {
  const header = data?.ser_App, expected = appointmentId(id)
  const services = data?.lst_Ser_AppServiceItems, parts = data?.lst_Ser_AppPartItems
  if (expected === null || !rowShape(header) || header.appId !== expected ||
      !nativeId(header.cusID) || !nativeId(header.carID) || (header.roID != null && !nativeId(header.roID)) ||
      !textFields(header, ['cusTel','cusMobile','modelName','frameNo','cvdvCode','cusRequest','roNo']) ||
      !Array.isArray(services) || !Array.isArray(parts)) return false
  if (!services.every(s => nativeId(s?.itemID) && s.appId === expected && typeof s.serID === 'string' &&
      finiteNumber(s.stdManHour) && textFields(s, ['serCode','serName']))) return false
  if (!parts.every(p => nativeId(p?.id) && p.appId === expected && nativeId(p.partID) &&
      finiteNumber(p.inventoryQuantity) && finiteNumber(p.quantity) && p.quantity > 0 && finiteNumber(p.need) &&
      textFields(p, ['partCode','vieName']))) return false
  return new Set(services.map(s => s.itemID)).size === services.length && new Set(parts.map(p => p.id)).size === parts.length
}
export function appointmentPageResult(response, query) {
  const raw = response?.raw
  const items = raw?.items ?? raw?.Items
  const total = raw?.itemCount ?? raw?.ItemCount
  const page = raw?.pageIndex ?? raw?.PageIndex
  const size = raw?.pageSize ?? raw?.PageSize
  if (!Array.isArray(items) || !Number.isSafeInteger(total) || total < items.length
      || page !== query.ft_PageIndex || size !== query.ft_PageSize || items.length > size
      || !items.every(rowShape) || new Set(items.map(row => row.appId)).size !== items.length) {
    throw new Error('Máy chủ chưa trả về danh sách lịch hẹn hợp lệ.')
  }
  return { rows: items, total }
}
