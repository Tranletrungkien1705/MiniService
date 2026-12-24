// Nhãn tiếng Việt, kiểu hiển thị và giá trị mặc định cho bộ lọc và cột của 52 báo cáo. Tra không phân biệt hoa thường.
import { addDaysIso, fmtDate, fmtNum, monthIso, todayIso } from '../api.js'

const LABELS = Object.fromEntries(`
md_districtcode|Mã quận/huyện
md_districtname|Tên quận/huyện
mp_provincecode|Mã tỉnh/thành phố
mp_provincename|Tên tỉnh/thành phố
mstd_dealercode|Mã đại lý tiêu chuẩn
mstd_dealername|Tên đại lý
ludtime|Cập nhật lúc
luby|Người cập nhật
receptionfno|Số phiếu tiếp nhận
srf_receptionfno|Số phiếu tiếp nhận
sc_cavityno|Mã khoang
sc_cavityname|Tên khoang
se_engineerno|Mã kỹ thuật viên
se_engineerid|ID kỹ thuật viên
se_engineername|Tên kỹ thuật viên
createdtime|Ngày giờ lập
createby|Người tạo
sextext|Giới tính
datebth|Ngày sinh nhật
macetype|Loại khảo sát
macetypetext|Tên loại khảo sát
msp_suppliercode|Mã nhà cung cấp
msp_suppliername|Tên nhà cung cấp
smpt_typename|Tên loại phụ tùng
mdf_deliveryformname|Hình thức giao hàng
minstock|Tồn tối thiểu
isactive|Hoạt động
freqused|Hay dùng
cusdebt|Công nợ khách
createdate|Ngày tạo
nodeid|Mã nút
partnercode|Mã đối tác
so_objectcode|Mã chức năng
so_objectname|Tên chức năng
so_servicecode|Mã dịch vụ
so_objecttype|Loại chức năng
so_flagexecmodal|Mở hộp thoại
so_flagactive|Chức năng hoạt động
su_username|Tên người dùng
stockoutorderno|Số lệnh xuất kho
ordercomplaintypename|Loại khiếu nại
createddatetime|Ngày giờ lập
mcmstd_modelcode|Mã model tiêu chuẩn
mcmstd_modelname|Tên model tiêu chuẩn
actualdeliverydate|Ngày giao xe
actualdeliverydatefrom|Giao xe từ ngày
actualdeliverydateto|Giao xe đến ngày
actualvalue|Thực đạt
address|Địa chỉ
advisorynumber|Số cố vấn dịch vụ
ageofexist|Số ngày tồn
allpartamount|Tổng doanh thu phụ tùng
amount|Thành tiền
amount_part|Tiền phụ tùng
amountfinal|Doanh thu
amountvat|Tiền thuế
approvedby|Người duyệt
approveddate|Ngày duyệt
areacode|Mã khu vực
areaname|Khu vực
assistant|Mã cố vấn
assistantname|Cố vấn dịch vụ
avf|Nhu cầu bình quân
bo|Lượng nợ đơn
bomcode|Mã định mức phụ tùng
cabinetpaintnumber|Số buồng sơn
camid|Chiến dịch
cammarketingno|Chương trình khuyến mại
caretype|Loại chăm sóc
carhyundaicount|Số xe Hyundai
carid|Mã xe
carorthercount|Số xe hãng khác
carperadviserday|Xe mỗi cố vấn mỗi ngày
carstatus|Tình trạng xe
cavitybpnumber|Số khoang sơn
cavitycoppernumber|Số khoang đồng
cavitymaintainnumber|Số khoang bảo dưỡng
cavitynumber|Tổng số khoang
cavityothernumber|Số khoang khác
cavityparkingnumber|Số khoang tiếp nhận
cavityqtyperengineerbdnscc|Khoang mỗi thợ sửa chữa
cavityronumber|Số khoang sửa chữa chung
checkincount|Số lần vào xưởng
checkindate|Ngày vào xưởng
checkindatefrom|Vào xưởng từ ngày
checkindateto|Vào xưởng đến ngày
chenhlech|Chênh lệch
chukidh|Chu kỳ đặt hàng (ngày)
claimlevel|Mức yêu cầu bảo hành
claimno|Số yêu cầu bảo hành
claimtype|Loại yêu cầu bảo hành
claimtypedetail|Chi tiết loại yêu cầu
clmrcptno|Số biên nhận yêu cầu
colorcode|Màu xe
columnf|Giá trị sử dụng
companyaddress|Địa chỉ công ty
companyname|Tên công ty
contaddress|Địa chỉ người liên hệ
contemail|Email người liên hệ
contfax|Fax người liên hệ
contmobile|Di động người liên hệ
contname|Người liên hệ
contsex|Giới tính người liên hệ
conttel|Điện thoại người liên hệ
cost|Giá vốn
countbddpercavitymaintain|Lượt bảo dưỡng mỗi khoang mỗi ngày
countbh|Số xe bảo hành
countcarservice|Lượt xe dịch vụ
countcus|Số khách
countprice|Số lần đổi giá
countscdpercavitycopper|Lượt đồng mỗi khoang mỗi ngày
countsccpercavityro|Lượt sửa chung mỗi khoang mỗi ngày
countscspercabinetpaint|Lượt sơn mỗi buồng mỗi ngày
countscspercavitybp|Lượt sơn mỗi khoang mỗi ngày
countvinban|Số xe đã bán
countvinconhanbh|Số xe còn hạn bảo hành
countworktime|Tổng giờ công tính tiền
countworktime_dbd|Giờ công bảo dưỡng
countworktime_scc|Giờ công sửa chữa chung
countworktime_scd|Giờ công đồng
countworktime_scs|Giờ công sơn
createdby|Người lập
createddate|Ngày lập
createdmonth|Tháng
creator|Mã cố vấn
creatorname|Cố vấn dịch vụ
currentkm|Số km hiện tại
currentservicedate|Lần làm dịch vụ gần nhất
cuscarframeno|Số khung
cuscarmodel|Dòng xe
cuscarplateno|Biển số xe
cusid|Mã khách
cusname|Khách hàng
cusphone|Điện thoại
cusphoneno|Điện thoại
cusrequest|Yêu cầu của khách
custypeid|Loại khách
datecount|Chưa quay lại sau
datein|Ngày nhập
datemonth|Tháng
datereport|Tháng báo cáo
dealer|Đại lý
dealercode|Đại lý
dealername|Tên đại lý
deb|Còn nợ
debitamount|Tiền nợ
deliverydate|Ngày bàn giao xe
deliverydatefrom|Bàn giao xe từ ngày
deliverydateto|Bàn giao xe đến ngày
districtcode|Mã quận huyện
districtname|Quận huyện
email|Email
employeenumber|Tổng số nhân viên
employmentrate|Tỷ lệ sử dụng giờ công (%)
engineno|Số máy
enginerbp|Số thợ đồng
enginernumber|Số thợ sửa chữa chung
engname|Tên tiếng Anh
errorcodecd|Mã lỗi hiện tượng
errorcodepn|Mã lỗi nguyên nhân
expensetype|Mã chi phí
expensetypename|Loại chi phí
expireddatewarranty|Hết hạn bảo hành
factor|Hệ số
finisheddate|Ngày hoàn tất
flagcheckend|Đã kiểm tra cuối
flagchosua|Chờ sửa
flagdangsua|Đang sửa
flagdatawh|Nguồn số liệu
flagfinished|Đã giao xe
flagreject|Tạm dừng, chờ phụ tùng
flagrepaired|Đã sửa xong
flagstockout|Loại chứng từ
frameno|Số khung
fromdate|Từ ngày
fromdatepaid|Thu tiền từ ngày
frommonth|Từ tháng
ghichu|Ghi chú
giaban|Giá bán
giachuan|Giá chuẩn
groupaddress|Địa chỉ nhóm khách
groupname|Nhóm khách
groupno|Mã nhóm khách
grouprname|Tổ sửa chữa
htcrowno|Số yêu cầu gửi Hãng
hyundai|Xe Hyundai
icc|Phân loại tồn kho
icc1|Phân loại tồn kho ban đầu
idpartser|Mã dòng
inquantity|Số lượng nhập
insamount|Bảo hiểm còn nợ
insno|Mã hãng bảo hiểm
insviename|Hãng bảo hiểm
ischosua|Chờ sửa
iscontact|Đã liên hệ được
isdagiaoxe|Đã giao xe
isdangsua|Đang sửa
isend|Đã kiểm tra cuối
iskhongdung|Không dùng dịch vụ
isnotcontact|Chưa liên hệ được
isroreject|Đã hủy
issuaxong|Đã sửa xong
isthanhtoanxong|Đã thanh toán
itemcode|Mã công việc, phụ tùng
itemname|Đối tượng
itemtype|Loại dòng
km|Số km
laborproductivity|Năng suất lao động (%)
listpricedate|Ngày áp dụng giá
location|Vị trí kho
locationid|Mã vị trí kho
locationname|Vị trí kho
logluby|Người sửa cuối
logludatetime|Lần sửa cuối
lt|Thời gian chờ hàng
mad|Nhu cầu bình quân tháng
maxdemand|Nhu cầu cao nhất
maxfpoint|Điểm dùng cao nhất
maxprice|Giá cao nhất
minprice|Giá thấp nhất
minquantity|Tồn tối thiểu
mip|Mức tồn đề nghị
mobile|Di động
model|Dòng xe
model_carsv|Dòng xe dịch vụ
modelcode|Mã dòng xe
modelid|Mã dòng xe
modelname|Dòng xe
note|Ghi chú
notresponsequantity|Số lượng chưa đáp ứng
oc|Chu kỳ đặt hàng (tháng)
oh|Tồn trong kho
oo|Đang đặt hàng
orderpartno|Số đơn đặt phụ tùng
orderparttype|Loại đơn đặt
orginal|Nguồn gốc xe
orginalcode|Nguồn gốc xe
other|Xe hãng khác
outquantity|Số lượng xuất
paidcreateddate|Ngày thu tiền
paintingtechnicianqty|Số thợ sơn
partamount|Tiền phụ tùng
partamountlocal|Phụ tùng nội bộ (không tính doanh thu)
partamountnotshell|Phụ tùng trong lệnh sửa chữa
partamountout|Phụ tùng bán ngoài
partamountroinsurance|Phụ tùng bảo hiểm trả
partamountrorepair|Phụ tùng khách trả
partamountrowarranty|Phụ tùng bảo hành
partamountshell|Dầu Shell trong lệnh sửa chữa
partcode|Mã phụ tùng
partcodeerror|Phụ tùng lỗi
partid|Mã số phụ tùng
dealerscale|Quy mô đại lý
totalsell|Số xe bán
slknxemoi|Khiếu nại xe mới
slknchatluong|Khiếu nại chất lượng sửa chữa
tile|Khiếu nại xe mới trên mỗi xe bán
paydate|Ngày thu
paymentamount|Đã thu
paymentno|Số phiếu
paymenttypetext|Đối tượng
paypersonname|Người nộp
partin|Giá vốn phụ tùng
partname|Tên phụ tùng
partnameerror|Tên phụ tùng lỗi
partout|Doanh thu phụ tùng
partprice|Giá phụ tùng
partprofitrate|Tỷ lệ lãi phụ tùng (%)
parts|Phụ tùng
pasecode|Mã công việc, phụ tùng
pasename|Tên công việc, phụ tùng
pending|Chờ xử lý
percentageoftruerepairs|Tỷ lệ sửa đúng lần đầu
periodmonth|Tháng
phone|Điện thoại
phoneno|Điện thoại
planeddeliverydate|Hẹn giao xe
planvalue|Kế hoạch
plateno|Biển số xe
price|Đơn giá
pricevat|Đơn giá có thuế
productioncode|Mã sản xuất
profit|Lãi gộp
profitrate|Tỷ lệ lãi (%)
provincecode|Mã tỉnh thành
provincename|Tỉnh thành
psg|Nhóm phụ tùng
pst|Loại phụ tùng
qty|Số lượng
qtymin|Tồn tối thiểu
qtyroid|Lượt xe dịch vụ
qtyroidcamhtc|Lượt xe có khuyến mại
qtyroidnocamhtc|Lượt xe không khuyến mại
quantity|Số lượng
quartercode|Quý
ranktype|Hạng
rate|Tỷ lệ (%)
receivedate|Ngày nhận
refdate|Ngày chứng từ
refid|Mã chứng từ
refno|Số chứng từ
remark|Ghi chú
reportdatefrom|Từ ngày
reportdateto|Đến ngày
reporttype|Kỳ báo cáo
requestquantity|Số lượng yêu cầu
requestquantitytotal|Tổng số lượng yêu cầu
respondtype|Mức đáp ứng
responsequantity|Số lượng đáp ứng
responsequantitytotal|Tổng số lượng đáp ứng
responseratebypartcode|Tỷ lệ đáp ứng theo phụ tùng (%)
responseratebyro|Tỷ lệ đáp ứng theo lệnh (%)
revenue|Doanh thu
revenuecash|Thực thu
revenueperadviser|Doanh thu mỗi cố vấn
revenueperktvbdn|Doanh thu mỗi thợ bảo dưỡng
revenueperktvscc|Doanh thu mỗi thợ sửa chung
revenueperktvscd|Doanh thu mỗi thợ đồng
revenueperktvscs|Doanh thu mỗi thợ sơn
roid|Mã số lệnh
rono|Số lệnh sửa chữa
ropamount|Tiền phụ tùng
ropvat|Thuế phụ tùng
roquantity|Số lệnh yêu cầu
roresponsequantity|Số lệnh đủ phụ tùng
rorono|Số lệnh sửa chữa
rotaiontime|Thời gian luân chuyển (ngày)
rotationtimevaluefrom|Luân chuyển từ (ngày)
rotationtimevalueto|Luân chuyển đến (ngày)
rotype|Mã loại sửa chữa
rotypename|Loại sửa chữa
rowid|Mã số yêu cầu bảo hành
rowno|Số yêu cầu bảo hành
rptmonth|Tháng
rptmonthtext|Kỳ
rsiamount|Tiền công
rsivat|Thuế công
scar_warrantyregistrationdate|Ngày đăng ký bảo hành
sercode|Mã công việc
serid|Mã số công việc
sername|Công việc
serprice|Doanh thu công
serprofitrate|Tỷ lệ lãi dịch vụ (%)
serviceamount|Tiền công
serviceprice|Tiền công
serviceproductivity|Hiệu suất dịch vụ (%)
services|Công việc
servicetechnicianqty|Số thợ bảo dưỡng
sex|Giới tính
shellamountout|Dầu nhớt bán ngoài
slc|Tồn cuối
sld|Tồn đầu
sln|Số lượng nhập
slx|Số lượng xuất
solannhap|Số lần nhập
solanxuat|Số lần xuất
soluong|Số lượng
sophieuthanhtoan|Số phiếu thanh toán
soq|Số lượng đề nghị đặt
sparepartsstaff|Số nhân viên phụ tùng
spindex|Loại dòng
srrdealercode|Đại lý sửa chữa
srrdealername|Tên đại lý sửa chữa
ss1|Tồn an toàn theo thời gian chờ
ss2|Tồn an toàn theo biến động
ssrcarid|Mã số xe
stafforther|Số nhân viên khác
startdate|Ngày bắt đầu
status|Mã trạng thái
statusname|Trạng thái
stdmanhour|Giờ công chuẩn
stockindate|Ngày nhập kho
stockinid|Mã số phiếu nhập
stockinno|Số phiếu nhập
stockoutdate|Ngày xuất kho
stockoutno|Số phiếu xuất
stockouttime|Ngày xuất kho
stockouttype|Loại xuất kho
storedate|Ngày nhập kho xe
storedatefrom|Nhập kho xe từ ngày
storedateto|Nhập kho xe đến ngày
sumamount|Tổng tiền
sumoilamount|Tổng tiền dầu nhớt
sumpartamount|Tổng tiền phụ tùng
supplierid|Mã nhà cung cấp
suppliercode|Mã nhà cung cấp
suppliername|Nhà cung cấp
suusercode|Mã cố vấn
suusername|Cố vấn dịch vụ
targetpercent|Tỷ lệ đạt (%)
targett|Chỉ tiêu tháng
targettypecode|Loại chỉ tiêu
targettypename|Loại chỉ tiêu
taxcode|Mã số thuế
tdate_from|Từ ngày
tdate_to|Đến ngày
telephone|Điện thoại
tgc|Giá trị tồn cuối
tgd|Giá trị tồn đầu
tgn|Giá trị nhập
tgvea|Thời gian hàng về, nhóm A (ngày)
tgveb|Thời gian hàng về, nhóm B (ngày)
tgvec|Thời gian hàng về, nhóm C (ngày)
tgved|Thời gian hàng về, nhóm D (ngày)
tgx|Giá trị xuất
thanhtienchuavat|Thành tiền chưa thuế
thanhtiencovat|Thành tiền có thuế
thoigiandp|Tồn dự phòng (ngày)
todate|Đến ngày
todatepaid|Thu tiền đến ngày
tomonth|Đến tháng
tonggiaban|Tổng giá bán
tonggianhap|Tổng giá vốn
tonkho|Tồn kho
top|Số dòng đứng đầu
total|Tổng cộng
totalactualvalue|Tổng thực đạt
totalamount|Tổng tiền
totalamount_part|Tiền phụ tùng
totalamount_service|Tiền công
totalcar|Tổng số xe
totalinstockquantity|Tổng số lượng nhập
totalpartdaunhotrevenue|Doanh thu dầu nhớt
totalpartdaunhotrevenuecamhtc|Doanh thu dầu nhớt có khuyến mại
totalpartrevenue|Doanh thu phụ tùng
totalpartrevenuecamhtc|Doanh thu phụ tùng có khuyến mại
totalplanvalue|Tổng kế hoạch
totalprice|Tổng tiền
totalqtypartgift|Số quà tặng đã dùng
totalqtystoutt1|Xuất tháng trước 1
totalqtystoutt2|Xuất tháng trước 2
totalqtystoutt3|Xuất tháng trước 3
totalqtystoutt4|Xuất tháng trước 4
totalqtystoutt5|Xuất tháng trước 5
totalqtystoutt6|Xuất tháng trước 6
totalrevenue|Tổng doanh thu
totalrevenuecamhtc|Doanh thu xe có khuyến mại
totalrevenuenocamhtc|Doanh thu xe không khuyến mại
totalro|Tổng số lệnh
totalrobackrepair|Số lệnh sửa lại
totalrorepairtrue|Số lệnh sửa đúng lần đầu
totaltargetpercent|Tỷ lệ đạt chung (%)
trademarkcode|Mã hãng xe
trademarkname|Hãng xe
trademarknamemodel|Hãng và dòng xe
tradingdatefrom|Giao dịch từ ngày
tradingdateto|Giao dịch đến ngày
transactiondate|Ngày giao dịch
trigia|Giá trị
trigia01|Giá trị làm tròn
typename|Loại phụ tùng
typereport|Kiểu báo cáo
unit|Đơn vị tính
unitprice|Tổng đơn giá giờ công
unitpricebdn|Đơn giá giờ bảo dưỡng
unitpricescc|Đơn giá giờ sửa chữa chung
unitpricescd|Đơn giá giờ đồng
unitpricescs|Đơn giá giờ sơn
usercode|Mã cố vấn
username|Tên đơn vị
variancecost|Mức chênh giá
vat|Thuế suất (%)
vatamount|Tiền thuế
vatban|Thuế suất bán (%)
vatchuan|Thuế suất chuẩn (%)
viename|Tên phụ tùng
vin|Số khung
warrantydateendfrom|Hết bảo hành từ ngày
warrantydateendto|Hết bảo hành đến ngày
warrantydatestartfrom|Bắt đầu bảo hành từ ngày
warrantydatestartto|Bắt đầu bảo hành đến ngày
warrantyexpiresdate|Hết hạn bảo hành
warrantyregistrationdate|Ngày đăng ký bảo hành
warrantystatustext|Trạng thái bảo hành
workdayqty|Số ngày làm việc
workhouractualqty|Giờ công thực tế
workhourbdnqty|Giờ công bảo dưỡng
workhourfeeqty|Giờ công tính tiền
workhourktv|Giờ công của thợ
workhourpercarro|Giờ công mỗi xe
workhourqty|Giờ công sẵn có
workhoursccqty|Giờ công sửa chữa chung
workhourscdqty|Giờ công đồng
workhourscsqty|Giờ công sơn
yearno|Năm
accessoryamountaftervat|Phụ kiện trong lệnh sửa chữa
accessoryamountout|Phụ kiện bán ngoài
`.trim().split('\n').map(l => l.split('|')))

