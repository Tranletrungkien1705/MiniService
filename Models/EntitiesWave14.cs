using System.Text.Json.Serialization;

namespace MiniService.Models;

/// <summary>
/// Chăm sóc khách hàng sau dịch vụ 24h — port 1:1 Ser_CustomerCare24h (40 cột nghiệp vụ).
/// Nguồn canonical: SerCustomerCare24hController.cs &amp; Ser_CustomerCare24h.cs.
/// </summary>
public class SerCustomerCare24h : IOrgOwned
{
    public int Id { get; set; }                                 // CusCareID — ID phiếu CSKH 24h
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";                // DealerCode — Mã đại lý
    public int CusID { get; set; }                              // CusID — ID khách hàng
    public int ROID { get; set; }                               // ROID — ID lệnh sửa chữa
    public string? CusName { get; set; }                        // CusName — Tên khách hàng
    public string? CusSex { get; set; }                         // CusSex — Giới tính
    public string? Address { get; set; }                        // Address — Địa chỉ
    public string? Tel { get; set; }                            // Tel — Điện thoại
    public string? Mobile { get; set; }                         // Mobile — Di động
    public string? Email { get; set; }                          // Email — Email
    public string? RONO { get; set; }                           // RONO — Số lệnh sửa chữa
    public DateTime? CheckInDate { get; set; }                  // CheckInDate — Ngày vào xưởng
    public DateTime? ActualDeliveryDate { get; set; }           // ActualDeliveryDate — Ngày giao xe
    public DateTime? FinishedDate { get; set; }                 // FinishedDate — Ngày kết thúc
    public string? ContName { get; set; }                       // ContName — Người liên lạc
    public string? ContAddress { get; set; }                    // ContAddress — Địa chỉ người liên lạc
    public string? ContEmail { get; set; }                      // ContEmail — Email người liên lạc
    public string? ContMobile { get; set; }                     // ContMobile — Di động người liên lạc
    public string? ContTel { get; set; }                        // ContTel — ĐT người liên lạc
    public string? PlateNo { get; set; }                        // PlateNo — Biển số xe
    public string? FrameNo { get; set; }                        // FrameNo — Số khung (VIN)
    public string? TradeMarkCode { get; set; }                  // TradeMarkCode — Hiệu xe
    public string? ModelName { get; set; }                      // ModelName — Model xe
    public string? ProvinceCode { get; set; }                   // ProvinceCode — Mã tỉnh/TP
    public string? DistrictCode { get; set; }                   // DistrictCode — Mã quận/huyện
    public string? IDCardNo { get; set; }                       // IDCardNo — CCCD/CMND
    public DateTime? ContactDate { get; set; }                  // ContactDate — Ngày liên hệ
    public string? DanhGiaCuaKH { get; set; }                   // DanhGiaCuaKH — Đánh giá của KH
    public string? YKienCuaKH { get; set; }                     // YKienCuaKH — Ý kiến của KH
    public string? LoaiDichVu { get; set; }                     // LoaiDichVu — Loại dịch vụ
    public string Status { get; set; } = "PEND";                // Status — Mã trạng thái (PEND/CINFB/CIFB/REJ)
    public string? StatusText { get; set; }                     // StatusText — Tên trạng thái
    public string? YourCarProblem24 { get; set; }               // YourCarProblem24 — Câu 1: Xe có vấn đề gì không
    public string? YourSatisfyQSv24 { get; set; }               // YourSatisfyQSv24 — Câu 2: Hài lòng chất lượng DV
    public string? FyourCSSH24 { get; set; }                    // FyourCSSH24 — Câu 3: Thái độ nhân viên
    public string? YourRIWN24 { get; set; }                     // YourRIWN24 — Câu 4: Sẵn sàng quay lại xưởng
    public string? WFBasicNeeds24 { get; set; }                 // WFBasicNeeds24 — Câu 5: Cơ sở vật chất xưởng
    public string? C24Note { get; set; }                        // C24Note — Ghi chú CSKH 24h
    public string? YourHopeOfOur24 { get; set; }                // YourHopeOfOur24 — Câu 6: Mong muốn của KH
    public DateTime CreatedDate { get; set; } = DateTime.Now;   // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                      // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Chăm sóc khách hàng sau dịch vụ 72h — port 1:1 Ser_CustomerCare72h (34 cột nghiệp vụ).
/// Nguồn canonical: SerCustomerCare72hController.cs &amp; Ser_CustomerCare72h.cs.
/// </summary>
public class SerCustomerCare72h : IOrgOwned
{
    public int Id { get; set; }                                 // CusCareID — ID phiếu CSKH 72h
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";                // DealerCode — Mã đại lý
    public int CusID { get; set; }                              // CusID — ID khách hàng
    public int ROID { get; set; }                               // ROID — ID lệnh sửa chữa
    public string? CusName { get; set; }                        // CusName — Tên khách hàng
    public string? CusSex { get; set; }                         // CusSex — Giới tính (hiển thị)
    public string? Sex { get; set; }                            // Sex — Mã giới tính
    public string? Address { get; set; }                        // Address — Địa chỉ
    public string? Tel { get; set; }                            // Tel — Điện thoại
    public string? Mobile { get; set; }                         // Mobile — Di động
    public string? Email { get; set; }                          // Email — Email
    public string? RONo { get; set; }                           // RONo — Số lệnh sửa chữa
    public DateTime? CheckInDate { get; set; }                  // CheckInDate — Ngày vào xưởng
    public DateTime? ActualDeliveryDate { get; set; }           // ActualDeliveryDate — Ngày giao xe
    public DateTime? FinishedDate { get; set; }                 // FinishedDate — Ngày kết thúc
    public string? ContName { get; set; }                       // ContName — Người liên lạc
    public string? ContAddress { get; set; }                    // ContAddress — Địa chỉ người liên lạc
    public string? ContEmail { get; set; }                      // ContEmail — Email người liên lạc
    public string? ContMobile { get; set; }                     // ContMobile — Di động người liên lạc
    public string? ContTel { get; set; }                        // ContTel — ĐT người liên lạc
    public string? PlateNo { get; set; }                        // PlateNo — Biển số xe
    public string? FrameNo { get; set; }                        // FrameNo — Số khung (VIN)
    public string? TradeMarkCode { get; set; }                  // TradeMarkCode — Hiệu xe
    public string? ModelName { get; set; }                      // ModelName — Model xe
    public string? ProvinceCode { get; set; }                   // ProvinceCode — Mã tỉnh/TP
    public string? DistrictCode { get; set; }                   // DistrictCode — Mã quận/huyện
    public string? IDCardNo { get; set; }                       // IDCardNo — CCCD/CMND
    public DateTime? ContactDate { get; set; }                  // ContactDate — Ngày liên hệ
    public string? DanhGiaCuaKH { get; set; }                   // DanhGiaCuaKH — Đánh giá của KH
    public string? YKienCuaKH { get; set; }                     // YKienCuaKH — Ý kiến của KH
    public string? LoaiDichVu { get; set; }                     // LoaiDichVu — Loại dịch vụ
    public string Status { get; set; } = "PEND";                // Status — Mã trạng thái (PEND/CINFB/CIFB/REJ)
    public string? StatusText { get; set; }                     // StatusText — Tình trạng
    public string? YourCarProblem { get; set; }                 // YourCarProblem — Câu 1: Xe có gặp vấn đề gì không
    public string? YourSatisfyQSv { get; set; }                 // YourSatisfyQSv — Câu 2: Hài lòng chất lượng dịch vụ
    public string? FyourCSSH { get; set; }                      // FyourCSSH — Câu 3: Thái độ phục vụ
    public string? YourRIWN { get; set; }                       // YourRIWN — Câu 4: Sẵn sàng quay lại
    public string? WFBasicNeeds { get; set; }                   // WFBasicNeeds — Câu 5: Cơ sở vật chất
    public string? YourHopeOfOur { get; set; }                  // YourHopeOfOur — Câu 6: Mong muốn của KH
    public DateTime CreatedDate { get; set; } = DateTime.Now;   // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                      // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Chăm sóc khách hàng nhắc sinh nhật — port 1:1 Ser_CustomerCareBth (13 cột nghiệp vụ).
/// Nguồn canonical: SerCustomerCareBthController.cs &amp; Ser_CustomerCareBth.cs.
/// </summary>
public class SerCustomerCareBth : IOrgOwned
{
    public int Id { get; set; }                                 // CareBthId — ID bản ghi nhắc sinh nhật
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";                // DealerCode — Mã đại lý
    public string? CusName { get; set; }                        // CusName — Tên khách hàng
    public DateTime? DateBth { get; set; }                      // DateBth — Ngày sinh nhật
    public string? Tel { get; set; }                            // Tel — Điện thoại
    public string? Mobile { get; set; }                         // Mobile — Di động
    public string? Email { get; set; }                          // Email — Email
    public string? PlateNo { get; set; }                        // PlateNo — Biển số xe
    public string? FrameNo { get; set; }                        // FrameNo — Số khung (VIN)
    public string? TradeMarkCode { get; set; }                  // TradeMarkCode — Hiệu xe
    public string? ModelName { get; set; }                      // ModelName — Model xe
    public string Status { get; set; } = "0";                   // Status — Mã trạng thái ("0": Chưa liên hệ, "1": Đã liên hệ, "2": Không liên hệ)
    public string? StatusText { get; set; }                     // StatusText — Tình trạng
    public DateTime? ContactDate { get; set; }                  // ContactDate — Ngày liên hệ
    public string? Remark { get; set; }                         // Remark — Ghi chú
    public DateTime CreatedDate { get; set; } = DateTime.Now;   // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                      // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Chăm sóc khách hàng nhắc bảo dưỡng định kỳ (Mace) — port 1:1 Ser_CustomerCareMace (39 cột nghiệp vụ).
/// Nguồn canonical: SerCustomerCareMaceController.cs &amp; Ser_CustomerCareMace.cs.
/// </summary>
public class SerCustomerCareMace : IOrgOwned
{
    public int Id { get; set; }                                 // MaceId — ID bản ghi nhắc bảo dưỡng
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";                // DealerCode — Mã đại lý
    public string? MaceType { get; set; }                       // MaceType — Mã chú giải nhắc BD
    public string? MaceTypeText { get; set; }                   // MaceTypeText — Chú giải
    public int Km { get; set; }                                 // Km — Số km gần nhất
    public DateTime? MaceRecomentDate { get; set; }             // MaceRecomentDate — Ngày BD khuyến nghị
    public DateTime? ApointDate { get; set; }                   // ApointDate — Ngày hẹn
    public string? Remark { get; set; }                         // Remark — Ghi chú
    public int? CarID { get; set; }                             // CarID — ID xe
    public int? CusID { get; set; }                             // CusID — ID khách hàng
    public int? ROID { get; set; }                              // ROID — ID lệnh sửa chữa
    public int? CusCareID { get; set; }                         // CusCareID — ID CSKH 72h liên kết
    public string? CusName { get; set; }                        // CusName — Tên khách hàng
    public string? CusSex { get; set; }                         // CusSex — Giới tính
    public string? Sex { get; set; }                            // Sex — Mã giới tính
    public string? Address { get; set; }                        // Address — Địa chỉ
    public string? Tel { get; set; }                            // Tel — Điện thoại
    public string? Mobile { get; set; }                         // Mobile — Di động
    public string? Email { get; set; }                          // Email — Email
    public string? ContName { get; set; }                       // ContName — Người liên lạc
    public string? ContAddress { get; set; }                    // ContAddress — Địa chỉ người liên lạc
    public string? ContTel { get; set; }                        // ContTel — ĐT người liên lạc
    public string? ContMobile { get; set; }                     // ContMobile — Di động người liên lạc
    public string? ContEmail { get; set; }                      // ContEmail — Email người liên lạc
    public string? RONo { get; set; }                           // RONo — Số lệnh sửa chữa
    public DateTime? CheckInDate { get; set; }                  // CheckInDate — Ngày vào xưởng
    public DateTime? ActualDeliveryDate { get; set; }           // ActualDeliveryDate — Ngày giao xe
    public string? PlateNo { get; set; }                        // PlateNo — Biển số xe
    public string? FrameNo { get; set; }                        // FrameNo — Số khung (VIN)
    public string? TradeMarkCode { get; set; }                  // TradeMarkCode — Hiệu xe
    public string? ModelName { get; set; }                      // ModelName — Model xe
    public DateTime? ContactDate { get; set; }                  // ContactDate — Ngày liên hệ
    public string Status { get; set; } = "0";                   // Status — Mã trạng thái ("0": Chưa liên hệ, "1": Đã liên hệ, "2": Không liên hệ)
    public string? StatusText { get; set; }                     // StatusText — Tình trạng
    public string? C72Note { get; set; }                        // C72Note — Ghi chú CSKH 72h
    public string? YourCarProblem { get; set; }                 // YourCarProblem — Câu 1 khảo sát
    public string? YourSatisfyQSv { get; set; }                 // YourSatisfyQSv — Câu 2 khảo sát
    public string? FyourCSSH { get; set; }                      // FyourCSSH — Câu 3 khảo sát
    public string? YourRIWN { get; set; }                       // YourRIWN — Câu 4 khảo sát
    public string? WFBasicNeeds { get; set; }                   // WFBasicNeeds — Câu 5 khảo sát
    public DateTime CreatedDate { get; set; } = DateTime.Now;   // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                      // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục đường dẫn video hướng dẫn dịch vụ — port 1:1 Ser_Mst_FilePathVideo (10 cột nghiệp vụ).
/// Nguồn canonical: SerMstFilePathVideoController.cs &amp; Ser_Mst_FilePathVideo.cs.
/// </summary>
public class SerMstFilePathVideo : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string FilePathVideoCode { get; set; } = "";         // FilePathVideoCode — Mã video
    public string FilePathVideoName { get; set; } = "";         // FilePathVideoName — Tên video
    public string? Remark { get; set; }                         // Remark — Ghi chú
    public string FlagActive { get; set; } = "1";               // FlagActive — Hoạt động ("1"/"0")
    public string? FilePathVideo { get; set; }                  // FilePathVideo — Đường dẫn video
    public string? FilePathAvatar { get; set; }                 // FilePathAvatar — Đường dẫn ảnh đại diện
    public string? FileFullPathAvatar { get; set; }             // FileFullPathAvatar — Đường dẫn đầy đủ ảnh đại diện
    public int IdxView { get; set; }                            // IdxView — Thứ tự hiển thị
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Danh mục ảnh kiểm tra đầu mục theo Model — port 1:1 Ser_Mst_ModelAudImage (7 cột nghiệp vụ).
/// Nguồn canonical: SerMstModelAudImageController.cs &amp; Ser_Mst_ModelAudImage.cs.
/// </summary>
public class SerMstModelAudImage : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ReceptionFAudType { get; set; } = "";         // ReceptionFAudType — Đầu mục kiểm tra tiếp nhận
    public string ModelCode { get; set; } = "";                 // ModelCode — Mã model xe
    public string? FilePath { get; set; }                       // FilePath — Đường dẫn ảnh mẫu
    public string? Remark { get; set; }                         // Remark — Ghi chú
    public string FlagActive { get; set; } = "1";               // FlagActive — Hoạt động ("1"/"0")
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Phiếu tiếp nhận / giao xe — port 1:1 Ser_ReceptionF (46 cột nghiệp vụ).
/// Nguồn canonical: SerReceptionFController.cs &amp; Ser_ReceptionF.cs.
/// </summary>
public class SerReceptionF : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string ReceptionFNo { get; set; } = "";              // ReceptionFNo — Số phiếu tiếp nhận
    public DateTime CreatedDateTime { get; set; } = DateTime.Now; // CreatedDateTime — Ngày tiếp nhận
    public string? CreatedBy { get; set; }                      // CreatedBy — Nhân viên tạo
    public string? Remark { get; set; }                         // Remark — Ghi chú
    public string ReceptionFStatus { get; set; } = "P";         // ReceptionFStatus — Trạng thái ("P": Tiếp nhận, "A": Giao xe)
    public string? ReceptionFStatusName { get; set; }           // ReceptionFStatusName — Tên trạng thái
    public int CusID { get; set; }                              // CusID — FK khách hàng
    public int CarID { get; set; }                              // CarID — FK xe
    public int Km { get; set; }                                 // Km — Số Km tiếp nhận
    public string? FuelLevel { get; set; }                      // FuelLevel — Mức nhiên liệu
    public string? CusRequest { get; set; }                     // CusRequest — Yêu cầu KH
    public string DealerCode { get; set; } = "";                // DealerCode — Mã đại lý
    public DateTime? DeliveryDateTime { get; set; }             // DeliveryDateTime — Ngày giao xe
    public string? DeliveryBy { get; set; }                     // DeliveryBy — Người giao xe
    public string? AppStatus { get; set; }                      // AppStatus — Trạng thái lịch hẹn
    public string? BackRepairStatus { get; set; }               // BackRepairStatus — Sửa chữa lại ("0"/"1")
    public string? WarrantlyStatus { get; set; }                // WarrantlyStatus — Trạng thái bảo hành
    public string? InsuaranceStatus { get; set; }               // InsuaranceStatus — Trạng thái bảo hiểm
    public string? BodyPaintFilePath { get; set; }              // BodyPaintFilePath — Ảnh sơ đồ đồng sơn
    public int? AppId { get; set; }                             // AppId — ID lịch hẹn
    public string? CardNo { get; set; }                         // CardNo — Số thẻ
    public string? MemberNo { get; set; }                       // MemberNo — Mã hội viên
    public string? CardType { get; set; }                       // CardType — Hạng thẻ
    public string? RemarkErrOrther { get; set; }                // RemarkErrOrther — Ghi chú lỗi khác
    public string? LevelOfInspection { get; set; }              // LevelOfInspection — Cấp bảo dưỡng/kiểm tra
    public string? PlateNo { get; set; }                        // PlateNo — Biển số xe
    public string? TradeMarkCode { get; set; }                  // TradeMarkCode — Hiệu xe
    public string? TradeMarkName { get; set; }                  // TradeMarkName — Tên hiệu xe
    public string? ModelID { get; set; }                        // ModelID — ID model
    public string? ModelName { get; set; }                      // ModelName — Tên model
    public string? ColorCode { get; set; }                      // ColorCode — Mã màu xe
    public string? Frameno { get; set; }                        // Frameno — Số khung (VIN)
    public string? EngineNo { get; set; }                       // EngineNo — Số máy
    public string? ProductYear { get; set; }                    // ProductYear — Đời xe
    public string? OwnerName { get; set; }                      // OwnerName — Chủ xe
    public string? CusName { get; set; }                        // CusName — Tên khách hàng
    public string? CusAddress { get; set; }                     // CusAddress — Địa chỉ KH
    public string? CusTel { get; set; }                         // CusTel — SĐT KH
    public string? CusMobile { get; set; }                      // CusMobile — Di động KH
    public string? RONo { get; set; }                           // RONo — Số báo giá / RO liên kết
    public string? md_DistrictCode { get; set; }                // md_DistrictCode — Mã quận/huyện
    public string? md_DistrictName { get; set; }                // md_DistrictName — Tên quận/huyện
    public string? mp_ProvinceCode { get; set; }                // mp_ProvinceCode — Mã tỉnh/TP
    public string? mp_ProvinceName { get; set; }                // mp_ProvinceName — Tên tỉnh/TP
    public string? mstd_DealerCode { get; set; }                // mstd_DealerCode — Mã đại lý
    public string? mstd_DealerName { get; set; }                // mstd_DealerName — Tên đại lý