// Cột KPI ghép từ: chỉ số + nhóm sửa chữa + nguồn chi phí.
const KPI = /^(count|serviceamount)(bdd|scc|scd|scs|pdi|spk)(rorepair|rowarranty|roinsurance|local)?(_scl|_khac)?$/
const GROUP = { bdd: 'bảo dưỡng', scc: 'sửa chữa chung', scd: 'đồng', scs: 'sơn', pdi: 'kiểm tra xe mới', spk: 'phụ kiện' }
const PAYER = { rorepair: 'khách trả', rowarranty: 'bảo hành', roinsurance: 'bảo hiểm', local: 'nội bộ' }

/** Nhãn của trường; trường chưa có nhãn trả về null để màn hình ẩn thay vì hiện tên biến. */
export function fieldLabel(name) {
  const k = String(name).toLowerCase()
  if (LABELS[k]) return LABELS[k]
  const m = k.match(KPI)
  if (!m) return null
  return [m[1] === 'count' ? 'Lượt xe' : 'Tiền công', GROUP[m[2]], m[3] && PAYER[m[3]], m[4] === '_scl' ? 'sửa lại' : m[4] && 'lý do khác'].filter(Boolean).join(' ')
}

export const MODE_LABELS = {
  'search-dl': 'Đại lý', 'search-hq': 'Toàn hãng', 'search-wh-dl': 'Kho đại lý',
  'search-by-month-hq': 'Theo tháng', 'search-by-quarter-hq': 'Theo quý', 'search-by-year-hq': 'Theo năm'
}

const STATUS_FLAG = [['', 'Không lọc'], ['1', 'Có']]
const OPTIONS = {
  flagdatawh: [['0', 'Số liệu hiện tại'], ['1', 'Kho số liệu']],
  typereport: [['1', 'Chi tiết từng vị trí'], ['2', 'Gộp theo phụ tùng']],
  top: [['10', '10 dòng'], ['20', '20 dòng'], ['50', '50 dòng'], ['100', '100 dòng'], ['', 'Tất cả']],
  datecount: [['6', '6 tháng'], ['12', '12 tháng'], ['24', '24 tháng'], ['36', '36 tháng']],
  respondtype: [['ALL', 'Tất cả'], ['1', 'Đáp ứng đủ'], ['0', 'Chưa đủ']],
  flagstockout: [['0', 'Lệnh sửa chữa'], ['1', 'Phiếu xuất bán ngoài']],
  targettypecode: [['', 'Tất cả'], ['RO_COUNT', 'Lượt xe'], ['LAB_REV', 'Doanh thu công'], ['PART_REV', 'Doanh thu phụ tùng']]
}

/** Các lựa chọn của bộ lọc [giá trị, nhãn]; null nghĩa là ô nhập tự do. */
export function filterOptions(name) {
  const k = name.toLowerCase()
  return OPTIONS[k] || (/^(is|flag)/.test(k) ? STATUS_FLAG : null)
}