    public List<SerReceptionFDtl> Details { get; set; } = [];
    public List<SerReceptionFAttachFile> AttachFiles { get; set; } = [];
}

/// <summary>
/// Chi tiết hạng mục kiểm tra phiếu tiếp nhận — port 1:1 Ser_ReceptionFDtl (9 cột nghiệp vụ).
/// Nguồn canonical: Ser_ReceptionFDtl.cs.
/// </summary>
public class SerReceptionFDtl : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ReceptionFId { get; set; }                       // FK SerReceptionF.Id
    public string ReceptionFNo { get; set; } = "";              // ReceptionFNo — Số phiếu tiếp nhận
    public string ReceptionFAudCode { get; set; } = "";         // ReceptionFAudCode — Mã đầu mục kiểm tra
    public string? ReceptionFAudType { get; set; }              // ReceptionFAudType — Loại đầu mục kiểm tra
    public string? Remark { get; set; }                         // Remark — Ghi chú
    public string? ReceptionFStatusDtl { get; set; }            // ReceptionFStatusDtl — Trạng thái chi tiết
    public string? ReceptionAudStatus { get; set; }             // ReceptionAudStatus — Trạng thái lúc nhận
    public string? DeliveryAudStatus { get; set; }              // DeliveryAudStatus — Trạng thái lúc giao
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối

    [JsonIgnore]
    public SerReceptionF ReceptionF { get; set; } = null!;
}

/// <summary>
/// Ảnh / tệp đính kèm phiếu tiếp nhận — port 1:1 Ser_ReceptionFAttachFile (8 cột nghiệp vụ).
/// Nguồn canonical: Ser_ReceptionFAttachFile.cs.
/// </summary>
public class SerReceptionFAttachFile : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public int ReceptionFId { get; set; }                       // FK SerReceptionF.Id
    public int FileIndex { get; set; }                          // FileIndex — Thứ tự file
    public string ReceptionFNo { get; set; } = "";              // ReceptionFNo — Số phiếu tiếp nhận
    public string? ReceptionFilePath { get; set; }              // ReceptionFilePath — Đường dẫn file
    public string? ReceptionFileName { get; set; }              // ReceptionFileName — Tên file
    public string? ReceptionFileType { get; set; }              // ReceptionFileType — Loại file
    public string? Remark { get; set; }                         // Remark — Ghi chú
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối

    [JsonIgnore]
    public SerReceptionF ReceptionF { get; set; } = null!;
}

/// <summary>
/// Phụ tùng nợ khách hàng (Ordered Out / Backorder) — port 1:1 Ser_Part_OO (13 cột nghiệp vụ + audit).
/// Nguồn canonical: SerPartOOController.cs &amp; Ser_Part_OO.cs.
/// </summary>
public class SerPartOO : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";                // DealerCode — Mã đại lý
    public int PartID { get; set; }                             // PartID — ID phụ tùng
    public string PartCode { get; set; } = "";                  // PartCode — Mã phụ tùng
    public string? VieName { get; set; }                        // VieName — Tên phụ tùng
    public decimal SoLuongNo { get; set; }                      // SoLuongNo — Số lượng nợ khách
    public decimal SoLuongTra { get; set; }                     // SoLuongTra — Số lượng đã trả
    public string? CVDV { get; set; }                           // CVDV — Cố vấn dịch vụ
    public string OOPlateNo { get; set; } = "";                 // OOPlateNo — Biển số xe
    public string? LoaiXe { get; set; }                         // LoaiXe — Loại xe
    public DateTime? NgayDatHang { get; set; }                  // NgayDatHang — Ngày đặt hàng
    public DateTime? NgayVeDuKien { get; set; }                 // NgayVeDuKien — Ngày về dự kiến
    public DateTime? NgayHenTra { get; set; }                   // NgayHenTra — Ngày hẹn trả
    public string? GhiChu { get; set; }                         // GhiChu — Ghi chú
    public DateTime CreatedDate { get; set; } = DateTime.Now;   // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                      // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Phụ tùng chậm luân chuyển đề xuất chia sẻ — port 1:1 Ser_Mst_Part_SP (13 cột nghiệp vụ + audit).
/// Nguồn canonical: SerMstPartSPController.cs &amp; Ser_Mst_Part_SP.cs.
/// </summary>
public class SerMstPartSP : IOrgOwned
{
    public int Id { get; set; }
    public Guid OrgId { get; set; }
    public string DealerCode { get; set; } = "";                // DealerCode — Mã đại lý
    public int PartID { get; set; }                             // PartID — ID phụ tùng
    public string PartCode { get; set; } = "";                  // PartCode — Mã phụ tùng
    public string? VieName { get; set; }                        // VieName — Tên phụ tùng
    public decimal InStockQuantity { get; set; }                // InStockQuantity — Tồn kho
    public decimal MinQuantity { get; set; }                    // MinQuantity — Tồn tối thiểu
    public int KLuanChuyen { get; set; }                        // KLuanChuyen — Số ngày không luân chuyển
    public DateTime? MaxStockInDate { get; set; }               // MaxStockInDate — Ngày nhập kho gần nhất
    public DateTime? MaxStockOutDate { get; set; }              // MaxStockOutDate — Ngày xuất kho gần nhất
    public decimal SSPDQuantityShare { get; set; }            // SSPDQuantityShare — Đang chia sẻ
    public decimal QuantityShare { get; set; }                // QuantityShare — Số lượng chia sẻ
    public string? Unit { get; set; }                           // Unit — Đơn vị tính
    public string? Remark { get; set; }                         // Remark — Ghi chú
    public DateTime CreatedDate { get; set; } = DateTime.Now;   // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                      // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
}

/// <summary>
/// Chi tiết phụ tùng chia sẻ giữa các đại lý — port 1:1 SP_SharePart_Detail (15 cột nghiệp vụ + audit).
/// Nguồn canonical: SPSharePartController.cs &amp; SP_SharePart_Detail.cs.
/// </summary>
public class SPSharePartDetail : IOrgOwned
{
    public int Id { get; set; }                                 // SharePartIDDtl — ID chi tiết chia sẻ PT
    public Guid OrgId { get; set; }
    public int SharePartID { get; set; }                        // SharePartID — ID phiếu chia sẻ PT
    public int PartID { get; set; }                             // PartID — ID phụ tùng
    public string PartCode { get; set; } = "";                  // PartCode — Mã phụ tùng
    public string? VieName { get; set; }                        // VieName — Tên phụ tùng
    public string? Unit { get; set; }                           // Unit — Đơn vị tính
    public decimal QuantityShare { get; set; }                // QuantityShare — Số lượng chia sẻ
    public string DealerCode { get; set; } = "";                // DealerCode — Đại lý chia sẻ
    public string? DealerName { get; set; }                     // DealerName — Tên đại lý chia sẻ
    public string? Remark { get; set; }                         // Remark — Ghi chú
    public decimal SOPrice { get; set; }                      // SOPrice — Giá bán tham chiếu
    public decimal InStockQuantity { get; set; }                // InStockQuantity — Số lượng tồn
    public decimal MinQuantity { get; set; }                    // MinQuantity — Số lượng tồn tối thiểu
    public DateTime CreatedDate { get; set; } = DateTime.Now;   // CreatedDate — Ngày tạo
    public string? CreatedBy { get; set; }                      // CreatedBy — Người tạo
    public DateTime? LogLUDateTime { get; set; }                // LogLUDateTime — Thời gian cập nhật cuối
    public string? LogLUBy { get; set; }                        // LogLUBy — Người cập nhật cuối
}