/** Bộ lọc bắt buộc: thiếu thì chưa chạy, nhắc người dùng nhập. */
const REQUIRED = { 'ser-inv-report-card-stock-rpt': ['partCode'], 'ser-report-history-cost': ['partCode'], 'ser-campaign-dealer-rpt': ['camID'], 'rpt-ser-cam-marketing-htc-summary': ['camMarketingNo'], 'rpt-inventory-balance-station-inv-qty-min': ['bomCode'], 'rpt-inventory-balance-group-by-part': ['partCode'],
  'rpt-thong-ke-bao-hanh-theo-model': ['deliveryDateFrom'], 'rpt-dms-ser-xe-con-han-bao-hanh': ['warrantyDateStartFrom'], 'rpt-dms-ser-xe-luu-kho': ['storeDateFrom'] }
// Ngày bắt đầu bắt buộc của báo cáo xe: điền sẵn khoảng rộng (số ngày) để mở ra có kết quả ngay.
const START_DAYS = { 'rpt-thong-ke-bao-hanh-theo-model': 365, 'rpt-dms-ser-xe-con-han-bao-hanh': 1825, 'rpt-dms-ser-xe-luu-kho': 365 }
export const missingFilters = (rpt, filters) => (REQUIRED[rpt?.id] || []).filter(n => !String(filters[n] ?? '').trim())
export const isRequired = (rpt, name) => (REQUIRED[rpt?.id] || []).includes(name)

const NUMBER_DEFAULT = { chukidh: '26', thoigiandp: '13', tgvea: '26', tgveb: '26', tgvec: '52', tgved: '78' }

export function defaultFilters(rpt, dealer) {
  const init = {}
  for (const f of rpt?.filters || []) {
    const k = f.name.toLowerCase()
    if (k === 'dealercode') init[f.name] = dealer
    else if (OPTIONS[k]) init[f.name] = OPTIONS[k][0][0]
    else if (f.type === 'month') init[f.name] = k === 'frommonth' ? `${monthIso().slice(0, 4)}-01` : monthIso()
    // Chỉ khoảng ngày chính có mặc định 30 ngày; các khoảng ngày phụ để trống, không lọc ngầm.
    else if (['fromdate', 'reportdatefrom', 'tdate_from', 'checkindatefrom', 'tradingdatefrom'].includes(k)) init[f.name] = addDaysIso(-30)
    else if (['todate', 'reportdateto', 'tdate_to', 'checkindateto', 'tradingdateto'].includes(k)) init[f.name] = todayIso()
    else if (NUMBER_DEFAULT[k]) init[f.name] = NUMBER_DEFAULT[k]
    else if (START_DAYS[rpt.id] && isRequired(rpt, f.name)) init[f.name] = addDaysIso(-START_DAYS[rpt.id])
  }
  return init
}

/** Máy chủ trả tối đa chừng này dòng một lần (chặn ở Program.cs). */
export const MAX_ROWS = 5000

/** Tham số gửi máy chủ: kỳ báo cáo lấy theo chế độ xem, lấy đủ mọi dòng thay vì trang đầu. */
export function reportParams(filters, path) {
  const period = path.match(/search-by-(month|quarter|year)/)?.[1]
  return { ...filters, ...(period ? { reportType: period.toUpperCase() } : {}), ft_PageSize: MAX_ROWS }
}

const isFlag = k => /^(is[a-z]+|flag[a-z]+)$/.test(k)

/** Giá trị cho ô bảng và tệp PDF. */
export function formatCell(name, v) {
  if (v === null || v === undefined || v === '') return '—'
  const k = name.toLowerCase()
  if (typeof v === 'boolean') return v ? 'Có' : 'Không'
  if (k === 'percentageoftruerepairs') return `${fmtNum(v * 100)}%`
  if (k === 'reporttype') return { MONTH: 'Tháng', QUARTER: 'Quý', YEAR: 'Năm' }[v] || v
  if (isFlag(k) && (v === '1' || v === '0')) return v === '1' ? 'Có' : 'Không'
  if (typeof v === 'number') return /year|^(id|.*id)$/.test(k) ? String(v) : fmtNum(v)
  if (/^\d{4}-\d{2}-\d{2}([T ]|$)/.test(v)) return fmtDate(v)
  return String(v)
}

/** Giá trị cho tệp Excel: giữ số là số để cộng được. */
export const exportCell = (name, v) => typeof v === 'number' ? v : v === null || v === undefined ? '' : formatCell(name, v)

// Mã nội bộ không giúp người đọc: chỉ hiện trong hộp chi tiết.
const HIDDEN = /^(partid|roid|carid|cusid|stockinid|locationid|rowid|serid|refid|ssrcarid|idpartser|spindex|usercode|status|logluby|logludatetime|createdby|flagdatawh)$/

/** Cột hiện trên bảng: có nhãn, bỏ mã nội bộ, bỏ cột trùng nhãn. */
export function reportColumns(rows) {
  const seen = new Set()
  return Object.keys(rows[0] || {}).filter(k => {
    const label = fieldLabel(k)
    if (!label || HIDDEN.test(k.toLowerCase()) || seen.has(label) || (rows[0][k] !== null && typeof rows[0][k] === 'object')) return false
    seen.add(label)
    return true
  })
}

/** Mọi bảng trong kết quả: có báo cáo trả bảng tổng cộng và bảng chi tiết. */
export function reportTables(data) {
  const inner = data?.data ?? data
  if (Array.isArray(inner)) return [{ label: 'Kết quả', rows: inner }]
  const all = Object.entries(inner || {}).filter(([, v]) => Array.isArray(v))
  return all.map(([k, rows]) => ({ label: all.length === 1 ? 'Kết quả' : /total$/i.test(k) ? 'Tổng cộng' : /mst_dealer$/i.test(k) ? 'Đại lý' : /mst_part$/i.test(k) ? 'Phụ tùng' : /stockoutorder/i.test(k) ? 'Phiếu xuất' : /(dtl|detail)$/i.test(k) ? 'Chi tiết' : /part/i.test(k) && /campaign/i.test(k) ? 'Phụ tùng' : /ser(vice)?(item)?s?$/i.test(k) ? 'Công việc' : 'Tổng hợp', rows }))
}
