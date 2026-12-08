// Tự động trích xuất & chuẩn hóa 100% Controllers + DTOs của MiniService
export const CATALOG_REGISTRY = [
  {
    "id": "btl-bulletin",
    "code": "BtlBulletin",
    "title": "Bản Tin Kỹ Thuật HQ  (Btl_Bulletin)",
    "group": "4. Bảo hành · Chiến dịch · PDI",
    "path": "/btl-bulletin",
    "listPath": "/btl-bulletin/search-hq",
    "createPath": "/btl-bulletin/create-hq",
    "updatePath": "/btl-bulletin/update-hq",
    "updateMethod": "PUT",
    "deletePath": "/btl-bulletin/{bulletinId:int}",
    "exportPath": "/btl-bulletin/export-hq",
    "wrapKey": "Btl_Bulletin",
    "keyParam": "bulletinId",
    "filters": [
      {
        "name": "bulletinNo",
        "label": "bulletinNo",
        "type": "text"
      },
      {
        "name": "bulletinNoHMC",
        "label": "bulletinNoHMC",
        "type": "text"
      },
      {
        "name": "vinNo",
        "label": "vinNo",
        "type": "text"
      },
      {
        "name": "serCode",
        "label": "serCode",
        "type": "text"
      },
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "bulletinID",
        "csName": "BulletinID",
        "label": "BulletinID",
        "type": "number"
      },
      {
        "name": "bulletinNo",
        "csName": "BulletinNo",
        "label": "BulletinNo",
        "type": "text"
      },
      {
        "name": "bulletinNoHMC",
        "csName": "BulletinNoHMC",
        "label": "BulletinNoHMC",
        "type": "text"
      },
      {
        "name": "dateExpired",
        "csName": "DateExpired",
        "label": "DateExpired",
        "type": "date"
      },
      {
        "name": "fileNameAttachment",
        "csName": "FileNameAttachment",
        "label": "FileNameAttachment",
        "type": "text"
      },
      {
        "name": "fileAttachmentBase64",
        "csName": "FileAttachmentBase64",
        "label": "FileAttachmentBase64",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "btl-bulletin-dealer",
    "code": "BtlBulletinDealer",
    "title": "Bản Tin Kỹ Thuật Đại Lý  (Btl_Bulletin)",
    "group": "4. Bảo hành · Chiến dịch · PDI",
    "path": "/btl-bulletin-dealer",
    "listPath": "/btl-bulletin-dealer/search-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "bulletinID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "vin",
        "label": "vin",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "bulletinID",
        "csName": "BulletinID",
        "label": "ID Bản tin",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "bulletinNo",
        "csName": "BulletinNo",
        "label": "Số bản tin nội bộ",
        "type": "text"
      },
      {
        "name": "bulletinNoHMC",
        "csName": "BulletinNoHMC",
        "label": "Số bản tin HMC",
        "type": "text"
      },
      {
        "name": "vinNo",
        "csName": "VinNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "serCode",
        "csName": "SerCode",
        "label": "Mã công việc",
        "type": "text"
      },
      {
        "name": "serName",
        "csName": "SerName",
        "label": "Tên công việc",
        "type": "text"
      },
      {
        "name": "partCode",
        "csName": "PartCode",
        "label": "Mã phụ tùng",
        "type": "text"
      },
      {
        "name": "partName",
        "csName": "PartName",
        "label": "Tên phụ tùng",
        "type": "text"
      },
      {
        "name": "dateExpired",
        "csName": "DateExpired",
        "label": "Ngày hết hạn",
        "type": "date"
      },
      {
        "name": "fileNameAttachment",
        "csName": "FileNameAttachment",
        "label": "Tệp đính kèm",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Ghi chú",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "car-warranty-info",
    "code": "CarWarrantyInformation",
    "title": "Thông Tin Bảo Hành Xe  (Car_Warranty_Information)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/car-warranty-info",
    "listPath": "/car-warranty-info/by-plate-vin",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "vin",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "vin",
        "label": "vin",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "vin",
        "csName": "VIN",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "fullName",
        "csName": "FullName",
        "label": "Chủ sở hữu",
        "type": "text"
      },
      {
        "name": "phoneNo",
        "csName": "PhoneNo",
        "label": "Điện thoại",
        "type": "text"
      },
      {
        "name": "idCardNo",
        "csName": "IDCardNo",
        "label": "CMND / CCCD",
        "type": "text"
      },
      {
        "name": "tradeMarkCode",
        "csName": "TradeMarkCode",
        "label": "Thương hiệu",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Model xe",
        "type": "text"
      },
      {
        "name": "colorName",
        "csName": "ColorName",
        "label": "Màu sơn",
        "type": "text"
      },
      {
        "name": "engineNo",
        "csName": "EngineNo",
        "label": "Số máy",
        "type": "text"
      },
      {
        "name": "batteryNo",
        "csName": "BatteryNo",
        "label": "Số bình điện",
        "type": "text"
      },
      {
        "name": "deliveryDate",
        "csName": "DeliveryDate",
        "label": "Ngày giao xe / ĐKBH",
        "type": "date"
      },
      {
        "name": "warrantyExpiresDate",
        "csName": "WarrantyExpiresDate",
        "label": "Ngày hết hạn BH",
        "type": "date"
      },
      {
        "name": "cusConfirmedWarrantyDate",
        "csName": "CusConfirmedWarrantyDate",
        "label": "Ngày KH xác nhận BH",
        "type": "date"
      },
      {
        "name": "warrantyKM",
        "csName": "WarrantyKM",
        "label": "Km giới hạn BH",
        "type": "number"
      }
    ],
    "actions": []
  },
  {
    "id": "dealer-history-share",
    "code": "DealerHistoryShareMng",
    "title": "Lịch Sử Sửa Chữa Liên Đại Lý  (DealerHistoryShareMng)",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/dealer-history-share",
    "listPath": "/dealer-history-share/search-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/dealer-history-share/export-dl",
    "wrapKey": null,
    "keyParam": "roID",
    "filters": [
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "roID",
        "csName": "ROID",
        "label": "ID Lệnh sửa chữa",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "normalizedRONo",
        "csName": "NormalizedRONo",
        "label": "Số lệnh (RO)",
        "type": "text"
      },
      {
        "name": "dealerName",
        "csName": "DealerName",
        "label": "Đại lý thực hiện",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "tradeMarkName",
        "csName": "TradeMarkName",
        "label": "Thương hiệu",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Model xe",
        "type": "text"
      },
      {
        "name": "colorCode",
        "csName": "ColorCode",
        "label": "Mã màu",
        "type": "text"
      },
      {
        "name": "normalizedCreator",
        "csName": "NormalizedCreator",
        "label": "Cố vấn dịch vụ",
        "type": "text"
      },
      {
        "name": "checkInDate",
        "csName": "CheckInDate",
        "label": "Ngày tiếp nhận",
        "type": "date"
      },
      {
        "name": "actualDeliveryDate",
        "csName": "ActualDeliveryDate",
        "label": "Ngày giao xe",
        "type": "date"
      },
      {
        "name": "cusRequest",
        "csName": "CusRequest",
        "label": "Yêu cầu khách hàng",
        "type": "text"
      },
      {
        "name": "flagClaim",
        "csName": "FlagClaim",
        "label": "Cảnh báo bồi thường BH",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "dlr-mst-dealer-contract-form-print",
    "code": "DlrMstDealerContractFormPrint",
    "title": "Mẫu In Hợp Đồng / Lệnh SC  (Dlr_Mst_DealerContractFormPrint)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/dlr-mst-dealer-contract-form-print",
    "listPath": "/dlr-mst-dealer-contract-form-print/search",
    "createPath": "/dlr-mst-dealer-contract-form-print/save",
    "updatePath": "/dlr-mst-dealer-contract-form-print/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "tempPrint",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "tempPrintType",
        "label": "tempPrintType",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "tempPrint",
        "csName": "TempPrint",
        "label": "TempPrint",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "tempPrintType",
        "csName": "TempPrintType",
        "label": "TempPrintType",
        "type": "text"
      },
      {
        "name": "tempPrintName",
        "csName": "TempPrintName",
        "label": "TempPrintName",
        "type": "text"
      },
      {
        "name": "tempPrintBody",
        "csName": "TempPrintBody",
        "label": "TempPrintBody",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "fileName",
        "csName": "FileName",
        "label": "FileName",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "dlr-pdi-request",
    "code": "DlrPDIRequest",
    "title": "Yêu Cầu PDI Giao Xe  (Dlr_PDIRequest)",
    "group": "4. Bảo hành · Chiến dịch · PDI",
    "path": "/dlr-pdi-request",
    "listPath": "/dlr-pdi-request/search-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/dlr-pdi-request/export-dl",
    "wrapKey": null,
    "keyParam": "dlrPDIReqNo",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "dlrPDIReqNo",
        "label": "dlrPDIReqNo",
        "type": "text"
      },
      {
        "name": "createdDateFrom",
        "label": "createdDateFrom",
        "type": "date"
      },
      {
        "name": "createdDateTo",
        "label": "createdDateTo",
        "type": "date"
      },
      {
        "name": "vin",
        "label": "vin",
        "type": "text"
      },
      {
        "name": "dlrContractNo",
        "label": "dlrContractNo",
        "type": "text"
      },
      {
        "name": "dlrPDIReqStatus",
        "label": "dlrPDIReqStatus",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "dlrPDIReqNo",
        "csName": "DlrPDIReqNo",
        "label": "Số phiếu yêu cầu PDI",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "createdDate",
        "csName": "CreatedDate",
        "label": "Ngày tạo phiếu",
        "type": "date"
      },
      {
        "name": "approvedDate",
        "csName": "ApprovedDate",
        "label": "Ngày duyệt",
        "type": "date"
      },
      {
        "name": "dlrPDIReqStatus",
        "csName": "DlrPDIReqStatus",
        "label": "Trạng thái PDI",
        "type": "text"
      },
      {
        "name": "vinTotal",
        "csName": "VinTotal",
        "label": "Tổng số xe VIN",
        "type": "number"
      },
      {
        "name": "vinFTotal",
        "csName": "VinFTotal",
        "label": "Số xe đã hoàn thành PDI",
        "type": "number"
      },
      {
        "name": "flagAccessory",
        "csName": "FlagAccessory",
        "label": "Lắp phụ kiện",
        "type": "text"
      },
      {
        "name": "createdBy",
        "csName": "CreatedBy",
        "label": "Người tạo",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Ghi chú",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "file-sv-file",
    "code": "FileSvFile",
    "title": "Quản Lý Tệp Đính Kèm  (FileSv_File)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/file-sv-file",
    "listPath": "/file-sv-file/search",
    "createPath": "/file-sv-file/create-local",
    "updatePath": "/file-sv-file/update",
    "updateMethod": "PUT",
    "deletePath": "/file-sv-file/{fileId}",
    "exportPath": null,
    "wrapKey": "FileSv_File",
    "keyParam": "fileId",
    "filters": [
      {
        "name": "fileId",
        "label": "fileId",
        "type": "text"
      },
      {
        "name": "refNo",
        "label": "refNo",
        "type": "text"
      },
      {
        "name": "refType",
        "label": "refType",
        "type": "text"
      },
      {
        "name": "fileFullName",
        "label": "fileFullName",
        "type": "text"
      },
      {
        "name": "flagIsDeleted",
        "label": "flagIsDeleted",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "fileId",
        "csName": "FileId",
        "label": "Mã tệp (FileId)",
        "type": "text"
      },
      {
        "name": "fileFullName",
        "csName": "FileFullName",
        "label": "Tên tệp đầy đủ",
        "type": "text"
      },
      {
        "name": "fileType",
        "csName": "FileType",
        "label": "Định dạng tệp",
        "type": "text"
      },
      {
        "name": "fileSize",
        "csName": "FileSize",
        "label": "Kích thước (bytes)",
        "type": "number"
      },
      {
        "name": "refNo",
        "csName": "RefNo",
        "label": "Số chứng từ tham chiếu",
        "type": "text"
      },
      {
        "name": "refType",
        "csName": "RefType",
        "label": "Loại chứng từ",
        "type": "text"
      },
      {
        "name": "fileUrlLocal",
        "csName": "FileUrlLocal",
        "label": "Đường dẫn nội bộ",
        "type": "text"
      },
      {
        "name": "fileUrlFS",
        "csName": "FileUrlFS",
        "label": "Đường dẫn File Server",
        "type": "text"
      },
      {
        "name": "solutionCode",
        "csName": "SolutionCode",
        "label": "Mã phân hệ",
        "type": "text"
      },
      {
        "name": "flagIsDeleted",
        "csName": "FlagIsDeleted",
        "label": "Đã xóa (0/1)",
        "type": "text"
      },
      {
        "name": "createDTimeUTC",
        "csName": "CreateDTimeUTC",
        "label": "Ngày tải lên",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "createBy",
        "csName": "CreateBy",
        "label": "Người tải lên",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": [],
    "wrapCreateOnly": true,
    "wrapFixed": {
      "TableName": "FileSv_File"
    }
  },
  {
    "id": "jdp-mst-jdpower-term",
    "code": "JDPMstJDPowerTerm",
    "title": "Kỳ Khảo Sát J.D. Power  (JDP_Mst_JDPowerTerm)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/jdp-mst-jdpower-term",
    "listPath": "/jdp-mst-jdpower-term/search-hq",
    "createPath": "/jdp-mst-jdpower-term/create-hq",
    "updatePath": "/jdp-mst-jdpower-term/update-hq",
    "updateMethod": "PUT",
    "deletePath": "/jdp-mst-jdpower-term/{jdpTermCode}",
    "exportPath": "/jdp-mst-jdpower-term/export-hq",
    "wrapKey": "JDP_Mst_JDPowerTerm",
    "keyParam": "jdpTermCode",
    "filters": [
      {
        "name": "jdpTermCode",
        "label": "jdpTermCode",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "jDPTermCode",
        "csName": "JDPTermCode",
        "label": "JDPTermCode",
        "type": "text"
      },
      {
        "name": "jDPTermName",
        "csName": "JDPTermName",
        "label": "JDPTermName",
        "type": "text"
      },
      {
        "name": "jDPStartDate",
        "csName": "JDPStartDate",
        "label": "JDPStartDate",
        "type": "date"
      },
      {
        "name": "jPDEndDate",
        "csName": "JPDEndDate",
        "label": "JPDEndDate",
        "type": "date"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "map-sg-so",
    "code": "MapSGSO",
    "title": "Phân Quyền Nhóm - Đối Tượng  (Map_SG_SO)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/map-sg-so",
    "listPath": "/map-sg-so/search",
    "createPath": "/map-sg-so/save-dl",
    "updatePath": "/map-sg-so/save-dl",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "objectCode",
    "filters": [
      {
        "name": "keyWord",
        "label": "keyWord",
        "type": "text"
      },
      {
        "name": "groupCode",
        "label": "groupCode",
        "type": "text"
      },
      {
        "name": "objectCode",
        "label": "objectCode",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Phân quyền",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "groupCode",
        "csName": "GroupCode",
        "label": "Mã nhóm quyền",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "objectCode",
        "csName": "ObjectCode",
        "label": "Mã đối tượng / Màn hình",
        "type": "text"
      },
      {
        "name": "bizUserType",
        "csName": "BizUserType",
        "label": "Loại người dùng",
        "type": "text"
      },
      {
        "name": "so_ObjectName",
        "csName": "so_ObjectName",
        "label": "Tên màn hình / Chức năng",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "so_ServiceCode",
        "csName": "so_ServiceCode",
        "label": "Mã dịch vụ",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "so_ObjectType",
        "csName": "so_ObjectType",
        "label": "Loại đối tượng",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "so_FlagActive",
        "csName": "so_FlagActive",
        "label": "Trạng thái hiệu lực",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      }
    ],
    "actions": [],
    "wrapArrayKey": "Lst_Map_SG_SO",
    "wrapParentKeys": [
      "GroupCode",
      "DealerCode"
    ]
  },
  {
    "id": "map-sg-su",
    "code": "MapSGSU",
    "title": "Phân Quyền Nhóm - Người Dùng  (Map_SG_SU)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/map-sg-su",
    "listPath": "/map-sg-su/search",
    "createPath": "/map-sg-su/save-dl",
    "updatePath": "/map-sg-su/save-dl",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "userCode",
    "filters": [
      {
        "name": "keyWord",
        "label": "keyWord",
        "type": "text"
      },
      {
        "name": "groupCode",
        "label": "groupCode",
        "type": "text"
      },
      {
        "name": "userCode",
        "label": "userCode",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Phân quyền",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "groupCode",
        "csName": "GroupCode",
        "label": "Mã nhóm quyền",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "userCode",
        "csName": "UserCode",
        "label": "Tài khoản người dùng",
        "type": "text"
      },
      {
        "name": "userName",
        "csName": "UserName",
        "label": "Họ tên người dùng",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "sg_GroupName",
        "csName": "sg_GroupName",
        "label": "Tên nhóm quyền",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "suDealerCode",
        "csName": "SUDealerCode",
        "label": "Đại lý trực thuộc",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "userPhone",
        "csName": "UserPhone",
        "label": "Điện thoại",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "userEmail",
        "csName": "UserEmail",
        "label": "Email",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "suFlagActive",
        "csName": "SUFlagActive",
        "label": "Trạng thái hiệu lực",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": [],
    "wrapArrayKey": "Lst_Map_SG_SU",
    "wrapParentKeys": [
      "GroupCode",
      "DealerCode"
    ]
  },
  {
    "id": "mst-bom",
    "code": "MstBOM",
    "title": "Định Mức Vật Tư BOM  (Mst_BOM)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-bom",
    "listPath": "/mst-bom/search",
    "createPath": "/mst-bom/create",
    "updatePath": "/mst-bom/update",
    "updateMethod": "PUT",
    "deletePath": "/mst-bom/{bomCode}",
    "exportPath": "/mst-bom/export",
    "wrapKey": "Mst_BOM",
    "keyParam": "bOMCode",
    "filters": [
      {
        "name": "bomCode",
        "label": "bomCode",
        "type": "text"
      },
      {
        "name": "bomDesc",
        "label": "bomDesc",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Định mức",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "bOMCode",
        "csName": "BOMCode",
        "label": "Mã định mức BOM",
        "type": "text"
      },
      {
        "name": "bOMDesc",
        "csName": "BOMDesc",
        "label": "Mô tả định mức BOM",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Ghi chú kỹ thuật",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "detailCount",
        "csName": "DetailCount",
        "label": "Số vật tư định mức",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-calendar",
    "code": "MstCalendar",
    "title": "Lịch Làm Việc  (Mst_Calendar)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-calendar",
    "listPath": "/mst-calendar/search",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "date",
    "filters": [
      {
        "name": "year",
        "label": "year",
        "type": "text"
      },
      {
        "name": "calendarType",
        "label": "calendarType",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Lịch",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "calendarType",
        "csName": "CalendarType",
        "label": "Loại lịch làm việc",
        "type": "text"
      },
      {
        "name": "date",
        "csName": "Date",
        "label": "Ngày",
        "type": "date"
      },
      {
        "name": "statusValue",
        "csName": "StatusValue",
        "label": "Trạng thái làm việc (1/0)",
        "type": "text"
      },
      {
        "name": "dayOfWeek",
        "csName": "DayOfWeek",
        "label": "Thứ trong tuần",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "year",
        "csName": "Year",
        "label": "Năm áp dụng",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-car-model-std",
    "code": "MstCarModelStd",
    "title": "Model Xe Tiêu Chuẩn  (Mst_CarModelStd)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-car-model-std",
    "listPath": "/mst-car-model-std/search",
    "createPath": "/mst-car-model-std/create",
    "updatePath": "/mst-car-model-std/update",
    "updateMethod": "PUT",
    "deletePath": "/mst-car-model-std/{modelCode}",
    "exportPath": "/mst-car-model-std/export",
    "wrapKey": null,
    "keyParam": "modelCode",
    "filters": [
      {
        "name": "modelCode",
        "label": "modelCode",
        "type": "text"
      },
      {
        "name": "modelName",
        "label": "modelName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Model",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "modelCode",
        "csName": "ModelCode",
        "label": "Mã Model tiêu chuẩn",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Tên Model tiêu chuẩn",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Ghi chú",
        "type": "text"
      },
      {
        "name": "orgId",
        "csName": "OrgId",
        "label": "Tổ chức",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-compartment",
    "code": "MstCompartment",
    "title": "Danh Mục Loại Khoang Sửa Chữa  (Mst_Compartment)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-compartment",
    "listPath": "/mst-compartment/search",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/mst-compartment/export",
    "wrapKey": null,
    "keyParam": "compartmentCode",
    "filters": [
      {
        "name": "keyWord",
        "label": "keyWord",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "compartmentCode",
        "csName": "CompartmentCode",
        "label": "Mã loại khoang",
        "type": "text"
      },
      {
        "name": "compartmentName",
        "csName": "CompartmentName",
        "label": "Tên loại khoang",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text"
      },
      {
        "name": "cavityType",
        "csName": "CavityType",
        "label": "Nhóm khoang sửa chữa",
        "type": "text"
      },
      {
        "name": "orgId",
        "csName": "OrgId",
        "label": "Mã tổ chức",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-dealer",
    "code": "MstDealer",
    "title": "Danh Mục Đại Lý  (Mst_Dealer)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-dealer",
    "listPath": "/mst-dealer/search",
    "createPath": "/mst-dealer/save",
    "updatePath": "/mst-dealer/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "dealerCode",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "dealerName",
        "label": "dealerName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "areaCode",
        "csName": "AreaCode",
        "label": "AreaCode",
        "type": "text"
      },
      {
        "name": "bUCode",
        "csName": "BUCode",
        "label": "BUCode",
        "type": "text"
      },
      {
        "name": "bUPattern",
        "csName": "BUPattern",
        "label": "BUPattern",
        "type": "text"
      },
      {
        "name": "dealerName",
        "csName": "DealerName",
        "label": "DealerName",
        "type": "text"
      },
      {
        "name": "dealerStatus",
        "csName": "DealerStatus",
        "label": "DealerStatus",
        "type": "text"
      },
      {
        "name": "dealerScale",
        "csName": "DealerScale",
        "label": "DealerScale",
        "type": "text"
      },
      {
        "name": "companyName",
        "csName": "CompanyName",
        "label": "CompanyName",
        "type": "text"
      },
      {
        "name": "companyAddress",
        "csName": "CompanyAddress",
        "label": "CompanyAddress",
        "type": "text"
      },
      {
        "name": "showroomAddress",
        "csName": "ShowroomAddress",
        "label": "ShowroomAddress",
        "type": "text"
      },
      {
        "name": "phoneNo",
        "csName": "PhoneNo",
        "label": "PhoneNo",
        "type": "text"
      },
      {
        "name": "faxNo",
        "csName": "FaxNo",
        "label": "FaxNo",
        "type": "text"
      },
      {
        "name": "garageAddress",
        "csName": "GarageAddress",
        "label": "GarageAddress",
        "type": "text"
      },
      {
        "name": "garagePhoneNo",
        "csName": "GaragePhoneNo",
        "label": "GaragePhoneNo",
        "type": "text"
      },
      {
        "name": "garageFaxNo",
        "csName": "GarageFaxNo",
        "label": "GarageFaxNo",
        "type": "text"
      },
      {
        "name": "directorName",
        "csName": "DirectorName",
        "label": "DirectorName",
        "type": "text"
      },
      {
        "name": "directorPhoneNo",
        "csName": "DirectorPhoneNo",
        "label": "DirectorPhoneNo",
        "type": "text"
      },
      {
        "name": "directorEmail",
        "csName": "DirectorEmail",
        "label": "DirectorEmail",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "mst-dealer-bank-account",
    "code": "MstDealerBankAccount",
    "title": "Tài Khoản Ngân Hàng Đại Lý  (Mst_DealerBankAccount)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-dealer-bank-account",
    "listPath": "/mst-dealer-bank-account/search",
    "createPath": "/mst-dealer-bank-account/create",
    "updatePath": "/mst-dealer-bank-account/update",
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "dealerCode",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "accountNo",
        "label": "accountNo",
        "type": "text"
      },
      {
        "name": "bankName",
        "label": "bankName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "accountNo",
        "csName": "AccountNo",
        "label": "AccountNo",
        "type": "text"
      },
      {
        "name": "idx",
        "csName": "Idx",
        "label": "Idx",
        "type": "number"
      },
      {
        "name": "accountName",
        "csName": "AccountName",
        "label": "AccountName",
        "type": "text"
      },
      {
        "name": "accountBankName",
        "csName": "AccountBankName",
        "label": "AccountBankName",
        "type": "text"
      },
      {
        "name": "accountBankBin",
        "csName": "AccountBankBin",
        "label": "AccountBankBin",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "mst-dealer-target",
    "code": "MstDealerTarget",
    "title": "Chỉ Tiêu Kinh Doanh Đại Lý  (Mst_DealerTarget)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-dealer-target",
    "listPath": "/mst-dealer-target/search-hq",
    "createPath": "/mst-dealer-target/save-hq",
    "updatePath": "/mst-dealer-target/save-hq",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": "Mst_DealerTarget",
    "keyParam": "targetYear",
    "filters": [
      {
        "name": "targetYear",
        "label": "targetYear",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Chỉ tiêu",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "targetYear",
        "csName": "TargetYear",
        "label": "Năm chỉ tiêu",
        "type": "text"
      },
      {
        "name": "createdBy",
        "csName": "CreatedBy",
        "label": "Người lập",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "createdDateTime",
        "csName": "CreatedDateTime",
        "label": "Ngày lập",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "updateBy",
        "csName": "UpdateBy",
        "label": "Người sửa",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "updateDateTime",
        "csName": "UpdateDateTime",
        "label": "Ngày sửa",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Cập nhật bởi",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-dealer-target-type",
    "code": "MstDealerTargetType",
    "title": "Loại Chỉ Tiêu Đại Lý  (Mst_DealerTargetType)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-dealer-target-type",
    "listPath": "/mst-dealer-target-type/search",
    "createPath": "/mst-dealer-target-type/save",
    "updatePath": "/mst-dealer-target-type/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "targetTypeCode",
    "filters": [
      {
        "name": "targetTypeCode",
        "label": "targetTypeCode",
        "type": "text"
      },
      {
        "name": "targetTypeName",
        "label": "targetTypeName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "targetTypeCode",
        "csName": "TargetTypeCode",
        "label": "TargetTypeCode",
        "type": "text"
      },
      {
        "name": "idx",
        "csName": "Idx",
        "label": "Idx",
        "type": "number"
      },
      {
        "name": "targetTypeName",
        "csName": "TargetTypeName",
        "label": "TargetTypeName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "mst-delivery-form",
    "code": "MstDeliveryForm",
    "title": "Hình Thức Đặt Hàng  (Mst_DeliveryForm)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-delivery-form",
    "listPath": "/mst-delivery-form/search",
    "createPath": "/mst-delivery-form/save",
    "updatePath": "/mst-delivery-form/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "deliveryFormCode",
    "filters": [
      {
        "name": "deliveryFormCode",
        "label": "deliveryFormCode",
        "type": "text"
      },
      {
        "name": "deliveryFormName",
        "label": "deliveryFormName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "deliveryFormCode",
        "csName": "DeliveryFormCode",
        "label": "Mã hình thức giao hàng",
        "type": "text"
      },
      {
        "name": "deliveryFormName",
        "csName": "DeliveryFormName",
        "label": "Tên hình thức đặt/giao hàng",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "orgId",
        "csName": "OrgId",
        "label": "Mã tổ chức",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "leadTimeDays",
        "csName": "LeadTimeDays",
        "label": "Thời gian giao dự kiến (ngày)",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-delivery-location",
    "code": "MstDeliveryLocation",
    "title": "Địa Điểm Giao Nhận  (Mst_DeliveryLocation)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-delivery-location",
    "listPath": "/mst-delivery-location/search-dl",
    "createPath": "/mst-delivery-location/create",
    "updatePath": "/mst-delivery-location/update",
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/mst-delivery-location/export",
    "wrapKey": null,
    "keyParam": "deliveryLocationCode",
    "filters": [
      {
        "name": "deliveryLocationCode",
        "label": "deliveryLocationCode",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "deliveryLocationName",
        "label": "deliveryLocationName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "deliveryLocationCode",
        "csName": "DeliveryLocationCode",
        "label": "DeliveryLocationCode",
        "type": "text"
      },
      {
        "name": "deliveryLocationName",
        "csName": "DeliveryLocationName",
        "label": "DeliveryLocationName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "dealerName",
        "csName": "DealerName",
        "label": "DealerName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "mst-district",
    "code": "MstDistrict",
    "title": "Danh Mục Quận Huyện  (Mst_District)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-district",
    "listPath": "/mst-district/search",
    "createPath": "/mst-district/save",
    "updatePath": "/mst-district/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "districtCode",
    "filters": [
      {
        "name": "provinceCode",
        "label": "provinceCode",
        "type": "text"
      },
      {
        "name": "districtCode",
        "label": "districtCode",
        "type": "text"
      },
      {
        "name": "districtName",
        "label": "districtName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      },
      {
        "name": "createdDate",
        "label": "createdDate",
        "type": "date"
      },
      {
        "name": "createdBy",
        "label": "createdBy",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Quận/Huyện",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "provinceCode",
        "csName": "ProvinceCode",
        "label": "Mã Tỉnh/TP",
        "type": "text"
      },
      {
        "name": "districtCode",
        "csName": "DistrictCode",
        "label": "Mã Quận/Huyện",
        "type": "text"
      },
      {
        "name": "districtName",
        "csName": "DistrictName",
        "label": "Tên Quận/Huyện",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "createdDate",
        "csName": "CreatedDate",
        "label": "Ngày tạo",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "createdBy",
        "csName": "CreatedBy",
        "label": "Người tạo",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-order-complain-image-type",
    "code": "MstOrderComplainImageType",
    "title": "Loại Ảnh Khiếu Nại  (Mst_OrderComplainImageType)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-order-complain-image-type",
    "listPath": "/mst-order-complain-image-type/search",
    "createPath": "/mst-order-complain-image-type/save",
    "updatePath": "/mst-order-complain-image-type/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": "/mst-order-complain-image-type/export",
    "wrapKey": null,
    "keyParam": "orderComplainImageType",
    "filters": [
      {
        "name": "orderComplainTypeCode",
        "label": "orderComplainTypeCode",
        "type": "text"
      },
      {
        "name": "orderComplainTypeName",
        "label": "orderComplainTypeName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "orderComplainImageType",
        "csName": "OrderComplainImageType",
        "label": "Mã loại ảnh khiếu nại",
        "type": "text"
      },
      {
        "name": "orderComplainImageName",
        "csName": "OrderComplainImageName",
        "label": "Tên loại ảnh khiếu nại",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "orgId",
        "csName": "OrgId",
        "label": "Mã tổ chức",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "maxFiles",
        "csName": "MaxFiles",
        "label": "Số lượng ảnh tối đa",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "logLUDTime",
        "csName": "LogLUDTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-order-complain-type",
    "code": "MstOrderComplainType",
    "title": "Phân Loại Khiếu Nại  (Mst_OrderComplainType)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-order-complain-type",
    "listPath": "/mst-order-complain-type/search",
    "createPath": "/mst-order-complain-type/save",
    "updatePath": "/mst-order-complain-type/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": "/mst-order-complain-type/export",
    "wrapKey": null,
    "keyParam": "orderComplainType",
    "filters": [
      {
        "name": "orderComplainType",
        "label": "orderComplainType",
        "type": "text"
      },
      {
        "name": "orderComplainTypeName",
        "label": "orderComplainTypeName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "orderComplainType",
        "csName": "OrderComplainType",
        "label": "Mã phân loại khiếu nại",
        "type": "text"
      },
      {
        "name": "orderComplainTypeName",
        "csName": "OrderComplainTypeName",
        "label": "Tên phân loại khiếu nại",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "orgId",
        "csName": "OrgId",
        "label": "Mã tổ chức",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "slaHours",
        "csName": "SlaHours",
        "label": "SLA xử lý (giờ)",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "logLUDTime",
        "csName": "LogLUDTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-param",
    "code": "MstParam",
    "title": "Tham Số Hệ Thống  (Mst_Param)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-param",
    "listPath": "/mst-param/search-dl",
    "createPath": "/mst-param/save",
    "updatePath": "/mst-param/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": "/mst-param/export-hq",
    "wrapKey": null,
    "keyParam": "paramCode",
    "filters": [
      {
        "name": "paramCode",
        "label": "paramCode",
        "type": "text"
      },
      {
        "name": "paramType",
        "label": "paramType",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "paramValue",
        "label": "paramValue",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "paramCode",
        "csName": "ParamCode",
        "label": "Mã tham số",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "paramValue",
        "csName": "ParamValue",
        "label": "Giá trị tham số",
        "type": "text"
      },
      {
        "name": "paramType",
        "csName": "ParamType",
        "label": "Nhóm loại tham số",
        "type": "text"
      },
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Bản ghi",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "description",
        "csName": "Description",
        "label": "Mô tả tham số",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": [],
    "wrapArrayKey": "Lst_Mst_Param"
  },
  {
    "id": "mst-plate-color",
    "code": "MstPlateColor",
    "title": "Màu Biển Số  (Mst_PlateColor)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-plate-color",
    "listPath": "/mst-plate-color/search",
    "createPath": "/mst-plate-color/save",
    "updatePath": "/mst-plate-color/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "plateColorCode",
    "filters": [
      {
        "name": "plateColorCode",
        "label": "plateColorCode",
        "type": "text"
      },
      {
        "name": "plateColorName",
        "label": "plateColorName",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "plateColorCode",
        "csName": "PlateColorCode",
        "label": "Mã màu biển số",
        "type": "text"
      },
      {
        "name": "plateColorName",
        "csName": "PlateColorName",
        "label": "Tên màu biển số",
        "type": "text"
      },
      {
        "name": "colorHexCode",
        "csName": "ColorHexCode",
        "label": "Mã màu Hex",
        "type": "text"
      },
      {
        "name": "usageScope",
        "csName": "UsageScope",
        "label": "Đối tượng sử dụng xe",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "orgId",
        "csName": "OrgId",
        "label": "Mã tổ chức",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Ghi chú",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-province",
    "code": "MstProvince",
    "title": "Danh Mục Tỉnh Thành Phố  (Mst_Province)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-province",
    "listPath": "/mst-province/search",
    "createPath": "/mst-province/save",
    "updatePath": "/mst-province/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "provinceCode",
    "filters": [
      {
        "name": "provinceCode",
        "label": "provinceCode",
        "type": "text"
      },
      {
        "name": "provinceName",
        "label": "provinceName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      },
      {
        "name": "createdDate",
        "label": "createdDate",
        "type": "date"
      },
      {
        "name": "createdBy",
        "label": "createdBy",
        "type": "text"
      },
      {
        "name": "areaCode",
        "label": "areaCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Tỉnh/TP",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "provinceCode",
        "csName": "ProvinceCode",
        "label": "Mã Tỉnh/Thành phố",
        "type": "text"
      },
      {
        "name": "areaCode",
        "csName": "AreaCode",
        "label": "Mã khu vực",
        "type": "text"
      },
      {
        "name": "provinceName",
        "csName": "ProvinceName",
        "label": "Tên Tỉnh/Thành phố",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "createdDate",
        "csName": "CreatedDate",
        "label": "Ngày tạo",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "createdBy",
        "csName": "CreatedBy",
        "label": "Người tạo",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-ser-app-type",
    "code": "MstSerAppType",
    "title": "Loại Cuộc Hẹn Dịch Vụ  (Mst_Ser_AppType)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-ser-app-type",
    "listPath": "/mst-ser-app-type/search",
    "createPath": "/mst-ser-app-type/save",
    "updatePath": "/mst-ser-app-type/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "appTypeCode",
    "filters": [
      {
        "name": "appTypeCode",
        "label": "appTypeCode",
        "type": "text"
      },
      {
        "name": "appTypeName",
        "label": "appTypeName",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "appTypeCode",
        "csName": "AppTypeCode",
        "label": "Mã loại cuộc hẹn",
        "type": "text"
      },
      {
        "name": "appTypeName",
        "csName": "AppTypeName",
        "label": "Tên loại cuộc hẹn dịch vụ",
        "type": "text"
      },
      {
        "name": "defaultDurationMin",
        "csName": "DefaultDurationMin",
        "label": "Thời lượng mặc định (phút)",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "priorityLevel",
        "csName": "PriorityLevel",
        "label": "Mức ưu tiên",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "orgId",
        "csName": "OrgId",
        "label": "Tổ chức",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Mô tả nghiệp vụ",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-staff",
    "code": "MstStaff",
    "title": "Danh Mục Nhân Sự  (Mst_Staff)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-staff",
    "listPath": "/mst-staff/search",
    "createPath": "/mst-staff/save",
    "updatePath": "/mst-staff/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "staffCode",
    "filters": [
      {
        "name": "staffCode",
        "label": "staffCode",
        "type": "text"
      },
      {
        "name": "staffName",
        "label": "staffName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Nhân sự",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "staffCode",
        "csName": "StaffCode",
        "label": "Mã nhân sự",
        "type": "text"
      },
      {
        "name": "staffName",
        "csName": "StaffName",
        "label": "Tên nhân sự",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "department",
        "csName": "Department",
        "label": "Bộ phận / Xưởng",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "roleTitle",
        "csName": "RoleTitle",
        "label": "Chức danh",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "mst-vin-model-orginal",
    "code": "MstVINModelOrginal",
    "title": "Nguồn Gốc & Model Theo VIN  (Mst_VINModelOrginal)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/mst-vin-model-orginal",
    "listPath": "/mst-vin-model-orginal/search",
    "createPath": "/mst-vin-model-orginal/create",
    "updatePath": "/mst-vin-model-orginal/update",
    "updateMethod": "PUT",
    "deletePath": "/mst-vin-model-orginal/{vinCode}",
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "vinCode",
    "filters": [
      {
        "name": "modelCode",
        "label": "modelCode",
        "type": "text"
      },
      {
        "name": "keyWork",
        "label": "keyWork",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      },
      {
        "name": "orginalCode",
        "label": "orginalCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "vINCode",
        "csName": "VINCode",
        "label": "VINCode",
        "type": "text"
      },
      {
        "name": "modelCode",
        "csName": "ModelCode",
        "label": "ModelCode",
        "type": "text"
      },
      {
        "name": "orginalCode",
        "csName": "OrginalCode",
        "label": "OrginalCode",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "npp-search-car",
    "code": "NPPSearchCar",
    "title": "NPP Tra Cứu Xe  (NPPSearchCar)",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/npp-search-car",
    "listPath": "/npp-search-car/search-hq",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/npp-search-car/export-hq",
    "wrapKey": null,
    "keyParam": "frameNo",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "isHyundai",
        "label": "isHyundai",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "dealerName",
        "csName": "DealerName",
        "label": "Tên đại lý",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "engineNo",
        "csName": "EngineNo",
        "label": "Số máy",
        "type": "text"
      },
      {
        "name": "tradeMarkCode",
        "csName": "TradeMarkCode",
        "label": "Thương hiệu",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Model xe",
        "type": "text"
      },
      {
        "name": "productYear",
        "csName": "ProductYear",
        "label": "Năm sản xuất",
        "type": "number"
      },
      {
        "name": "colorCode",
        "csName": "ColorCode",
        "label": "Mã màu",
        "type": "text"
      },
      {
        "name": "dateBuyCar",
        "csName": "DateBuyCar",
        "label": "Ngày mua xe",
        "type": "date"
      },
      {
        "name": "warrantyRegistrationDate",
        "csName": "WarrantyRegistrationDate",
        "label": "Ngày đăng ký BH",
        "type": "date"
      },
      {
        "name": "warrantyExpiresDate",
        "csName": "WarrantyExpiresDate",
        "label": "Ngày hết hạn BH",
        "type": "date"
      },
      {
        "name": "provinceName",
        "csName": "ProvinceName",
        "label": "Tỉnh / Thành phố",
        "type": "text"
      },
      {
        "name": "districtName",
        "csName": "DistrictName",
        "label": "Quận / Huyện",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "oshcc",
    "code": "OSHCC",
    "title": "Tích Hợp Tổng Đài CSKH OSHCC",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/oshcc",
    "listPath": "/oshcc/ro-history",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "roNo",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "dealerName",
        "csName": "DealerName",
        "label": "Tên đại lý",
        "type": "text"
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số lệnh sửa chữa",
        "type": "text"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "Tên khách hàng",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "modelCode",
        "csName": "ModelCode",
        "label": "Mã Model",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Tên Model",
        "type": "text"
      },
      {
        "name": "km",
        "csName": "Km",
        "label": "Số Km",
        "type": "number"
      },
      {
        "name": "creator",
        "csName": "Creator",
        "label": "Cố vấn dịch vụ",
        "type": "text"
      },
      {
        "name": "checkInDate",
        "csName": "CheckInDate",
        "label": "Ngày tiếp nhận",
        "type": "date"
      },
      {
        "name": "actualDeliveryDate",
        "csName": "ActualDeliveryDate",
        "label": "Ngày giao xe",
        "type": "date"
      },
      {
        "name": "cusRequest",
        "csName": "CusRequest",
        "label": "Nội dung yêu cầu",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ro-search-info",
    "code": "ROSearchInfo",
    "title": "Tra Cứu Trạng Thái Lệnh Sửa Chữa  (ROSearchInfo)",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ro-search-info",
    "listPath": "/ro-search-info/search-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "roID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "checkInDateFrom",
        "label": "checkInDateFrom",
        "type": "date"
      },
      {
        "name": "checkInDateTo",
        "label": "checkInDateTo",
        "type": "date"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "flagChoSua",
        "label": "flagChoSua",
        "type": "text"
      },
      {
        "name": "flagDangSua",
        "label": "flagDangSua",
        "type": "text"
      },
      {
        "name": "flagRepaired",
        "label": "flagRepaired",
        "type": "text"
      },
      {
        "name": "flagCheckEnd",
        "label": "flagCheckEnd",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "roID",
        "csName": "ROID",
        "label": "ID RO",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số lệnh sửa chữa",
        "type": "text"
      },
      {
        "name": "roRONo",
        "csName": "RORONo",
        "label": "Mã lệnh nội bộ",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "Khách hàng",
        "type": "text"
      },
      {
        "name": "colorCode",
        "csName": "ColorCode",
        "label": "Mã màu",
        "type": "text"
      },
      {
        "name": "trademarkNameModel",
        "csName": "TrademarkNameModel",
        "label": "Hiệu / Model xe",
        "type": "text"
      },
      {
        "name": "creatorName",
        "csName": "CreatorName",
        "label": "Cố vấn dịch vụ",
        "type": "text"
      },
      {
        "name": "checkInDate",
        "csName": "CheckInDate",
        "label": "Ngày tiếp nhận",
        "type": "date"
      },
      {
        "name": "planedDeliveryDate",
        "csName": "PlanedDeliveryDate",
        "label": "Dự kiến giao xe",
        "type": "date"
      },
      {
        "name": "paidCreatedDate",
        "csName": "PaidCreatedDate",
        "label": "Ngày thanh toán",
        "type": "date"
      },
      {
        "name": "statusName",
        "csName": "StatusName",
        "label": "Trạng thái xưởng",
        "type": "text"
      },
      {
        "name": "cusRequest",
        "csName": "CusRequest",
        "label": "Yêu cầu khách hàng",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "repair-order",
    "code": "RepairOrder",
    "title": "In & Xuất Biểu Mẫu RO (16 Actions)",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/repair-order",
    "listPath": "/repair-order/templates",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "action",
    "filters": [],
    "fields": [
      {
        "name": "action",
        "csName": "Action",
        "label": "Mã thao tác in/xuất",
        "type": "text"
      },
      {
        "name": "tempPrintType",
        "csName": "TempPrintType",
        "label": "Mã biểu mẫu in",
        "type": "text"
      },
      {
        "name": "payloadKind",
        "csName": "PayloadKind",
        "label": "Loại dữ liệu",
        "type": "text"
      },
      {
        "name": "title",
        "csName": "Title",
        "label": "Tên biểu mẫu nghiệp vụ",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý áp dụng",
        "type": "text"
      },
      {
        "name": "roID",
        "csName": "ROID",
        "label": "ID RO mẫu",
        "type": "number"
      },
      {
        "name": "formatType",
        "csName": "FormatType",
        "label": "Định dạng xuất (PDF/XLSX/DOCX)",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "req-part-price",
    "code": "ReqPartPrice",
    "title": "Đề Nghị Cung Cấp Giá Phụ Tùng  (Req_PartPrice)",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/req-part-price",
    "listPath": "/req-part-price/search-dl",
    "createPath": "/req-part-price/create-dl",
    "updatePath": "/req-part-price/update-dl",
    "updateMethod": "PUT",
    "deletePath": "/req-part-price/delete-dl/{reqPartPriceNo}",
    "exportPath": "/req-part-price/export-dl",
    "wrapKey": "Req_PartPrice",
    "keyParam": "reqPartPriceNo",
    "filters": [
      {
        "name": "reqPartPriceNo",
        "label": "reqPartPriceNo",
        "type": "text"
      },
      {
        "name": "createDTimeFrom",
        "label": "createDTimeFrom",
        "type": "date"
      },
      {
        "name": "createDTimeTo",
        "label": "createDTimeTo",
        "type": "date"
      },
      {
        "name": "dmsReqPartPriceStatus",
        "label": "dmsReqPartPriceStatus",
        "type": "text"
      },
      {
        "name": "tstReqPartPriceStatus",
        "label": "tstReqPartPriceStatus",
        "type": "text"
      },
      {
        "name": "dmsPartCode",
        "label": "dmsPartCode",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "reqPartPriceNo",
        "csName": "ReqPartPriceNo",
        "label": "Số phiếu đề nghị giá",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "description",
        "csName": "Description",
        "label": "Diễn giải đề nghị",
        "type": "text"
      },
      {
        "name": "flagIsCheck",
        "csName": "FlagIsCheck",
        "label": "Gửi duyệt ngay (1/0)",
        "type": "text"
      },
      {
        "name": "tstReqPartPriceID",
        "csName": "TSTReqPartPriceID",
        "label": "ID TST phản hồi",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "dmsReqPartPriceStatusName",
        "csName": "DMSReqPartPriceStatusName",
        "label": "Trạng thái DMS",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "tstReqPartPriceStatusName",
        "csName": "TSTReqPartPriceStatusName",
        "label": "Trạng thái TST",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "createDTime",
        "csName": "CreateDTime",
        "label": "Ngày tạo phiếu",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "createBy",
        "csName": "CreateBy",
        "label": "Người tạo",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "tstSentDate",
        "csName": "TSTSentDate",
        "label": "Ngày gửi TST",
        "type": "date",
        "readOnly": true
      }
    ],
    "actions": [
      {
        "label": "{reqPartPriceNo}",
        "sub": "send-dl/{reqPartPriceNo}"
      }
    ]
  },
  {
    "id": "sp-share-part",
    "code": "SPSharePart",
    "title": "Phụ Tùng Chia Sẻ Giữa Các Đại Lý",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/sp-share-part",
    "listPath": "/sp-share-part/search",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/sp-share-part/export",
    "wrapKey": null,
    "keyParam": "sharePartIDDtl",
    "filters": [
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      },
      {
        "name": "partName",
        "label": "partName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "sharePartIDDtl",
        "csName": "SharePartIDDtl",
        "label": "ID Chi tiết chia sẻ",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "sharePartID",
        "csName": "SharePartID",
        "label": "ID Đợt chia sẻ",
        "type": "number"
      },
      {
        "name": "partID",
        "csName": "PartID",
        "label": "ID Phụ tùng",
        "type": "number"
      },
      {
        "name": "partCode",
        "csName": "PartCode",
        "label": "Mã phụ tùng",
        "type": "text"
      },
      {
        "name": "vieName",
        "csName": "VieName",
        "label": "Tên phụ tùng",
        "type": "text"
      },
      {
        "name": "unit",
        "csName": "Unit",
        "label": "Đơn vị tính",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý chia sẻ",
        "type": "text"
      },
      {
        "name": "dealerName",
        "csName": "DealerName",
        "label": "Tên đại lý chia sẻ",
        "type": "text"
      },
      {
        "name": "quantityShare",
        "csName": "QuantityShare",
        "label": "SL đề xuất chia sẻ",
        "type": "number"
      },
      {
        "name": "inStockQuantity",
        "csName": "InStockQuantity",
        "label": "Tồn kho thực tế",
        "type": "number"
      },
      {
        "name": "minQuantity",
        "csName": "MinQuantity",
        "label": "Tồn tối thiểu",
        "type": "number"
      },
      {
        "name": "sOPrice",
        "csName": "SOPrice",
        "label": "Giá bán đề xuất",
        "type": "number"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Ghi chú",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "search-ro",
    "code": "SearchRO",
    "title": "Tra Cứu RO Đại Lý",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/search-ro",
    "listPath": "/search-ro/search-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "roID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "checkInDateFrom",
        "label": "checkInDateFrom",
        "type": "date"
      },
      {
        "name": "checkInDateTo",
        "label": "checkInDateTo",
        "type": "date"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "userName",
        "label": "userName",
        "type": "text"
      },
      {
        "name": "flagChoSua",
        "label": "flagChoSua",
        "type": "text"
      },
      {
        "name": "flagDangSua",
        "label": "flagDangSua",
        "type": "text"
      },
      {
        "name": "flagRepaired",
        "label": "flagRepaired",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "roID",
        "csName": "ROID",
        "label": "ID RO",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số lệnh sửa chữa",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "Tên khách hàng",
        "type": "text"
      },
      {
        "name": "trademarkNameModel",
        "csName": "TrademarkNameModel",
        "label": "Thương hiệu - Model",
        "type": "text"
      },
      {
        "name": "creatorName",
        "csName": "CreatorName",
        "label": "Cố vấn dịch vụ",
        "type": "text"
      },
      {
        "name": "checkInDate",
        "csName": "CheckInDate",
        "label": "Ngày tiếp nhận",
        "type": "date"
      },
      {
        "name": "planedDeliveryDate",
        "csName": "PlanedDeliveryDate",
        "label": "Dự kiến giao xe",
        "type": "date"
      },
      {
        "name": "actualDeliveryDate",
        "csName": "ActualDeliveryDate",
        "label": "Ngày giao thực tế",
        "type": "date"
      },
      {
        "name": "paidCreatedDate",
        "csName": "PaidCreatedDate",
        "label": "Ngày thu tiền",
        "type": "date"
      },
      {
        "name": "status",
        "csName": "Status",
        "label": "Mã trạng thái",
        "type": "text"
      },
      {
        "name": "statusName",
        "csName": "StatusName",
        "label": "Trạng thái",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "search-ro-npp",
    "code": "SearchRONPP",
    "title": "Tra Cứu RO NPP (HQ)",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/search-ro-npp",
    "listPath": "/search-ro-npp/search-hq",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/search-ro-npp/export-hq",
    "wrapKey": null,
    "keyParam": "roID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "checkInDateFrom",
        "label": "checkInDateFrom",
        "type": "date"
      },
      {
        "name": "checkInDateTo",
        "label": "checkInDateTo",
        "type": "date"
      },
      {
        "name": "actualDeliveryDateFrom",
        "label": "actualDeliveryDateFrom",
        "type": "date"
      },
      {
        "name": "actualDeliveryDateTo",
        "label": "actualDeliveryDateTo",
        "type": "date"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "flagChoSua",
        "label": "flagChoSua",
        "type": "text"
      },
      {
        "name": "flagDangSua",
        "label": "flagDangSua",
        "type": "text"
      },
      {
        "name": "flagRepaired",
        "label": "flagRepaired",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "roID",
        "csName": "ROID",
        "label": "ID RO",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số lệnh sửa chữa",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "Khách hàng",
        "type": "text"
      },
      {
        "name": "trademarkNameModel",
        "csName": "TrademarkNameModel",
        "label": "Thương hiệu - Model",
        "type": "text"
      },
      {
        "name": "creator",
        "csName": "Creator",
        "label": "Người lập lệnh",
        "type": "text"
      },
      {
        "name": "checkInDate",
        "csName": "CheckInDate",
        "label": "Ngày tiếp nhận",
        "type": "date"
      },
      {
        "name": "planedDeliveryDate",
        "csName": "PlanedDeliveryDate",
        "label": "Dự kiến giao",
        "type": "date"
      },
      {
        "name": "actualDeliveryDate",
        "csName": "ActualDeliveryDate",
        "label": "Thực tế giao",
        "type": "date"
      },
      {
        "name": "status",
        "csName": "Status",
        "label": "Mã trạng thái",
        "type": "text"
      },
      {
        "name": "statusName",
        "csName": "StatusName",
        "label": "Trạng thái",
        "type": "text"
      },
      {
        "name": "cusRequest",
        "csName": "CusRequest",
        "label": "Yêu cầu khách hàng",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-app",
    "code": "SerApp",
    "title": "Lịch Hẹn Dịch Vụ  (Ser_App)",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/ser-app",
    "listPath": "/ser-app/search-dl",
    "createPath": "/ser-app/create",
    "updatePath": "/ser-app/update",
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-app/export-dl",
    "wrapKey": "Ser_App",
    "keyParam": "appId",
    "filters": [
      {
        "name": "appNo",
        "label": "appNo",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "appTypeCode",
        "label": "appTypeCode",
        "type": "text"
      },
      {
        "name": "appStatus",
        "label": "appStatus",
        "type": "text"
      },
      {
        "name": "cavityId",
        "label": "cavityId",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "dateFrom",
        "label": "dateFrom",
        "type": "date"
      },
      {
        "name": "dateTo",
        "label": "dateTo",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "appId",
        "csName": "AppId",
        "label": "AppId",
        "type": "number"
      },
      {
        "name": "appNo",
        "csName": "AppNo",
        "label": "AppNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "rOID",
        "csName": "ROID",
        "label": "ROID",
        "type": "number"
      },
      {
        "name": "cusID",
        "csName": "CusID",
        "label": "CusID",
        "type": "number"
      },
      {
        "name": "carID",
        "csName": "CarID",
        "label": "CarID",
        "type": "number"
      },
      {
        "name": "cavityID",
        "csName": "CavityID",
        "label": "CavityID",
        "type": "text"
      },
      {
        "name": "appTypeCode",
        "csName": "AppTypeCode",
        "label": "AppTypeCode",
        "type": "text"
      },
      {
        "name": "appDateTime",
        "csName": "AppDateTime",
        "label": "AppDateTime",
        "type": "date"
      },
      {
        "name": "appTime",
        "csName": "AppTime",
        "label": "AppTime",
        "type": "text"
      },
      {
        "name": "appDateTimeFrom",
        "csName": "AppDateTimeFrom",
        "label": "AppDateTimeFrom",
        "type": "date"
      },
      {
        "name": "appTimeFrom",
        "csName": "AppTimeFrom",
        "label": "AppTimeFrom",
        "type": "text"
      },
      {
        "name": "cusRequest",
        "csName": "CusRequest",
        "label": "CusRequest",
        "type": "text"
      },
      {
        "name": "cVDVCode",
        "csName": "CVDVCode",
        "label": "CVDVCode",
        "type": "text"
      },
      {
        "name": "engineerName",
        "csName": "EngineerName",
        "label": "EngineerName",
        "type": "text"
      },
      {
        "name": "insNo",
        "csName": "InsNo",
        "label": "InsNo",
        "type": "text"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      },
      {
        "name": "source",
        "csName": "Source",
        "label": "Source",
        "type": "text"
      }
    ],
    "actions": [
      {
        "label": "confirm",
        "sub": "{appId:int}/confirm"
      },
      {
        "label": "cancel",
        "sub": "{appId:int}/cancel"
      }
    ]
  },
  {
    "id": "ser-assignment-work",
    "code": "SerAssignmentWork",
    "title": "Phân Công Công Việc KTV  (Ser_AssignmentWork)",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ser-assignment-work",
    "listPath": "/ser-assignment-work/search-dl",
    "createPath": "/ser-assignment-work/create-dl",
    "updatePath": "/ser-assignment-work/update-dl",
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "rOID",
    "filters": [
      {
        "name": "roNo",
        "label": "roNo",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "rOID",
        "csName": "ROID",
        "label": "ROID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "sCCPlanStartDTime",
        "csName": "SCCPlanStartDTime",
        "label": "SCCPlanStartDTime",
        "type": "date"
      },
      {
        "name": "sCCActualStartDTime",
        "csName": "SCCActualStartDTime",
        "label": "SCCActualStartDTime",
        "type": "date"
      },
      {
        "name": "sCCPlanFinishDTime",
        "csName": "SCCPlanFinishDTime",
        "label": "SCCPlanFinishDTime",
        "type": "date"
      },
      {
        "name": "sCCActualFinishDTime",
        "csName": "SCCActualFinishDTime",
        "label": "SCCActualFinishDTime",
        "type": "date"
      },
      {
        "name": "sCCCavityID",
        "csName": "SCCCavityID",
        "label": "SCCCavityID",
        "type": "number"
      },
      {
        "name": "sCDPlanStartDTime",
        "csName": "SCDPlanStartDTime",
        "label": "SCDPlanStartDTime",
        "type": "date"
      },
      {
        "name": "sCDActualStartDTime",
        "csName": "SCDActualStartDTime",
        "label": "SCDActualStartDTime",
        "type": "date"
      },
      {
        "name": "sCDPlanFinishDTime",
        "csName": "SCDPlanFinishDTime",
        "label": "SCDPlanFinishDTime",
        "type": "date"
      },
      {
        "name": "sCDActualFinishDTime",
        "csName": "SCDActualFinishDTime",
        "label": "SCDActualFinishDTime",
        "type": "date"
      },
      {
        "name": "sCDCavityID",
        "csName": "SCDCavityID",
        "label": "SCDCavityID",
        "type": "number"
      },
      {
        "name": "sCNPlanStartDTime",
        "csName": "SCNPlanStartDTime",
        "label": "SCNPlanStartDTime",
        "type": "date"
      },
      {
        "name": "sCNActualStartDTime",
        "csName": "SCNActualStartDTime",
        "label": "SCNActualStartDTime",
        "type": "date"
      },
      {
        "name": "sCNPlanFinishDTime",
        "csName": "SCNPlanFinishDTime",
        "label": "SCNPlanFinishDTime",
        "type": "date"
      },
      {
        "name": "sCNActualFinishDTime",
        "csName": "SCNActualFinishDTime",
        "label": "SCNActualFinishDTime",
        "type": "date"
      },
      {
        "name": "sCNCavityID",
        "csName": "SCNCavityID",
        "label": "SCNCavityID",
        "type": "number"
      },
      {
        "name": "sCSPlanStartDTime",
        "csName": "SCSPlanStartDTime",
        "label": "SCSPlanStartDTime",
        "type": "date"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-campaign",
    "code": "SerCampaign",
    "title": "Chiến Dịch Dịch Vụ  (Ser_Campaign)",
    "group": "4. Bảo hành · Chiến dịch · PDI",
    "path": "/ser-campaign",
    "listPath": "/ser-campaign/search-dl",
    "createPath": "/ser-campaign/create",
    "updatePath": "/ser-campaign/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-campaign/{camId:int}",
    "exportPath": "/ser-campaign/export-hq",
    "wrapKey": "Ser_Campaign",
    "keyParam": "camId",
    "filters": [
      {
        "name": "camNo",
        "label": "camNo",
        "type": "text"
      },
      {
        "name": "camName",
        "label": "camName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "camID",
        "csName": "CamID",
        "label": "CamID",
        "type": "number"
      },
      {
        "name": "camNo",
        "csName": "CamNo",
        "label": "CamNo",
        "type": "text"
      },
      {
        "name": "camName",
        "csName": "CamName",
        "label": "CamName",
        "type": "text"
      },
      {
        "name": "startDate",
        "csName": "StartDate",
        "label": "StartDate",
        "type": "date"
      },
      {
        "name": "finishedDate",
        "csName": "FinishedDate",
        "label": "FinishedDate",
        "type": "date"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-campaign-marketing",
    "code": "SerCampaignMarketing",
    "title": "Chiến Dịch Marketing  (Ser_CampaignMarketing)",
    "group": "4. Bảo hành · Chiến dịch · PDI",
    "path": "/ser-campaign-marketing",
    "listPath": "/ser-campaign-marketing/search-dl",
    "createPath": "/ser-campaign-marketing/create-hq",
    "updatePath": "/ser-campaign-marketing/update-hq",
    "updateMethod": "PUT",
    "deletePath": "/ser-campaign-marketing/{camMarketingNo}",
    "exportPath": null,
    "wrapKey": "Ser_CampaignMarketing",
    "keyParam": "camMarketingNo",
    "filters": [
      {
        "name": "camMarketingNo",
        "label": "camMarketingNo",
        "type": "text"
      },
      {
        "name": "camMarketingName",
        "label": "camMarketingName",
        "type": "text"
      },
      {
        "name": "conditionDealer",
        "label": "conditionDealer",
        "type": "text"
      },
      {
        "name": "effFrom",
        "label": "effFrom",
        "type": "date"
      },
      {
        "name": "effTo",
        "label": "effTo",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "camMarketingNo",
        "csName": "CamMarketingNo",
        "label": "CamMarketingNo",
        "type": "text"
      },
      {
        "name": "camMarketingName",
        "csName": "CamMarketingName",
        "label": "CamMarketingName",
        "type": "text"
      },
      {
        "name": "camMarketingDesc",
        "csName": "CamMarketingDesc",
        "label": "CamMarketingDesc",
        "type": "text"
      },
      {
        "name": "effDateStart",
        "csName": "EffDateStart",
        "label": "EffDateStart",
        "type": "date"
      },
      {
        "name": "effDateEnd",
        "csName": "EffDateEnd",
        "label": "EffDateEnd",
        "type": "date"
      },
      {
        "name": "warrantyDateStart",
        "csName": "WarrantyDateStart",
        "label": "WarrantyDateStart",
        "type": "date"
      },
      {
        "name": "warrantyDateEnd",
        "csName": "WarrantyDateEnd",
        "label": "WarrantyDateEnd",
        "type": "date"
      },
      {
        "name": "conditionPlateNo",
        "csName": "ConditionPlateNo",
        "label": "ConditionPlateNo",
        "type": "text"
      },
      {
        "name": "conditionVIN",
        "csName": "ConditionVIN",
        "label": "ConditionVIN",
        "type": "text"
      },
      {
        "name": "conditionDealer",
        "csName": "ConditionDealer",
        "label": "ConditionDealer",
        "type": "text"
      }
    ],
    "actions": [
      {
        "label": "approve-hq",
        "sub": "{camMarketingNo}/approve-hq"
      }
    ]
  },
  {
    "id": "ser-car-update-warranty-date",
    "code": "SerCarUpdateWarrantyDate",
    "title": "Cập Nhật Ngày Bảo Hành Xe",
    "group": "4. Bảo hành · Chiến dịch · PDI",
    "path": "/ser-car-update-warranty-date",
    "listPath": "/ser-car-update-warranty-date/search",
    "createPath": null,
    "updatePath": "/ser-car-update-warranty-date/update-hq",
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-car-update-warranty-date/export-tpl",
    "wrapKey": null,
    "keyParam": "frameNo",
    "filters": [
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "carID",
        "csName": "CarID",
        "label": "ID Xe",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Model xe",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "warrantyRegistrationDate",
        "csName": "WarrantyRegistrationDate",
        "label": "Ngày ĐK bảo hành",
        "type": "date"
      },
      {
        "name": "warrantyExpiresDate",
        "csName": "WarrantyExpiresDate",
        "label": "Ngày hết hạn BH",
        "type": "date"
      },
      {
        "name": "cusConfirmedWarrantyDate",
        "csName": "CusConfirmedWarrantyDate",
        "label": "Ngày KH xác nhận BH",
        "type": "date"
      },
      {
        "name": "warrantyKM",
        "csName": "WarrantyKM",
        "label": "Km bảo hành",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      }
    ],
    "actions": [],
    "wrapArrayKey": "Lst_Ser_Car"
  },
  {
    "id": "ser-cavity",
    "code": "SerCavity",
    "title": "Khoang Sửa Chữa  (Ser_Cavity)",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ser-cavity",
    "listPath": "/ser-cavity/search-dl",
    "createPath": "/ser-cavity/create",
    "updatePath": "/ser-cavity/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-cavity/{cavityId:int}",
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "cavityId",
    "filters": [
      {
        "name": "cavityNo",
        "label": "cavityNo",
        "type": "text"
      },
      {
        "name": "cavityName",
        "label": "cavityName",
        "type": "text"
      },
      {
        "name": "cavityType",
        "label": "cavityType",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      },
      {
        "name": "statusUse",
        "label": "statusUse",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "cavityID",
        "csName": "CavityID",
        "label": "CavityID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "cavityNo",
        "csName": "CavityNo",
        "label": "CavityNo",
        "type": "text"
      },
      {
        "name": "cavityName",
        "csName": "CavityName",
        "label": "CavityName",
        "type": "text"
      },
      {
        "name": "cavityType",
        "csName": "CavityType",
        "label": "CavityType",
        "type": "text"
      },
      {
        "name": "newCavityType",
        "csName": "NewCavityType",
        "label": "NewCavityType",
        "type": "text"
      },
      {
        "name": "status",
        "csName": "Status",
        "label": "Status",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      },
      {
        "name": "startUseDate",
        "csName": "StartUseDate",
        "label": "StartUseDate",
        "type": "date"
      },
      {
        "name": "finishUseDate",
        "csName": "FinishUseDate",
        "label": "FinishUseDate",
        "type": "date"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-cus-debit-payment",
    "code": "SerCusDebitPayment",
    "title": "Công Nợ & Thu Tiền Khách Hàng",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-cus-debit-payment",
    "listPath": "/ser-cus-debit-payment/search-dl",
    "createPath": "/ser-cus-debit-payment/create-dl",
    "updatePath": "/ser-cus-debit-payment/update-dl",
    "updateMethod": "PUT",
    "deletePath": "/ser-cus-debit-payment/{paymentId:int}",
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "paymentId",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "groupName",
        "label": "groupName",
        "type": "text"
      },
      {
        "name": "isDebit",
        "label": "isDebit",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "paymentID",
        "csName": "PaymentID",
        "label": "PaymentID",
        "type": "number"
      },
      {
        "name": "cusID",
        "csName": "CusID",
        "label": "CusID",
        "type": "number"
      },
      {
        "name": "insNo",
        "csName": "InsNo",
        "label": "InsNo",
        "type": "text"
      },
      {
        "name": "supplierID",
        "csName": "SupplierID",
        "label": "SupplierID",
        "type": "number"
      },
      {
        "name": "paymentAmount",
        "csName": "PaymentAmount",
        "label": "PaymentAmount",
        "type": "number"
      },
      {
        "name": "payPersonName",
        "csName": "PayPersonName",
        "label": "PayPersonName",
        "type": "text"
      },
      {
        "name": "payPersonIDCardNo",
        "csName": "PayPersonIDCardNo",
        "label": "PayPersonIDCardNo",
        "type": "text"
      },
      {
        "name": "payDate",
        "csName": "PayDate",
        "label": "PayDate",
        "type": "date"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-customer",
    "code": "SerCustomer",
    "title": "SerCustomer",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/ser-customer",
    "listPath": "/ser-customer/search-dl",
    "createPath": "/ser-customer/create",
    "updatePath": "/ser-customer/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-customer/{cusId:int}",
    "exportPath": "/ser-customer/customer-car/export-hq",
    "wrapKey": null,
    "keyParam": "cusId",
    "filters": [
      {
        "name": "cusID",
        "label": "cusID",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "address",
        "label": "address",
        "type": "text"
      },
      {
        "name": "phone",
        "label": "phone",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "cusID",
        "csName": "CusID",
        "label": "CusID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "CusName",
        "type": "text"
      },
      {
        "name": "sex",
        "csName": "Sex",
        "label": "Sex",
        "type": "text"
      },
      {
        "name": "address",
        "csName": "Address",
        "label": "Address",
        "type": "text"
      },
      {
        "name": "tel",
        "csName": "Tel",
        "label": "Tel",
        "type": "text"
      },
      {
        "name": "mobile",
        "csName": "Mobile",
        "label": "Mobile",
        "type": "text"
      },
      {
        "name": "fax",
        "csName": "Fax",
        "label": "Fax",
        "type": "text"
      },
      {
        "name": "email",
        "csName": "Email",
        "label": "Email",
        "type": "text"
      },
      {
        "name": "website",
        "csName": "Website",
        "label": "Website",
        "type": "text"
      },
      {
        "name": "bank",
        "csName": "Bank",
        "label": "Bank",
        "type": "text"
      },
      {
        "name": "bankAccountNo",
        "csName": "BankAccountNo",
        "label": "BankAccountNo",
        "type": "text"
      },
      {
        "name": "taxCode",
        "csName": "TaxCode",
        "label": "TaxCode",
        "type": "text"
      },
      {
        "name": "isContact",
        "csName": "IsContact",
        "label": "IsContact",
        "type": "text"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      },
      {
        "name": "contName",
        "csName": "ContName",
        "label": "ContName",
        "type": "text"
      },
      {
        "name": "contSex",
        "csName": "ContSex",
        "label": "ContSex",
        "type": "text"
      },
      {
        "name": "contAddress",
        "csName": "ContAddress",
        "label": "ContAddress",
        "type": "text"
      }
    ],
    "actions": [
      {
        "label": "active",
        "sub": "{cusId:int}/active"
      },
      {
        "label": "delete",
        "sub": "{cusId:int}/delete"
      }
    ]
  },
  {
    "id": "ser-customer-car",
    "code": "SerCustomerCar",
    "title": "Khách Hàng & Xe (SerCustomerCar)",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/ser-customer-car",
    "listPath": "/ser-customer-car/search-dl",
    "createPath": "/ser-customer-car/save-dl",
    "updatePath": "/ser-customer-car/save-dl",
    "updateMethod": "POST",
    "deletePath": "/ser-customer-car/dl/{cusId:int}",
    "exportPath": "/ser-customer-car/export-repair-history-dl",
    "wrapKey": null,
    "keyParam": "cusId",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "phone",
        "label": "phone",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "cusID",
        "csName": "CusID",
        "label": "CusID",
        "type": "number"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "CusName",
        "type": "text"
      },
      {
        "name": "sex",
        "csName": "Sex",
        "label": "Sex",
        "type": "text"
      },
      {
        "name": "address",
        "csName": "Address",
        "label": "Address",
        "type": "text"
      },
      {
        "name": "tel",
        "csName": "Tel",
        "label": "Tel",
        "type": "text"
      },
      {
        "name": "mobile",
        "csName": "Mobile",
        "label": "Mobile",
        "type": "text"
      },
      {
        "name": "email",
        "csName": "Email",
        "label": "Email",
        "type": "text"
      },
      {
        "name": "taxCode",
        "csName": "TaxCode",
        "label": "TaxCode",
        "type": "text"
      },
      {
        "name": "iDCardNo",
        "csName": "IDCardNo",
        "label": "IDCardNo",
        "type": "text"
      },
      {
        "name": "contName",
        "csName": "ContName",
        "label": "ContName",
        "type": "text"
      },
      {
        "name": "contTel",
        "csName": "ContTel",
        "label": "ContTel",
        "type": "text"
      },
      {
        "name": "contMobile",
        "csName": "ContMobile",
        "label": "ContMobile",
        "type": "text"
      },
      {
        "name": "contAddress",
        "csName": "ContAddress",
        "label": "ContAddress",
        "type": "text"
      },
      {
        "name": "contEmail",
        "csName": "ContEmail",
        "label": "ContEmail",
        "type": "text"
      },
      {
        "name": "cusTypeID",
        "csName": "CusTypeID",
        "label": "CusTypeID",
        "type": "text"
      },
      {
        "name": "provinceCode",
        "csName": "ProvinceCode",
        "label": "ProvinceCode",
        "type": "text"
      },
      {
        "name": "districtCode",
        "csName": "DistrictCode",
        "label": "DistrictCode",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-customer-care-24h",
    "code": "SerCustomerCare24h",
    "title": "Chăm Sóc Khách Hàng 24h",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/ser-customer-care-24h",
    "listPath": "/ser-customer-care-24h/search-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-customer-care-24h/export-dl",
    "wrapKey": null,
    "keyParam": "cusCareID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "status",
        "label": "status",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "cusCareID",
        "csName": "CusCareID",
        "label": "ID CSKH 24h",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "roNO",
        "csName": "RONO",
        "label": "Số lệnh sửa chữa",
        "type": "text"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "Khách hàng",
        "type": "text"
      },
      {
        "name": "mobile",
        "csName": "Mobile",
        "label": "Di động",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Model xe",
        "type": "text"
      },
      {
        "name": "checkInDate",
        "csName": "CheckInDate",
        "label": "Ngày vào xưởng",
        "type": "date"
      },
      {
        "name": "actualDeliveryDate",
        "csName": "ActualDeliveryDate",
        "label": "Ngày giao xe",
        "type": "date"
      },
      {
        "name": "contactDate",
        "csName": "ContactDate",
        "label": "Ngày liên hệ CSKH",
        "type": "date"
      },
      {
        "name": "danhGiaCuaKH",
        "csName": "DanhGiaCuaKH",
        "label": "Đánh giá KH",
        "type": "text"
      },
      {
        "name": "status",
        "csName": "Status",
        "label": "Mã trạng thái",
        "type": "text"
      },
      {
        "name": "statusText",
        "csName": "StatusText",
        "label": "Trạng thái CSKH",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-customer-care-72h",
    "code": "SerCustomerCare72h",
    "title": "Chăm Sóc Khách Hàng 72h",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/ser-customer-care-72h",
    "listPath": "/ser-customer-care-72h/search-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-customer-care-72h/export-dl",
    "wrapKey": null,
    "keyParam": "cusCareID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "status",
        "label": "status",
        "type": "text"
      },
      {
        "name": "address",
        "label": "address",
        "type": "text"
      },
      {
        "name": "checkInDateFrom",
        "label": "checkInDateFrom",
        "type": "date"
      },
      {
        "name": "checkInDateTo",
        "label": "checkInDateTo",
        "type": "date"
      },
      {
        "name": "actualDeliveryDateFrom",
        "label": "actualDeliveryDateFrom",
        "type": "date"
      },
      {
        "name": "actualDeliveryDateTo",
        "label": "actualDeliveryDateTo",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "cusCareID",
        "csName": "CusCareID",
        "label": "ID CSKH 72h",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số lệnh sửa chữa",
        "type": "text"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "Khách hàng",
        "type": "text"
      },
      {
        "name": "mobile",
        "csName": "Mobile",
        "label": "Di động",
        "type": "text"
      },
      {
        "name": "address",
        "csName": "Address",
        "label": "Địa chỉ",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Model xe",
        "type": "text"
      },
      {
        "name": "checkInDate",
        "csName": "CheckInDate",
        "label": "Ngày vào xưởng",
        "type": "date"
      },
      {
        "name": "actualDeliveryDate",
        "csName": "ActualDeliveryDate",
        "label": "Ngày giao xe",
        "type": "date"
      },
      {
        "name": "contactDate",
        "csName": "ContactDate",
        "label": "Ngày liên hệ CSKH",
        "type": "date"
      },
      {
        "name": "danhGiaCuaKH",
        "csName": "DanhGiaCuaKH",
        "label": "Đánh giá KH",
        "type": "text"
      },
      {
        "name": "statusText",
        "csName": "StatusText",
        "label": "Trạng thái CSKH",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-customer-care-bth",
    "code": "SerCustomerCareBth",
    "title": "Chăm Sóc Khách Hàng Sinh Nhật",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/ser-customer-care-bth",
    "listPath": "/ser-customer-care-bth/search-dl",
    "createPath": null,
    "updatePath": "/ser-customer-care-bth/update-dl",
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-customer-care-bth/export-dl",
    "wrapKey": null,
    "keyParam": "careBthId",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "status",
        "label": "status",
        "type": "text"
      },
      {
        "name": "dobFrom",
        "label": "dobFrom",
        "type": "date"
      },
      {
        "name": "dobTo",
        "label": "dobTo",
        "type": "date"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "careBthId",
        "csName": "CareBthId",
        "label": "CareBthId",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "status",
        "csName": "Status",
        "label": "Status",
        "type": "text"
      },
      {
        "name": "contactDate",
        "csName": "ContactDate",
        "label": "ContactDate",
        "type": "date"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-customer-care-mace",
    "code": "SerCustomerCareMace",
    "title": "Chăm Sóc Khách Hàng Nhắc Bảo Dưỡng",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/ser-customer-care-mace",
    "listPath": "/ser-customer-care-mace/search-dl",
    "createPath": null,
    "updatePath": "/ser-customer-care-mace/update-dl",
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-customer-care-mace/export-dl",
    "wrapKey": null,
    "keyParam": "maceId",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "status",
        "label": "status",
        "type": "text"
      },
      {
        "name": "maceRecomentDateFrom",
        "label": "maceRecomentDateFrom",
        "type": "date"
      },
      {
        "name": "maceRecomentDateTo",
        "label": "maceRecomentDateTo",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "maceId",
        "csName": "MaceId",
        "label": "MaceId",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "status",
        "csName": "Status",
        "label": "Status",
        "type": "text"
      },
      {
        "name": "apointDate",
        "csName": "ApointDate",
        "label": "ApointDate",
        "type": "date"
      },
      {
        "name": "contactDate",
        "csName": "ContactDate",
        "label": "ContactDate",
        "type": "date"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-customer-group",
    "code": "SerCustomerGroup",
    "title": "Nhóm Khách Hàng / Khách Đoàn  (Ser_CustomerGroup)",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/ser-customer-group",
    "listPath": "/ser-customer-group/search-dl",
    "createPath": "/ser-customer-group/create",
    "updatePath": "/ser-customer-group/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-customer-group/{groupNo}",
    "exportPath": "/ser-customer-group/export-hq",
    "wrapKey": null,
    "keyParam": "groupNo",
    "filters": [
      {
        "name": "groupNo",
        "label": "groupNo",
        "type": "text"
      },
      {
        "name": "groupName",
        "label": "groupName",
        "type": "text"
      },
      {
        "name": "address",
        "label": "address",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "groupNo",
        "csName": "GroupNo",
        "label": "GroupNo",
        "type": "text"
      },
      {
        "name": "groupName",
        "csName": "GroupName",
        "label": "GroupName",
        "type": "text"
      },
      {
        "name": "address",
        "csName": "Address",
        "label": "Address",
        "type": "text"
      },
      {
        "name": "telePhone",
        "csName": "TelePhone",
        "label": "TelePhone",
        "type": "text"
      },
      {
        "name": "fax",
        "csName": "Fax",
        "label": "Fax",
        "type": "text"
      },
      {
        "name": "email",
        "csName": "Email",
        "label": "Email",
        "type": "text"
      },
      {
        "name": "taxCode",
        "csName": "TaxCode",
        "label": "TaxCode",
        "type": "text"
      },
      {
        "name": "description",
        "csName": "Description",
        "label": "Description",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-engineer",
    "code": "SerEngineer",
    "title": "CVDV & Kỹ Thuật Viên  (Ser_Engineer)",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ser-engineer",
    "listPath": "/ser-engineer/search-dl",
    "createPath": "/ser-engineer/create",
    "updatePath": "/ser-engineer/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-engineer/{engineerId:int}",
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "engineerId",
    "filters": [
      {
        "name": "engineerId",
        "label": "engineerId",
        "type": "number"
      },
      {
        "name": "groupRId",
        "label": "groupRId",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "engineerNo",
        "label": "engineerNo",
        "type": "text"
      },
      {
        "name": "engineerName",
        "label": "engineerName",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      },
      {
        "name": "isEngineer",
        "label": "isEngineer",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "engineerID",
        "csName": "EngineerID",
        "label": "EngineerID",
        "type": "number"
      },
      {
        "name": "groupRID",
        "csName": "GroupRID",
        "label": "GroupRID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "engineerNo",
        "csName": "EngineerNo",
        "label": "EngineerNo",
        "type": "text"
      },
      {
        "name": "engineerName",
        "csName": "EngineerName",
        "label": "EngineerName",
        "type": "text"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      },
      {
        "name": "isEngineer",
        "csName": "IsEngineer",
        "label": "IsEngineer",
        "type": "text"
      },
      {
        "name": "paidCreatedDate",
        "csName": "PaidCreatedDate",
        "label": "PaidCreatedDate",
        "type": "date"
      },
      {
        "name": "startWorkDate",
        "csName": "StartWorkDate",
        "label": "StartWorkDate",
        "type": "date"
      },
      {
        "name": "finishWorkDate",
        "csName": "FinishWorkDate",
        "label": "FinishWorkDate",
        "type": "date"
      },
      {
        "name": "groupRName",
        "csName": "GroupRName",
        "label": "GroupRName",
        "type": "text"
      },
      {
        "name": "typeEngineer",
        "csName": "TypeEngineer",
        "label": "TypeEngineer",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-group-repair",
    "code": "SerGroupRepair",
    "title": "Tổ Sửa Chữa  (Ser_GroupRepair)",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ser-group-repair",
    "listPath": "/ser-group-repair/search-dl",
    "createPath": "/ser-group-repair/create",
    "updatePath": "/ser-group-repair/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-group-repair/{groupRId:int}",
    "exportPath": "/ser-group-repair/export-hq",
    "wrapKey": null,
    "keyParam": "groupRId",
    "filters": [
      {
        "name": "groupRId",
        "label": "groupRId",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "groupRNo",
        "label": "groupRNo",
        "type": "text"
      },
      {
        "name": "groupRName",
        "label": "groupRName",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "groupRID",
        "csName": "GroupRID",
        "label": "GroupRID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "groupRNo",
        "csName": "GroupRNo",
        "label": "GroupRNo",
        "type": "text"
      },
      {
        "name": "groupRName",
        "csName": "GroupRName",
        "label": "GroupRName",
        "type": "text"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-insurance",
    "code": "SerInsurance",
    "title": "Hãng Bảo Hiểm  (Ser_Insurance)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-insurance",
    "listPath": "/ser-insurance/search-dl",
    "createPath": "/ser-insurance/create",
    "updatePath": "/ser-insurance/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-insurance/{insNo}",
    "exportPath": "/ser-insurance/export-hq",
    "wrapKey": null,
    "keyParam": "insNo",
    "filters": [
      {
        "name": "insNo",
        "label": "insNo",
        "type": "text"
      },
      {
        "name": "insVieName",
        "label": "insVieName",
        "type": "text"
      },
      {
        "name": "address",
        "label": "address",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "insNo",
        "csName": "InsNo",
        "label": "InsNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "insVieName",
        "csName": "InsVieName",
        "label": "InsVieName",
        "type": "text"
      },
      {
        "name": "insEngName",
        "csName": "InsEngName",
        "label": "InsEngName",
        "type": "text"
      },
      {
        "name": "address",
        "csName": "Address",
        "label": "Address",
        "type": "text"
      },
      {
        "name": "telePhone",
        "csName": "TelePhone",
        "label": "TelePhone",
        "type": "text"
      },
      {
        "name": "fax",
        "csName": "Fax",
        "label": "Fax",
        "type": "text"
      },
      {
        "name": "email",
        "csName": "Email",
        "label": "Email",
        "type": "text"
      },
      {
        "name": "website",
        "csName": "Website",
        "label": "Website",
        "type": "text"
      },
      {
        "name": "taxCode",
        "csName": "TaxCode",
        "label": "TaxCode",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      },
      {
        "name": "description",
        "csName": "Description",
        "label": "Description",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-insurance-contract",
    "code": "SerInsuranceContract",
    "title": "Hợp Đồng Bảo Hiểm  (Ser_InsuranceContract)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-insurance-contract",
    "listPath": "/ser-insurance-contract/search-dl",
    "createPath": "/ser-insurance-contract/create-dl",
    "updatePath": "/ser-insurance-contract/update-dl",
    "updateMethod": "PUT",
    "deletePath": "/ser-insurance-contract/{inContractId:int}",
    "exportPath": "/ser-insurance-contract/export",
    "wrapKey": null,
    "keyParam": "inContractId",
    "filters": [
      {
        "name": "inContractNo",
        "label": "inContractNo",
        "type": "text"
      },
      {
        "name": "insNo",
        "label": "insNo",
        "type": "text"
      },
      {
        "name": "insVieName",
        "label": "insVieName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "inContractID",
        "csName": "InContractID",
        "label": "InContractID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "inContractNo",
        "csName": "InContractNo",
        "label": "InContractNo",
        "type": "text"
      },
      {
        "name": "inContractCode",
        "csName": "InContractCode",
        "label": "InContractCode",
        "type": "text"
      },
      {
        "name": "startDate",
        "csName": "StartDate",
        "label": "StartDate",
        "type": "date"
      },
      {
        "name": "finishDate",
        "csName": "FinishDate",
        "label": "FinishDate",
        "type": "date"
      },
      {
        "name": "typePayment",
        "csName": "TypePayment",
        "label": "TypePayment",
        "type": "text"
      },
      {
        "name": "insNo",
        "csName": "InsNo",
        "label": "InsNo",
        "type": "text"
      },
      {
        "name": "insVieName",
        "csName": "InsVieName",
        "label": "InsVieName",
        "type": "text"
      },
      {
        "name": "paymentLimit",
        "csName": "PaymentLimit",
        "label": "PaymentLimit",
        "type": "number"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-insurance-debit-payment",
    "code": "SerInsuranceDebitPayment",
    "title": "Công Nợ & Thu Tiền Bảo Hiểm",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-insurance-debit-payment",
    "listPath": "/ser-insurance-debit-payment/search-dl",
    "createPath": "/ser-insurance-debit-payment/create-dl",
    "updatePath": "/ser-insurance-debit-payment/update-dl",
    "updateMethod": "PUT",
    "deletePath": "/ser-insurance-debit-payment/{paymentId:int}",
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "paymentId",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "insName",
        "label": "insName",
        "type": "text"
      },
      {
        "name": "isDebit",
        "label": "isDebit",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "paymentID",
        "csName": "PaymentID",
        "label": "PaymentID",
        "type": "number"
      },
      {
        "name": "cusID",
        "csName": "CusID",
        "label": "CusID",
        "type": "number"
      },
      {
        "name": "insNo",
        "csName": "InsNo",
        "label": "InsNo",
        "type": "text"
      },
      {
        "name": "supplierID",
        "csName": "SupplierID",
        "label": "SupplierID",
        "type": "number"
      },
      {
        "name": "paymentAmount",
        "csName": "PaymentAmount",
        "label": "PaymentAmount",
        "type": "number"
      },
      {
        "name": "payPersonName",
        "csName": "PayPersonName",
        "label": "PayPersonName",
        "type": "text"
      },
      {
        "name": "payPersonIDCardNo",
        "csName": "PayPersonIDCardNo",
        "label": "PayPersonIDCardNo",
        "type": "text"
      },
      {
        "name": "payDate",
        "csName": "PayDate",
        "label": "PayDate",
        "type": "date"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-inv-part-price",
    "code": "SerInvPartPrice",
    "title": "Bảng Giá Phụ Tùng  (Ser_Inv_PartPrice)",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-inv-part-price",
    "listPath": "/ser-inv-part-price/search-dl",
    "createPath": "/ser-inv-part-price/create",
    "updatePath": "/ser-inv-part-price/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-inv-part-price/{partPriceId:int}",
    "exportPath": "/ser-inv-part-price/export-hq",
    "wrapKey": null,
    "keyParam": "partPriceId",
    "filters": [
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      },
      {
        "name": "vieName",
        "label": "vieName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "dateEffectFrom",
        "label": "dateEffectFrom",
        "type": "date"
      },
      {
        "name": "dateEffectTo",
        "label": "dateEffectTo",
        "type": "date"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      },
      {
        "name": "partPriceId",
        "label": "partPriceId",
        "type": "number"
      },
      {
        "name": "partIdList",
        "label": "partIdList",
        "type": "text"
      },
      {
        "name": "engName",
        "label": "engName",
        "type": "text"
      },
      {
        "name": "remark",
        "label": "remark",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "partPriceID",
        "csName": "PartPriceID",
        "label": "PartPriceID",
        "type": "number"
      },
      {
        "name": "partID",
        "csName": "PartID",
        "label": "PartID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "partCode",
        "csName": "PartCode",
        "label": "PartCode",
        "type": "text"
      },
      {
        "name": "vieName",
        "csName": "VieName",
        "label": "VieName",
        "type": "text"
      },
      {
        "name": "price",
        "csName": "Price",
        "label": "Price",
        "type": "number"
      },
      {
        "name": "dateEffect",
        "csName": "DateEffect",
        "label": "DateEffect",
        "type": "date"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-inv-quote",
    "code": "SerInvQuote",
    "title": "Báo giá phụ tùng (Ser_Inv_Quote)",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-inv-quote",
    "listPath": "/ser-inv-quote/search-dl",
    "createPath": "/ser-inv-quote/create",
    "updatePath": "/ser-inv-quote/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-inv-quote/{quoteId:int}",
    "exportPath": "/ser-inv-quote/{quoteId:int}/export/dl",
    "wrapKey": "Ser_Inv_Quote",
    "keyParam": "quoteId",
    "filters": [
      {
        "name": "quoteNo",
        "label": "quoteNo",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "createdDateFrom",
        "label": "createdDateFrom",
        "type": "date"
      },
      {
        "name": "createdDateTo",
        "label": "createdDateTo",
        "type": "date"
      },
      {
        "name": "flagCreated",
        "label": "flagCreated",
        "type": "text"
      },
      {
        "name": "flagSOO",
        "label": "flagSOO",
        "type": "text"
      },
      {
        "name": "flagSO",
        "label": "flagSO",
        "type": "text"
      },
      {
        "name": "flagSOAdjusted",
        "label": "flagSOAdjusted",
        "type": "text"
      },
      {
        "name": "flagSORejected",
        "label": "flagSORejected",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "quoteID",
        "csName": "QuoteID",
        "label": "QuoteID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "cusID",
        "csName": "CusID",
        "label": "CusID",
        "type": "number"
      },
      {
        "name": "receiveName",
        "csName": "ReceiveName",
        "label": "ReceiveName",
        "type": "text"
      },
      {
        "name": "paymentMethod",
        "csName": "PaymentMethod",
        "label": "PaymentMethod",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      },
      {
        "name": "creator",
        "csName": "Creator",
        "label": "Creator",
        "type": "text"
      }
    ],
    "actions": [
      {
        "label": "cancel",
        "sub": "{quoteId:int}/cancel"
      },
      {
        "label": "create-soo",
        "sub": "{quoteId:int}/create-soo"
      },
      {
        "label": "convert-ro",
        "sub": "{quoteId:int}/convert-ro"
      }
    ]
  },
  {
    "id": "ser-inv-stock-adj",
    "code": "SerInvStockAdj",
    "title": "Điều Chuyển Tồn Kho  (Ser_Inv_StockAdj)",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-inv-stock-adj",
    "listPath": "/ser-inv-stock-adj/search-dl",
    "createPath": "/ser-inv-stock-adj/create-dl",
    "updatePath": "/ser-inv-stock-adj/update-dl",
    "updateMethod": "PUT",
    "deletePath": "/ser-inv-stock-adj/{stockAdjId:int}",
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "stockAdjId",
    "filters": [
      {
        "name": "stockAdjNo",
        "label": "stockAdjNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "status",
        "label": "status",
        "type": "text"
      },
      {
        "name": "fromDate",
        "label": "fromDate",
        "type": "date"
      },
      {
        "name": "toDate",
        "label": "toDate",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "stockAdjId",
        "csName": "StockAdjId",
        "label": "StockAdjId",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "stockAdjNo",
        "csName": "StockAdjNo",
        "label": "StockAdjNo",
        "type": "text"
      },
      {
        "name": "stockAdjDate",
        "csName": "StockAdjDate",
        "label": "StockAdjDate",
        "type": "date"
      },
      {
        "name": "userCreate",
        "csName": "UserCreate",
        "label": "UserCreate",
        "type": "text"
      },
      {
        "name": "userName",
        "csName": "UserName",
        "label": "UserName",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-inv-stock",
    "code": "SerInvStock",
    "title": "Kho Phụ Tùng  (Ser_Inv_Stock)",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-inv-stock",
    "listPath": "/ser-inv-stock/search-dl",
    "createPath": "/ser-inv-stock/create",
    "updatePath": "/ser-inv-stock/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-inv-stock/{stockNo}",
    "exportPath": "/ser-inv-stock/export-hq",
    "wrapKey": null,
    "keyParam": "stockNo",
    "filters": [
      {
        "name": "stockNo",
        "label": "stockNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "stockName",
        "label": "stockName",
        "type": "text"
      },
      {
        "name": "address",
        "label": "address",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "stockNo",
        "csName": "StockNo",
        "label": "StockNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "stockName",
        "csName": "StockName",
        "label": "StockName",
        "type": "text"
      },
      {
        "name": "contact",
        "csName": "Contact",
        "label": "Contact",
        "type": "text"
      },
      {
        "name": "address",
        "csName": "Address",
        "label": "Address",
        "type": "text"
      },
      {
        "name": "email",
        "csName": "Email",
        "label": "Email",
        "type": "text"
      },
      {
        "name": "telephone",
        "csName": "Telephone",
        "label": "Telephone",
        "type": "text"
      },
      {
        "name": "fax",
        "csName": "Fax",
        "label": "Fax",
        "type": "text"
      },
      {
        "name": "mobi",
        "csName": "Mobi",
        "label": "Mobi",
        "type": "text"
      },
      {
        "name": "manager",
        "csName": "Manager",
        "label": "Manager",
        "type": "text"
      },
      {
        "name": "description",
        "csName": "Description",
        "label": "Description",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-inv-stockin",
    "code": "SerInvStockIn",
    "title": "Phiếu Nhập Kho  (Ser_Inv_StockIn)",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-inv-stockin",
    "listPath": "/ser-inv-stockin/search-dl",
    "createPath": "/ser-inv-stockin/create",
    "updatePath": "/ser-inv-stockin/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-inv-stockin/{stockInId:int}",
    "exportPath": "/ser-inv-stockin/export-dl",
    "wrapKey": "Ser_Inv_StockIn",
    "keyParam": "stockInId",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "stockInNo",
        "label": "stockInNo",
        "type": "text"
      },
      {
        "name": "supplierID",
        "label": "supplierID",
        "type": "text"
      },
      {
        "name": "truckNo",
        "label": "truckNo",
        "type": "text"
      },
      {
        "name": "stockDateFrom",
        "label": "stockDateFrom",
        "type": "date"
      },
      {
        "name": "stockDateTo",
        "label": "stockDateTo",
        "type": "date"
      },
      {
        "name": "orderNo",
        "label": "orderNo",
        "type": "text"
      },
      {
        "name": "isPending",
        "label": "isPending",
        "type": "text"
      },
      {
        "name": "isExecuting",
        "label": "isExecuting",
        "type": "text"
      },
      {
        "name": "isFinished",
        "label": "isFinished",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "stockInID",
        "csName": "StockInID",
        "label": "StockInID",
        "type": "number"
      },
      {
        "name": "stockInNo",
        "csName": "StockInNo",
        "label": "StockInNo",
        "type": "text"
      },
      {
        "name": "stockInType",
        "csName": "StockInType",
        "label": "StockInType",
        "type": "text"
      },
      {
        "name": "stockInDate",
        "csName": "StockInDate",
        "label": "StockInDate",
        "type": "date"
      },
      {
        "name": "description",
        "csName": "Description",
        "label": "Description",
        "type": "text"
      },
      {
        "name": "driverName",
        "csName": "DriverName",
        "label": "DriverName",
        "type": "text"
      },
      {
        "name": "drivingLicense",
        "csName": "DrivingLicense",
        "label": "DrivingLicense",
        "type": "text"
      },
      {
        "name": "driverID",
        "csName": "DriverID",
        "label": "DriverID",
        "type": "text"
      },
      {
        "name": "truckNo",
        "csName": "TruckNo",
        "label": "TruckNo",
        "type": "text"
      },
      {
        "name": "stockOutNo",
        "csName": "StockOutNo",
        "label": "StockOutNo",
        "type": "text"
      },
      {
        "name": "supplierID",
        "csName": "SupplierID",
        "label": "SupplierID",
        "type": "text"
      },
      {
        "name": "supplierName",
        "csName": "SupplierName",
        "label": "SupplierName",
        "type": "text"
      },
      {
        "name": "userCode",
        "csName": "UserCode",
        "label": "UserCode",
        "type": "text"
      },
      {
        "name": "userName",
        "csName": "UserName",
        "label": "UserName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "billNo",
        "csName": "BillNo",
        "label": "BillNo",
        "type": "text"
      },
      {
        "name": "isAdjustment",
        "csName": "IsAdjustment",
        "label": "IsAdjustment",
        "type": "text"
      },
      {
        "name": "adjustmentNote",
        "csName": "AdjustmentNote",
        "label": "AdjustmentNote",
        "type": "text"
      }
    ],
    "actions": [
      {
        "label": "reject",
        "sub": "{stockInId:int}/reject"
      },
      {
        "label": "executing",
        "sub": "{stockInId:int}/executing"
      },
      {
        "label": "pending",
        "sub": "{stockInId:int}/pending"
      },
      {
        "label": "finished",
        "sub": "{stockInId:int}/finished"
      }
    ]
  },
  {
    "id": "ser-inv-stockout",
    "code": "SerInvStockOut",
    "title": "Xuất kho phụ tùng (Ser_Inv_StockOut)",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-inv-stockout",
    "listPath": "/ser-inv-stockout/search-dl",
    "createPath": "/ser-inv-stockout/create",
    "updatePath": "/ser-inv-stockout/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-inv-stockout/{stockOutId:int}",
    "exportPath": "/ser-inv-stockout/export-dl",
    "wrapKey": "Ser_Inv_StockOut",
    "keyParam": "stockOutId",
    "filters": [
      {
        "name": "stockOutNo",
        "label": "stockOutNo",
        "type": "text"
      },
      {
        "name": "stockOutOrderNo",
        "label": "stockOutOrderNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "stockOutDateFrom",
        "label": "stockOutDateFrom",
        "type": "date"
      },
      {
        "name": "stockOutDateTo",
        "label": "stockOutDateTo",
        "type": "date"
      },
      {
        "name": "stockOutType",
        "label": "stockOutType",
        "type": "text"
      },
      {
        "name": "flagPending",
        "label": "flagPending",
        "type": "text"
      },
      {
        "name": "flagExcuting",
        "label": "flagExcuting",
        "type": "text"
      },
      {
        "name": "flagFinished",
        "label": "flagFinished",
        "type": "text"
      },
      {
        "name": "flagAdjustment",
        "label": "flagAdjustment",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "stockOutID",
        "csName": "StockOutID",
        "label": "StockOutID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "stockOutNo",
        "csName": "StockOutNo",
        "label": "StockOutNo",
        "type": "text"
      },
      {
        "name": "stockOutOrderID",
        "csName": "StockOutOrderID",
        "label": "StockOutOrderID",
        "type": "number"
      },
      {
        "name": "quoteID",
        "csName": "QuoteID",
        "label": "QuoteID",
        "type": "number"
      },
      {
        "name": "rOID",
        "csName": "ROID",
        "label": "ROID",
        "type": "number"
      },
      {
        "name": "cusID",
        "csName": "CusID",
        "label": "CusID",
        "type": "number"
      },
      {
        "name": "stockOutType",
        "csName": "StockOutType",
        "label": "StockOutType",
        "type": "text"
      },
      {
        "name": "description",
        "csName": "Description",
        "label": "Description",
        "type": "text"
      },
      {
        "name": "stockName",
        "csName": "StockName",
        "label": "StockName",
        "type": "text"
      },
      {
        "name": "driverName",
        "csName": "DriverName",
        "label": "DriverName",
        "type": "text"
      },
      {
        "name": "drivingLicense",
        "csName": "DrivingLicense",
        "label": "DrivingLicense",
        "type": "text"
      },
      {
        "name": "driverID",
        "csName": "DriverID",
        "label": "DriverID",
        "type": "text"
      },
      {
        "name": "truckNo",
        "csName": "TruckNo",
        "label": "TruckNo",
        "type": "text"
      }
    ],
    "actions": [
      {
        "label": "reject",
        "sub": "{stockOutId:int}/reject"
      }
    ]
  },
  {
    "id": "ser-inv-stock-out-order",
    "code": "SerInvStockOutOrder",
    "title": "Lệnh Xuất Kho  (Ser_Inv_StockOutOrder)",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-inv-stock-out-order",
    "listPath": "/ser-inv-stock-out-order/search-dl",
    "createPath": "/ser-inv-stock-out-order/create-dl",
    "updatePath": "/ser-inv-stock-out-order/update-dl",
    "updateMethod": "PUT",
    "deletePath": "/ser-inv-stock-out-order/{stockOutOrderId:int}",
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "stockOutOrderId",
    "filters": [
      {
        "name": "stockOutOrderNo",
        "label": "stockOutOrderNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "roNo",
        "label": "roNo",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "stockOutOrderTimeFrom",
        "label": "stockOutOrderTimeFrom",
        "type": "date"
      },
      {
        "name": "stockOutOrderTimeTo",
        "label": "stockOutOrderTimeTo",
        "type": "date"
      },
      {
        "name": "status",
        "label": "status",
        "type": "text"
      },
      {
        "name": "stockOutType",
        "label": "stockOutType",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "stockOutOrderID",
        "csName": "StockOutOrderID",
        "label": "StockOutOrderID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "stockOutOrderNo",
        "csName": "StockOutOrderNo",
        "label": "StockOutOrderNo",
        "type": "text"
      },
      {
        "name": "stockOutOrderTime",
        "csName": "StockOutOrderTime",
        "label": "StockOutOrderTime",
        "type": "date"
      },
      {
        "name": "requestDeliveryTime",
        "csName": "RequestDeliveryTime",
        "label": "RequestDeliveryTime",
        "type": "date"
      },
      {
        "name": "priority",
        "csName": "Priority",
        "label": "Priority",
        "type": "number"
      },
      {
        "name": "description",
        "csName": "Description",
        "label": "Description",
        "type": "text"
      },
      {
        "name": "status",
        "csName": "Status",
        "label": "Status",
        "type": "text"
      },
      {
        "name": "stockOutType",
        "csName": "StockOutType",
        "label": "StockOutType",
        "type": "text"
      },
      {
        "name": "cusID",
        "csName": "CusID",
        "label": "CusID",
        "type": "number"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "CusName",
        "type": "text"
      },
      {
        "name": "rOID",
        "csName": "ROID",
        "label": "ROID",
        "type": "number"
      },
      {
        "name": "rONo",
        "csName": "RONo",
        "label": "RONo",
        "type": "text"
      },
      {
        "name": "quoteID",
        "csName": "QuoteID",
        "label": "QuoteID",
        "type": "number"
      },
      {
        "name": "stockNo",
        "csName": "StockNo",
        "label": "StockNo",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "PlateNo",
        "type": "text"
      }
    ],
    "actions": [
      {
        "label": "{stockOutOrderId:int}",
        "sub": "reject-dl/{stockOutOrderId:int}"
      }
    ]
  },
  {
    "id": "ser-inv-stock-out-order-service",
    "code": "SerInvStockOutOrderService",
    "title": "Yêu Cầu Xuất Kho Dịch Vụ",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-inv-stock-out-order-service",
    "listPath": "/ser-inv-stock-out-order-service/search-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "stockOutOrderID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "stockOutOrderNo",
        "label": "stockOutOrderNo",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "stockOutOrderTimeFrom",
        "label": "stockOutOrderTimeFrom",
        "type": "date"
      },
      {
        "name": "stockOutOrderTimeTo",
        "label": "stockOutOrderTimeTo",
        "type": "date"
      },
      {
        "name": "flagPending",
        "label": "flagPending",
        "type": "text"
      },
      {
        "name": "flagAccept",
        "label": "flagAccept",
        "type": "text"
      },
      {
        "name": "flagRejected",
        "label": "flagRejected",
        "type": "text"
      },
      {
        "name": "flagFinish",
        "label": "flagFinish",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "stockOutOrderID",
        "csName": "StockOutOrderID",
        "label": "ID Lệnh xuất",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "stockOutOrderNo",
        "csName": "StockOutOrderNo",
        "label": "Số lệnh xuất kho",
        "type": "text"
      },
      {
        "name": "stockOutOrderTime",
        "csName": "StockOutOrderTime",
        "label": "Thời gian yêu cầu",
        "type": "date"
      },
      {
        "name": "requestDeliveryTime",
        "csName": "RequestDeliveryTime",
        "label": "Hẹn giao phụ tùng",
        "type": "date"
      },
      {
        "name": "priority",
        "csName": "Priority",
        "label": "Độ ưu tiên",
        "type": "text"
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số RO liên kết",
        "type": "text"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "Khách hàng",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "stockNo",
        "csName": "StockNo",
        "label": "Mã kho xuất",
        "type": "text"
      },
      {
        "name": "stockName",
        "csName": "StockName",
        "label": "Tên kho xuất",
        "type": "text"
      },
      {
        "name": "status",
        "csName": "Status",
        "label": "Trạng thái lệnh",
        "type": "text"
      },
      {
        "name": "description",
        "csName": "Description",
        "label": "Diễn giải",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-inv-stock-out-order-stock-out",
    "code": "SerInvStockOutOrderStockOut",
    "title": "Liên Kết Lệnh Xuất & Phiếu Xuất",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-inv-stock-out-order-stock-out",
    "listPath": "/ser-inv-stock-out-order-stock-out/by-roid-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "stockOutOrderStockOutID",
    "filters": [
      {
        "name": "roId",
        "label": "roId",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "stockOutOrderStockOutID",
        "csName": "StockOutOrderStockOutID",
        "label": "ID Liên kết",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "roID",
        "csName": "ROID",
        "label": "ID RO",
        "type": "number"
      },
      {
        "name": "stockOutOrderID",
        "csName": "StockOutOrderID",
        "label": "ID Lệnh xuất kho",
        "type": "number"
      },
      {
        "name": "stockOutOrderNo",
        "csName": "StockOutOrderNo",
        "label": "Số lệnh xuất kho",
        "type": "text"
      },
      {
        "name": "stockOutID",
        "csName": "StockOutID",
        "label": "ID Phiếu xuất kho",
        "type": "number"
      },
      {
        "name": "stockOutNo",
        "csName": "StockOutNo",
        "label": "Số phiếu xuất kho",
        "type": "text"
      },
      {
        "name": "createdDate",
        "csName": "CreatedDate",
        "label": "Ngày liên kết",
        "type": "date"
      },
      {
        "name": "createdBy",
        "csName": "CreatedBy",
        "label": "Người thực hiện",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-customer-type",
    "code": "SerMSTCustomerType",
    "title": "Loại Khách Hàng  (Ser_MST_CustomerType)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-customer-type",
    "listPath": "/ser-mst-customer-type/search-dl",
    "createPath": "/ser-mst-customer-type/create",
    "updatePath": "/ser-mst-customer-type/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-mst-customer-type/{cusTypeId:int}",
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "cusTypeId",
    "filters": [
      {
        "name": "cusTypeId",
        "label": "cusTypeId",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "cusTypeName",
        "label": "cusTypeName",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "cusTypeID",
        "csName": "CusTypeID",
        "label": "CusTypeID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "cusTypeName",
        "csName": "CusTypeName",
        "label": "CusTypeName",
        "type": "text"
      },
      {
        "name": "cusFactor",
        "csName": "CusFactor",
        "label": "CusFactor",
        "type": "number"
      },
      {
        "name": "cusPersonType",
        "csName": "CusPersonType",
        "label": "CusPersonType",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-part-group",
    "code": "SerMSTPartGroup",
    "title": "Nhóm Phụ Tùng  (Ser_MST_PartGroup)",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-mst-part-group",
    "listPath": "/ser-mst-part-group/search-dl",
    "createPath": "/ser-mst-part-group/create",
    "updatePath": "/ser-mst-part-group/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-mst-part-group/{partGroupId}",
    "exportPath": "/ser-mst-part-group/export-hq",
    "wrapKey": null,
    "keyParam": "partGroupId",
    "filters": [
      {
        "name": "partGroupId",
        "label": "partGroupId",
        "type": "text"
      },
      {
        "name": "groupCode",
        "label": "groupCode",
        "type": "text"
      },
      {
        "name": "groupName",
        "label": "groupName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "partGroupID",
        "csName": "PartGroupID",
        "label": "PartGroupID",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "parentID",
        "csName": "ParentID",
        "label": "ParentID",
        "type": "number"
      },
      {
        "name": "familyID",
        "csName": "FamilyID",
        "label": "FamilyID",
        "type": "text"
      },
      {
        "name": "orderID",
        "csName": "OrderID",
        "label": "OrderID",
        "type": "number"
      },
      {
        "name": "groupCode",
        "csName": "GroupCode",
        "label": "GroupCode",
        "type": "text"
      },
      {
        "name": "groupName",
        "csName": "GroupName",
        "label": "GroupName",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-part-type",
    "code": "SerMSTPartType",
    "title": "Loại Hàng Phụ Tùng  (Ser_MST_PartType)",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-mst-part-type",
    "listPath": "/ser-mst-part-type/search-dl",
    "createPath": "/ser-mst-part-type/create",
    "updatePath": "/ser-mst-part-type/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-mst-part-type/{partTypeId}",
    "exportPath": "/ser-mst-part-type/export-hq",
    "wrapKey": null,
    "keyParam": "partTypeId",
    "filters": [
      {
        "name": "partTypeId",
        "label": "partTypeId",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "typeName",
        "label": "typeName",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "partTypeID",
        "csName": "PartTypeID",
        "label": "PartTypeID",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "typeName",
        "csName": "TypeName",
        "label": "TypeName",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      },
      {
        "name": "typeCodeTST",
        "csName": "TypeCodeTST",
        "label": "TypeCodeTST",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-ro-complaint-diagnostic-error",
    "code": "SerMSTROComplaintDiagnosticError",
    "title": "Mã Lỗi Phàn Nàn & Chẩn Đoán  (Ser_MST_ROComplaintDiagnosticError)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-ro-complaint-diagnostic-error",
    "listPath": "/ser-mst-ro-complaint-diagnostic-error/search",
    "createPath": "/ser-mst-ro-complaint-diagnostic-error/save",
    "updatePath": "/ser-mst-ro-complaint-diagnostic-error/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": "/ser-mst-ro-complaint-diagnostic-error/export",
    "wrapKey": null,
    "keyParam": "errorCode",
    "filters": [
      {
        "name": "errorCode",
        "label": "errorCode",
        "type": "text"
      },
      {
        "name": "errorName",
        "label": "errorName",
        "type": "text"
      },
      {
        "name": "errorType",
        "label": "errorType",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Lỗi",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "errorCode",
        "csName": "ErrorCode",
        "label": "Mã lỗi chẩn đoán",
        "type": "text"
      },
      {
        "name": "errorName",
        "csName": "ErrorName",
        "label": "Tên lỗi phàn nàn",
        "type": "text"
      },
      {
        "name": "errorTypeCode",
        "csName": "ErrorTypeCode",
        "label": "Nhóm loại lỗi",
        "type": "text"
      },
      {
        "name": "errorDesc",
        "csName": "ErrorDesc",
        "label": "Mô tả triệu chứng",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Ghi chú xử lý",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Trạng thái hiệu lực",
        "type": "text"
      },
      {
        "name": "createdDate",
        "csName": "CreatedDate",
        "label": "Ngày tạo",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "createdBy",
        "csName": "CreatedBy",
        "label": "Người tạo",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      }
    ],
    "actions": [],
    "wrapArrayKey": "Lst_Ser_MST_ROComplaintDiagnosticError"
  },
  {
    "id": "ser-mst-ro-maintance-setting",
    "code": "SerMSTROMaintanceSetting",
    "title": "Định Mức Bảo Dưỡng CSBH  (Ser_MST_ROMaintanceSetting)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-ro-maintance-setting",
    "listPath": "/ser-mst-ro-maintance-setting/search",
    "createPath": "/ser-mst-ro-maintance-setting/save",
    "updatePath": "/ser-mst-ro-maintance-setting/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": "/ser-mst-ro-maintance-setting/export-hq",
    "wrapKey": null,
    "keyParam": "romsid",
    "filters": [
      {
        "name": "km",
        "label": "km",
        "type": "number"
      }
    ],
    "fields": [
      {
        "name": "romsid",
        "csName": "ROMSID",
        "label": "ID Mức bảo dưỡng",
        "type": "number"
      },
      {
        "name": "stt",
        "csName": "STT",
        "label": "Số thứ tự",
        "type": "number"
      },
      {
        "name": "km",
        "csName": "Km",
        "label": "Mốc Km bảo dưỡng",
        "type": "number"
      },
      {
        "name": "maintances",
        "csName": "Maintances",
        "label": "Hạng mục bảo dưỡng CSBH",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Trạng thái hoạt động",
        "type": "text"
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Bản ghi",
        "type": "number",
        "readOnly": true
      }
    ],
    "actions": [],
    "wrapArrayKey": "Lst_Ser_MST_ROMaintanceSetting"
  },
  {
    "id": "ser-mst-ro-warranty-photo-type",
    "code": "SerMSTROWarrantyPhotoType",
    "title": "Loại Ảnh Bảo Hành  (Ser_MST_ROWarrantyPhotoType)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-ro-warranty-photo-type",
    "listPath": "/ser-mst-ro-warranty-photo-type/search",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-mst-ro-warranty-photo-type/export-excel",
    "wrapKey": null,
    "keyParam": "rowptCode",
    "filters": [
      {
        "name": "rowptCode",
        "label": "rowptCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "rowptCode",
        "csName": "ROWPTCode",
        "label": "Mã loại ảnh bảo hành",
        "type": "text"
      },
      {
        "name": "rowptName",
        "csName": "ROWPTName",
        "label": "Tên loại ảnh bảo hành",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "orgId",
        "csName": "OrgId",
        "label": "Tổ chức",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Mô tả yêu cầu chụp ảnh",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-ro-warranty-type",
    "code": "SerMSTROWarrantyType",
    "title": "Loại Báo Cáo Bảo Hành  (Ser_MST_ROWarrantyType)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-ro-warranty-type",
    "listPath": "/ser-mst-ro-warranty-type/search",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "rowtid",
    "filters": [
      {
        "name": "rowtid",
        "label": "rowtid",
        "type": "text"
      },
      {
        "name": "rowTypeCode",
        "label": "rowTypeCode",
        "type": "text"
      },
      {
        "name": "rowTypeDtlCode",
        "label": "rowTypeDtlCode",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "rowtid",
        "csName": "ROWTID",
        "label": "Mã loại báo cáo BH",
        "type": "text"
      },
      {
        "name": "rowTypeCode",
        "csName": "ROWTypeCode",
        "label": "Mã nhóm bảo hành",
        "type": "text"
      },
      {
        "name": "rowTypeName",
        "csName": "ROWTypeName",
        "label": "Tên nhóm bảo hành",
        "type": "text"
      },
      {
        "name": "rowTypeDtlCode",
        "csName": "ROWTypeDtlCode",
        "label": "Mã chi tiết BH",
        "type": "text"
      },
      {
        "name": "rowTypeDtlName",
        "csName": "ROWTypeDtlName",
        "label": "Tên chi tiết BH",
        "type": "text"
      },
      {
        "name": "rowPhotoType",
        "csName": "ROWPhotoType",
        "label": "Nhóm ảnh yêu cầu",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-ro-warranty-type-photo-type",
    "code": "SerMSTROWarrantyTypePhotoType",
    "title": "Loại Ảnh Theo Loại Bảo Hành",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-ro-warranty-type-photo-type",
    "listPath": "/ser-mst-ro-warranty-type-photo-type/by-rowt-id",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "rowtid",
    "filters": [
      {
        "name": "rowtId",
        "label": "rowtId",
        "type": "text"
      },
      {
        "name": "rowTypeCode",
        "label": "rowTypeCode",
        "type": "text"
      },
      {
        "name": "rowTypeDtlCode",
        "label": "rowTypeDtlCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Ánh xạ",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "rowtid",
        "csName": "ROWTID",
        "label": "Mã loại bảo hành",
        "type": "text"
      },
      {
        "name": "rowTypeCode",
        "csName": "ROWTypeCode",
        "label": "Mã nhóm BH",
        "type": "text"
      },
      {
        "name": "rowTypeName",
        "csName": "ROWTypeName",
        "label": "Tên nhóm BH",
        "type": "text"
      },
      {
        "name": "rowTypeDtlCode",
        "csName": "ROWTypeDtlCode",
        "label": "Mã chi tiết BH",
        "type": "text"
      },
      {
        "name": "rowTypeDtlName",
        "csName": "ROWTypeDtlName",
        "label": "Tên chi tiết BH",
        "type": "text"
      },
      {
        "name": "rowptCode",
        "csName": "ROWPTCode",
        "label": "Mã loại ảnh",
        "type": "text"
      },
      {
        "name": "rowptName",
        "csName": "ROWPTName",
        "label": "Tên loại ảnh yêu cầu",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-ro-warranty-work",
    "code": "SerMSTROWarrantyWork",
    "title": "Công Việc Bảo Hành  (Ser_MST_ROWarrantyWork)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-ro-warranty-work",
    "listPath": "/ser-mst-ro-warranty-work/search",
    "createPath": "/ser-mst-ro-warranty-work/save",
    "updatePath": "/ser-mst-ro-warranty-work/save",
    "updateMethod": "POST",
    "deletePath": null,
    "exportPath": "/ser-mst-ro-warranty-work/export",
    "wrapKey": null,
    "keyParam": "rowWorkCode",
    "filters": [
      {
        "name": "rowWorkCode",
        "label": "rowWorkCode",
        "type": "text"
      },
      {
        "name": "rowWorkName",
        "label": "rowWorkName",
        "type": "text"
      },
      {
        "name": "modelCode",
        "label": "modelCode",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "stt",
        "csName": "STT",
        "label": "STT",
        "type": "number"
      },
      {
        "name": "rowWorkCode",
        "csName": "ROWWorkCode",
        "label": "Mã công việc BH",
        "type": "text"
      },
      {
        "name": "rowWorkName",
        "csName": "ROWWorkName",
        "label": "Tên công việc bảo hành",
        "type": "text"
      },
      {
        "name": "model",
        "csName": "Model",
        "label": "Dòng xe áp dụng",
        "type": "text"
      },
      {
        "name": "appTypeCode",
        "csName": "AppTypeCode",
        "label": "Loại áp dụng",
        "type": "text"
      },
      {
        "name": "price",
        "csName": "Price",
        "label": "Đơn giá chuẩn",
        "type": "number"
      },
      {
        "name": "ratePrice",
        "csName": "RatePrice",
        "label": "Đơn giá giờ công",
        "type": "number"
      },
      {
        "name": "rateHour",
        "csName": "RateHour",
        "label": "Giờ công định mức",
        "type": "number"
      },
      {
        "name": "vat",
        "csName": "VAT",
        "label": "Thuế VAT (%)",
        "type": "number"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Ghi chú",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      }
    ],
    "actions": [],
    "wrapArrayKey": "Lst_Ser_MST_ROWarrantyWork"
  },
  {
    "id": "ser-mst-cus-service-factor",
    "code": "SerMstCusServiceFactor",
    "title": "Hệ Số Dịch Vụ Khách Hàng  (Ser_Mst_CusServiceFactor)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-cus-service-factor",
    "listPath": "/ser-mst-cus-service-factor/search-dl",
    "createPath": null,
    "updatePath": "/ser-mst-cus-service-factor/update",
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "serID",
    "filters": [
      {
        "name": "serId",
        "label": "serId",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "cusTypeId",
        "label": "cusTypeId",
        "type": "number"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "serID",
        "csName": "SerID",
        "label": "ID Công việc dịch vụ",
        "type": "number"
      },
      {
        "name": "serCode",
        "csName": "SerCode",
        "label": "Mã công việc",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "serName",
        "csName": "SerName",
        "label": "Tên công việc",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "cusTypeID",
        "csName": "CusTypeID",
        "label": "ID Loại khách hàng",
        "type": "number"
      },
      {
        "name": "cusTypeName",
        "csName": "CusTypeName",
        "label": "Tên loại khách hàng",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "basePrice",
        "csName": "BasePrice",
        "label": "Đơn giá gốc",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "factor",
        "csName": "Factor",
        "label": "Hệ số áp dụng",
        "type": "number"
      },
      {
        "name": "price",
        "csName": "Price",
        "label": "Đơn giá sau hệ số",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      }
    ],
    "actions": [],
    "wrapArrayKey": "Lst_Ser_Mst_CusServiceFactor",
    "wrapParentKeys": [
      "SerID",
      "DealerCode"
    ]
  },
  {
    "id": "ser-mst-file-path-video",
    "code": "SerMstFilePathVideo",
    "title": "Danh Mục Video Hướng Dẫn",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-file-path-video",
    "listPath": "/ser-mst-file-path-video/search",
    "createPath": "/ser-mst-file-path-video/create",
    "updatePath": "/ser-mst-file-path-video/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-mst-file-path-video/{filePathVideoCode}",
    "exportPath": "/ser-mst-file-path-video/export-excel",
    "wrapKey": null,
    "keyParam": "filePathVideoCode",
    "filters": [
      {
        "name": "filePathVideoCode",
        "label": "filePathVideoCode",
        "type": "text"
      },
      {
        "name": "filePathVideoName",
        "label": "filePathVideoName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "filePathVideoCode",
        "csName": "FilePathVideoCode",
        "label": "FilePathVideoCode",
        "type": "text"
      },
      {
        "name": "filePathVideoName",
        "csName": "FilePathVideoName",
        "label": "FilePathVideoName",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      },
      {
        "name": "filePathVideo",
        "csName": "FilePathVideo",
        "label": "FilePathVideo",
        "type": "text"
      },
      {
        "name": "filePathAvatar",
        "csName": "FilePathAvatar",
        "label": "FilePathAvatar",
        "type": "text"
      },
      {
        "name": "fileFullPathAvatar",
        "csName": "FileFullPathAvatar",
        "label": "FileFullPathAvatar",
        "type": "text"
      },
      {
        "name": "idxView",
        "csName": "IdxView",
        "label": "IdxView",
        "type": "number"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-location",
    "code": "SerMstLocation",
    "title": "Vị Trí Kho Phụ Tùng  (Ser_Mst_Location)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-location",
    "listPath": "/ser-mst-location/search-dl",
    "createPath": "/ser-mst-location/create",
    "updatePath": "/ser-mst-location/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-mst-location/{locationId:int}",
    "exportPath": "/ser-mst-location/export-hq",
    "wrapKey": null,
    "keyParam": "locationId",
    "filters": [
      {
        "name": "locationId",
        "label": "locationId",
        "type": "number"
      },
      {
        "name": "locationCode",
        "label": "locationCode",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "locationName",
        "label": "locationName",
        "type": "text"
      },
      {
        "name": "locationType",
        "label": "locationType",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "locationID",
        "csName": "LocationID",
        "label": "LocationID",
        "type": "number"
      },
      {
        "name": "locationCode",
        "csName": "LocationCode",
        "label": "LocationCode",
        "type": "text"
      },
      {
        "name": "locationName",
        "csName": "LocationName",
        "label": "LocationName",
        "type": "text"
      },
      {
        "name": "locationType",
        "csName": "LocationType",
        "label": "LocationType",
        "type": "number"
      },
      {
        "name": "locationSurface",
        "csName": "LocationSurface",
        "label": "LocationSurface",
        "type": "number"
      },
      {
        "name": "locationHight",
        "csName": "LocationHight",
        "label": "LocationHight",
        "type": "number"
      },
      {
        "name": "stockNo",
        "csName": "StockNo",
        "label": "StockNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-model",
    "code": "SerMstModel",
    "title": "Model Xe Đại Lý  (Ser_Mst_Model)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-model",
    "listPath": "/ser-mst-model/search-dl",
    "createPath": "/ser-mst-model/create-dl",
    "updatePath": "/ser-mst-model/update-dl",
    "updateMethod": "PUT",
    "deletePath": "/ser-mst-model/delete-dl/{modelId:int}",
    "exportPath": "/ser-mst-model/export-dl",
    "wrapKey": null,
    "keyParam": "modelId",
    "filters": [
      {
        "name": "tradeMarkCode",
        "label": "tradeMarkCode",
        "type": "text"
      },
      {
        "name": "modelName",
        "label": "modelName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "modelID",
        "csName": "ModelID",
        "label": "ModelID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "tradeMarkCode",
        "csName": "TradeMarkCode",
        "label": "TradeMarkCode",
        "type": "text"
      },
      {
        "name": "productionCode",
        "csName": "ProductionCode",
        "label": "ProductionCode",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "ModelName",
        "type": "text"
      },
      {
        "name": "modelCode",
        "csName": "ModelCode",
        "label": "ModelCode",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-model-aud-image",
    "code": "SerMstModelAudImage",
    "title": "Danh Mục Ảnh Kiểm Tra Model",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-model-aud-image",
    "listPath": "/ser-mst-model-aud-image/search",
    "createPath": "/ser-mst-model-aud-image/create",
    "updatePath": "/ser-mst-model-aud-image/update",
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-mst-model-aud-image/export-excel",
    "wrapKey": null,
    "keyParam": "receptionFAudType",
    "filters": [
      {
        "name": "receptionFAudType",
        "label": "receptionFAudType",
        "type": "text"
      },
      {
        "name": "modelCode",
        "label": "modelCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "receptionFAudType",
        "csName": "ReceptionFAudType",
        "label": "ReceptionFAudType",
        "type": "text"
      },
      {
        "name": "modelCode",
        "csName": "ModelCode",
        "label": "ModelCode",
        "type": "text"
      },
      {
        "name": "filePath",
        "csName": "FilePath",
        "label": "FilePath",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "FlagActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-part",
    "code": "SerMstPart",
    "title": "Danh mục phụ tùng (Ser_MST_Part)",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-mst-part",
    "listPath": "/ser-mst-part/search-dl",
    "createPath": "/ser-mst-part/create",
    "updatePath": "/ser-mst-part/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-mst-part/{partId:int}",
    "exportPath": "/ser-mst-part/export-hq",
    "wrapKey": null,
    "keyParam": "partId",
    "filters": [
      {
        "name": "partID",
        "label": "partID",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      },
      {
        "name": "engName",
        "label": "engName",
        "type": "text"
      },
      {
        "name": "vieName",
        "label": "vieName",
        "type": "text"
      },
      {
        "name": "cusTypeID",
        "label": "cusTypeID",
        "type": "text"
      },
      {
        "name": "freqUsed",
        "label": "freqUsed",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      },
      {
        "name": "partGroupID",
        "label": "partGroupID",
        "type": "text"
      },
      {
        "name": "partTypeID",
        "label": "partTypeID",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "partID",
        "csName": "PartID",
        "label": "PartID",
        "type": "number"
      },
      {
        "name": "partGroupID",
        "csName": "PartGroupID",
        "label": "PartGroupID",
        "type": "text"
      },
      {
        "name": "partGroupName",
        "csName": "PartGroupName",
        "label": "PartGroupName",
        "type": "text"
      },
      {
        "name": "partTypeID",
        "csName": "PartTypeID",
        "label": "PartTypeID",
        "type": "text"
      },
      {
        "name": "partTypeName",
        "csName": "PartTypeName",
        "label": "PartTypeName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "partCode",
        "csName": "PartCode",
        "label": "PartCode",
        "type": "text"
      },
      {
        "name": "engName",
        "csName": "EngName",
        "label": "EngName",
        "type": "text"
      },
      {
        "name": "vieName",
        "csName": "VieName",
        "label": "VieName",
        "type": "text"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      },
      {
        "name": "unit",
        "csName": "Unit",
        "label": "Unit",
        "type": "text"
      },
      {
        "name": "location",
        "csName": "Location",
        "label": "Location",
        "type": "text"
      },
      {
        "name": "vAT",
        "csName": "VAT",
        "label": "VAT",
        "type": "number"
      },
      {
        "name": "quantity",
        "csName": "Quantity",
        "label": "Quantity",
        "type": "number"
      },
      {
        "name": "minQuantity",
        "csName": "MinQuantity",
        "label": "MinQuantity",
        "type": "number"
      },
      {
        "name": "cost",
        "csName": "Cost",
        "label": "Cost",
        "type": "number"
      },
      {
        "name": "price",
        "csName": "Price",
        "label": "Price",
        "type": "number"
      },
      {
        "name": "model",
        "csName": "Model",
        "label": "Model",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-part-sp",
    "code": "SerMstPartSP",
    "title": "Phụ Tùng Chậm Luân Chuyển Đề Xuất Chia Sẻ",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-mst-part-sp",
    "listPath": "/ser-mst-part-sp/search-dl",
    "createPath": "/ser-mst-part-sp/create-dl",
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-mst-part-sp/export-dl",
    "wrapKey": null,
    "keyParam": "partCode",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      },
      {
        "name": "vieName",
        "label": "vieName",
        "type": "text"
      },
      {
        "name": "notRotateFrom",
        "label": "notRotateFrom",
        "type": "number"
      },
      {
        "name": "notRotateTo",
        "label": "notRotateTo",
        "type": "number"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "partID",
        "csName": "PartID",
        "label": "ID Phụ tùng",
        "type": "number"
      },
      {
        "name": "partCode",
        "csName": "PartCode",
        "label": "Mã phụ tùng",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "vieName",
        "csName": "VieName",
        "label": "Tên phụ tùng",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "unit",
        "csName": "Unit",
        "label": "Đơn vị tính",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "inStockQuantity",
        "csName": "InStockQuantity",
        "label": "Số lượng tồn",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "minQuantity",
        "csName": "MinQuantity",
        "label": "Tồn tối thiểu",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "kLuanChuyen",
        "csName": "KLuanChuyen",
        "label": "Số ngày không luân chuyển",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "sspdQuantityShare",
        "csName": "SSPDQuantityShare",
        "label": "Đã chia sẻ",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "quantityShare",
        "csName": "QuantityShare",
        "label": "SL đề xuất chia sẻ",
        "type": "number"
      },
      {
        "name": "maxStockInDate",
        "csName": "MaxStockInDate",
        "label": "Ngày nhập gần nhất",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Ghi chú chia sẻ",
        "type": "text"
      }
    ],
    "actions": [],
    "wrapArrayKey": "Lst_SP_SharePart_Detail",
    "wrapParentKeys": [
      "DealerCode"
    ]
  },
  {
    "id": "ser-mst-service",
    "code": "SerMstService",
    "title": "Danh Mục Công Việc Dịch Vụ  (Ser_MST_Service)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-service",
    "listPath": "/ser-mst-service/search-dl",
    "createPath": "/ser-mst-service/create",
    "updatePath": "/ser-mst-service/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-mst-service/{serId}",
    "exportPath": "/ser-mst-service/export-hq",
    "wrapKey": null,
    "keyParam": "serId",
    "filters": [
      {
        "name": "serCode",
        "label": "serCode",
        "type": "text"
      },
      {
        "name": "serName",
        "label": "serName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "roType",
        "label": "roType",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      },
      {
        "name": "flagWarranty",
        "label": "flagWarranty",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "serID",
        "csName": "SerID",
        "label": "SerID",
        "type": "text"
      },
      {
        "name": "typeID",
        "csName": "TypeID",
        "label": "TypeID",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "serCode",
        "csName": "SerCode",
        "label": "SerCode",
        "type": "text"
      },
      {
        "name": "serName",
        "csName": "SerName",
        "label": "SerName",
        "type": "text"
      },
      {
        "name": "serTypeID",
        "csName": "SerTypeID",
        "label": "SerTypeID",
        "type": "text"
      },
      {
        "name": "stdManHour",
        "csName": "StdManHour",
        "label": "StdManHour",
        "type": "number"
      },
      {
        "name": "cost",
        "csName": "Cost",
        "label": "Cost",
        "type": "number"
      },
      {
        "name": "price",
        "csName": "Price",
        "label": "Price",
        "type": "number"
      },
      {
        "name": "vAT",
        "csName": "VAT",
        "label": "VAT",
        "type": "number"
      },
      {
        "name": "model",
        "csName": "Model",
        "label": "Model",
        "type": "text"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      },
      {
        "name": "flagWarranty",
        "csName": "FlagWarranty",
        "label": "FlagWarranty",
        "type": "text"
      },
      {
        "name": "factor",
        "csName": "Factor",
        "label": "Factor",
        "type": "number"
      },
      {
        "name": "rOType",
        "csName": "ROType",
        "label": "ROType",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-service-type",
    "code": "SerMstServiceType",
    "title": "Loại Công Việc Dịch Vụ  (Ser_Mst_ServiceType)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-service-type",
    "listPath": "/ser-mst-service-type/search-dl",
    "createPath": "/ser-mst-service-type/create",
    "updatePath": "/ser-mst-service-type/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-mst-service-type/{typeId}",
    "exportPath": "/ser-mst-service-type/export-hq",
    "wrapKey": null,
    "keyParam": "typeID",
    "filters": [
      {
        "name": "typeId",
        "label": "typeId",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "typeName",
        "label": "typeName",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Bản ghi",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "typeID",
        "csName": "TypeID",
        "label": "Mã loại công việc",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "typeName",
        "csName": "TypeName",
        "label": "Tên loại công việc dịch vụ",
        "type": "text"
      },
      {
        "name": "createdDate",
        "csName": "CreatedDate",
        "label": "Ngày tạo",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "createdBy",
        "csName": "CreatedBy",
        "label": "Người tạo",
        "type": "text",
        "readOnly": true
      },
      {
        "name": "logLUDateTime",
        "csName": "LogLUDateTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLuBy",
        "csName": "LogLuBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-supplier",
    "code": "SerMstSupplier",
    "title": "Danh Mục Nhà Cung Cấp  (Ser_Mst_Supplier)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-supplier",
    "listPath": "/ser-mst-supplier/search-dl",
    "createPath": "/ser-mst-supplier/create",
    "updatePath": "/ser-mst-supplier/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-mst-supplier/{supplierId}",
    "exportPath": "/ser-mst-supplier/export-hq",
    "wrapKey": null,
    "keyParam": "supplierId",
    "filters": [
      {
        "name": "supplierCode",
        "label": "supplierCode",
        "type": "text"
      },
      {
        "name": "supplierName",
        "label": "supplierName",
        "type": "text"
      },
      {
        "name": "address",
        "label": "address",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "supplierID",
        "csName": "SupplierID",
        "label": "SupplierID",
        "type": "text"
      },
      {
        "name": "supplierCode",
        "csName": "SupplierCode",
        "label": "SupplierCode",
        "type": "text"
      },
      {
        "name": "supplierName",
        "csName": "SupplierName",
        "label": "SupplierName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "address",
        "csName": "Address",
        "label": "Address",
        "type": "text"
      },
      {
        "name": "phone",
        "csName": "Phone",
        "label": "Phone",
        "type": "text"
      },
      {
        "name": "fax",
        "csName": "Fax",
        "label": "Fax",
        "type": "text"
      },
      {
        "name": "contactName",
        "csName": "ContactName",
        "label": "ContactName",
        "type": "text"
      },
      {
        "name": "contactPhone",
        "csName": "ContactPhone",
        "label": "ContactPhone",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-mst-trade-mark",
    "code": "SerMstTradeMark",
    "title": "Hiệu Xe / Thương Hiệu  (Ser_Mst_TradeMark)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-mst-trade-mark",
    "listPath": "/ser-mst-trade-mark/search-dl",
    "createPath": "/ser-mst-trade-mark/create",
    "updatePath": "/ser-mst-trade-mark/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-mst-trade-mark/{tradeMarkCode}",
    "exportPath": "/ser-mst-trade-mark/export",
    "wrapKey": null,
    "keyParam": "tradeMarkCode",
    "filters": [
      {
        "name": "keyWork",
        "label": "keyWork",
        "type": "text"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "tradeMarkCode",
        "csName": "TradeMarkCode",
        "label": "TradeMarkCode",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "tradeMarkName",
        "csName": "TradeMarkName",
        "label": "TradeMarkName",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "IsActive",
        "type": "text"
      },
      {
        "name": "logo",
        "csName": "Logo",
        "label": "Logo",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-order-complain",
    "code": "SerOrderComplain",
    "title": "Khiếu Nại Đơn Hàng  (Ser_OrderComplain)",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/ser-order-complain",
    "listPath": "/ser-order-complain/search-dl",
    "createPath": "/ser-order-complain/create",
    "updatePath": "/ser-order-complain/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-order-complain/{orderComplainNo}",
    "exportPath": "/ser-order-complain/export-dl",
    "wrapKey": "Ser_OrderComplain",
    "keyParam": "orderComplainNo",
    "filters": [
      {
        "name": "orderComplainNo",
        "label": "orderComplainNo",
        "type": "text"
      },
      {
        "name": "orderComplainType",
        "label": "orderComplainType",
        "type": "text"
      },
      {
        "name": "dmsStatus",
        "label": "dmsStatus",
        "type": "text"
      },
      {
        "name": "tstStatus",
        "label": "tstStatus",
        "type": "text"
      },
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      },
      {
        "name": "requestOrderNo",
        "label": "requestOrderNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "createFrom",
        "label": "createFrom",
        "type": "date"
      },
      {
        "name": "createTo",
        "label": "createTo",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "orderComplainNo",
        "csName": "OrderComplainNo",
        "label": "OrderComplainNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "dealerName",
        "csName": "DealerName",
        "label": "DealerName",
        "type": "text"
      },
      {
        "name": "orderComplainType",
        "csName": "OrderComplainType",
        "label": "OrderComplainType",
        "type": "text"
      },
      {
        "name": "partCode",
        "csName": "PartCode",
        "label": "PartCode",
        "type": "text"
      },
      {
        "name": "vieName",
        "csName": "VieName",
        "label": "VieName",
        "type": "text"
      },
      {
        "name": "quantity",
        "csName": "Quantity",
        "label": "Quantity",
        "type": "number"
      },
      {
        "name": "vINCode",
        "csName": "VINCode",
        "label": "VINCode",
        "type": "text"
      },
      {
        "name": "description",
        "csName": "Description",
        "label": "Description",
        "type": "text"
      },
      {
        "name": "requestOrderNo",
        "csName": "RequestOrderNo",
        "label": "RequestOrderNo",
        "type": "text"
      },
      {
        "name": "orderNo",
        "csName": "OrderNo",
        "label": "OrderNo",
        "type": "text"
      },
      {
        "name": "transportUnit",
        "csName": "TransportUnit",
        "label": "TransportUnit",
        "type": "text"
      },
      {
        "name": "deliveryDateTime",
        "csName": "DeliveryDateTime",
        "label": "DeliveryDateTime",
        "type": "date"
      },
      {
        "name": "deliveryBy",
        "csName": "DeliveryBy",
        "label": "DeliveryBy",
        "type": "text"
      },
      {
        "name": "deliveryLocation",
        "csName": "DeliveryLocation",
        "label": "DeliveryLocation",
        "type": "text"
      },
      {
        "name": "receiveBy",
        "csName": "ReceiveBy",
        "label": "ReceiveBy",
        "type": "text"
      },
      {
        "name": "assembleDateTime",
        "csName": "AssembleDateTime",
        "label": "AssembleDateTime",
        "type": "date"
      },
      {
        "name": "assembleBy",
        "csName": "AssembleBy",
        "label": "AssembleBy",
        "type": "text"
      }
    ],
    "actions": [
      {
        "label": "send-tst",
        "sub": "{orderComplainNo}/send-tst"
      }
    ]
  },
  {
    "id": "ser-order-part",
    "code": "SerOrderPart",
    "title": "Đơn Đặt Hàng Phụ Tùng NCC  (Ser_Order_Part)",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-order-part",
    "listPath": "/ser-order-part/search-dl",
    "createPath": "/ser-order-part/create",
    "updatePath": "/ser-order-part/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-order-part/{orderPartNo}",
    "exportPath": "/ser-order-part/export-dl",
    "wrapKey": "Ser_Order_Part",
    "keyParam": "orderPartNo",
    "filters": [
      {
        "name": "orderPartNo",
        "label": "orderPartNo",
        "type": "text"
      },
      {
        "name": "orderSuppierNo",
        "label": "orderSuppierNo",
        "type": "text"
      },
      {
        "name": "createDTimeFrom",
        "label": "createDTimeFrom",
        "type": "date"
      },
      {
        "name": "createDTimeTo",
        "label": "createDTimeTo",
        "type": "date"
      },
      {
        "name": "supplierID",
        "label": "supplierID",
        "type": "text"
      },
      {
        "name": "orderPartStatus",
        "label": "orderPartStatus",
        "type": "text"
      },
      {
        "name": "supplierStatus",
        "label": "supplierStatus",
        "type": "text"
      },
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "orderPartNo",
        "csName": "OrderPartNo",
        "label": "OrderPartNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "supplierID",
        "csName": "SupplierID",
        "label": "SupplierID",
        "type": "text"
      },
      {
        "name": "partGroupID",
        "csName": "PartGroupID",
        "label": "PartGroupID",
        "type": "text"
      },
      {
        "name": "deliveryFormCode",
        "csName": "DeliveryFormCode",
        "label": "DeliveryFormCode",
        "type": "text"
      },
      {
        "name": "deliveryLocationCode",
        "csName": "DeliveryLocationCode",
        "label": "DeliveryLocationCode",
        "type": "text"
      },
      {
        "name": "estimatedDeliverDate",
        "csName": "EstimatedDeliverDate",
        "label": "EstimatedDeliverDate",
        "type": "date"
      },
      {
        "name": "requestSuppierDate",
        "csName": "RequestSuppierDate",
        "label": "RequestSuppierDate",
        "type": "date"
      },
      {
        "name": "responseSuppierDate",
        "csName": "ResponseSuppierDate",
        "label": "ResponseSuppierDate",
        "type": "date"
      },
      {
        "name": "orderSuppierNo",
        "csName": "OrderSuppierNo",
        "label": "OrderSuppierNo",
        "type": "text"
      },
      {
        "name": "vIN",
        "csName": "VIN",
        "label": "VIN",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      },
      {
        "name": "flagTST",
        "csName": "FlagTST",
        "label": "FlagTST",
        "type": "text"
      },
      {
        "name": "tSTID",
        "csName": "TSTID",
        "label": "TSTID",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-part-oo",
    "code": "SerPartOO",
    "title": "Phụ Tùng Nợ Khách Hàng",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/ser-part-oo",
    "listPath": "/ser-part-oo/search-dl",
    "createPath": "/ser-part-oo/create-dl",
    "updatePath": "/ser-part-oo/update-dl",
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-part-oo/export-dl",
    "wrapKey": null,
    "keyParam": "dealerCode",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "cvdv",
        "label": "cvdv",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "partCode",
        "csName": "PartCode",
        "label": "PartCode",
        "type": "text"
      },
      {
        "name": "vieName",
        "csName": "VieName",
        "label": "VieName",
        "type": "text"
      },
      {
        "name": "soLuongNo",
        "csName": "SoLuongNo",
        "label": "SoLuongNo",
        "type": "number"
      },
      {
        "name": "soLuongTra",
        "csName": "SoLuongTra",
        "label": "SoLuongTra",
        "type": "number"
      },
      {
        "name": "cVDV",
        "csName": "CVDV",
        "label": "CVDV",
        "type": "text"
      },
      {
        "name": "oOPlateNo",
        "csName": "OOPlateNo",
        "label": "OOPlateNo",
        "type": "text"
      },
      {
        "name": "loaiXe",
        "csName": "LoaiXe",
        "label": "LoaiXe",
        "type": "text"
      },
      {
        "name": "ngayDatHang",
        "csName": "NgayDatHang",
        "label": "NgayDatHang",
        "type": "date"
      },
      {
        "name": "ngayVeDuKien",
        "csName": "NgayVeDuKien",
        "label": "NgayVeDuKien",
        "type": "date"
      },
      {
        "name": "ngayHenTra",
        "csName": "NgayHenTra",
        "label": "NgayHenTra",
        "type": "date"
      },
      {
        "name": "ghiChu",
        "csName": "GhiChu",
        "label": "GhiChu",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-payment",
    "code": "SerPayment",
    "title": "Bảng Kê Phiếu Thu Nợ",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-payment",
    "listPath": "/ser-payment/search-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-payment/export-search-dl",
    "wrapKey": null,
    "keyParam": "paymentID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "paymentFromDate",
        "label": "paymentFromDate",
        "type": "date"
      },
      {
        "name": "paymentDate",
        "label": "paymentDate",
        "type": "date"
      },
      {
        "name": "paymentType",
        "label": "paymentType",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "paymentID",
        "csName": "PaymentID",
        "label": "ID Phiếu thu",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "paymentNo",
        "csName": "PaymentNo",
        "label": "Số phiếu thu nợ",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "paymentType",
        "csName": "PaymentType",
        "label": "Loại đối tượng",
        "type": "text"
      },
      {
        "name": "paymentTypeText",
        "csName": "PaymentTypeText",
        "label": "Đối tượng thu",
        "type": "text"
      },
      {
        "name": "payDate",
        "csName": "PayDate",
        "label": "Ngày thu tiền",
        "type": "date"
      },
      {
        "name": "paymentAmount",
        "csName": "PaymentAmount",
        "label": "Số tiền thu",
        "type": "number"
      },
      {
        "name": "payPersonName",
        "csName": "PayPersonName",
        "label": "Người nộp tiền",
        "type": "text"
      },
      {
        "name": "payPersonIDCardNo",
        "csName": "PayPersonIDCardNo",
        "label": "CMND/CCCD người nộp",
        "type": "text"
      },
      {
        "name": "cusname",
        "csName": "CusName",
        "label": "Tên khách hàng",
        "type": "text"
      },
      {
        "name": "cusphone",
        "csName": "CusPhone",
        "label": "SĐT khách hàng",
        "type": "text"
      },
      {
        "name": "insVieName",
        "csName": "InsVieName",
        "label": "Công ty bảo hiểm",
        "type": "text"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Diễn giải",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-ro",
    "code": "SerRO",
    "title": "SerRO",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ser-ro",
    "listPath": "/ser-ro/search-stockout-dl",
    "createPath": "/ser-ro/create",
    "updatePath": "/ser-ro/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-ro/debit/{cusDebitId:int}",
    "exportPath": "/ser-ro/{roId:int}/export",
    "wrapKey": "Ser_RO",
    "keyParam": "cusDebitId",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "checkInDateFrom",
        "label": "checkInDateFrom",
        "type": "date"
      },
      {
        "name": "checkInDateTo",
        "label": "checkInDateTo",
        "type": "date"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "roNo",
        "label": "roNo",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "rOID",
        "csName": "ROID",
        "label": "ROID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "rONo",
        "csName": "RONo",
        "label": "RONo",
        "type": "text"
      },
      {
        "name": "flagPause",
        "csName": "FlagPause",
        "label": "FlagPause",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      },
      {
        "name": "sRPDDHRemark",
        "csName": "SRPDDHRemark",
        "label": "SRPDDHRemark",
        "type": "text"
      },
      {
        "name": "creator",
        "csName": "Creator",
        "label": "Creator",
        "type": "text"
      },
      {
        "name": "assistant",
        "csName": "Assistant",
        "label": "Assistant",
        "type": "text"
      },
      {
        "name": "engineer",
        "csName": "Engineer",
        "label": "Engineer",
        "type": "text"
      },
      {
        "name": "qA",
        "csName": "QA",
        "label": "QA",
        "type": "text"
      },
      {
        "name": "operator",
        "csName": "Operator",
        "label": "Operator",
        "type": "text"
      },
      {
        "name": "quanDoc",
        "csName": "QuanDoc",
        "label": "QuanDoc",
        "type": "text"
      },
      {
        "name": "cusID",
        "csName": "CusID",
        "label": "CusID",
        "type": "number"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "CusName",
        "type": "text"
      },
      {
        "name": "cusAddress",
        "csName": "CusAddress",
        "label": "CusAddress",
        "type": "text"
      },
      {
        "name": "cusTel",
        "csName": "CusTel",
        "label": "CusTel",
        "type": "text"
      },
      {
        "name": "cusMobile",
        "csName": "CusMobile",
        "label": "CusMobile",
        "type": "text"
      },
      {
        "name": "cusTaxCode",
        "csName": "CusTaxCode",
        "label": "CusTaxCode",
        "type": "text"
      }
    ],
    "actions": [
      {
        "label": "copy",
        "sub": "{roId:int}/copy"
      },
      {
        "label": "create-ro",
        "sub": "{roId:int}/create-ro"
      },
      {
        "label": "service-items-status",
        "sub": "{roId:int}/service-items-status"
      },
      {
        "label": "stockout-order",
        "sub": "{roId:int}/stockout-order"
      }
    ]
  },
  {
    "id": "ser-ro-history",
    "code": "SerROHistory",
    "title": "Lịch Sử Báo Giá RO",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ser-ro-history",
    "listPath": "/ser-ro-history/for-ro-reject",
    "createPath": "/ser-ro-history/create-dl",
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "dealerCode",
    "filters": [
      {
        "name": "roId",
        "label": "roId",
        "type": "number"
      },
      {
        "name": "status",
        "label": "status",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "rOID",
        "csName": "ROID",
        "label": "ROID",
        "type": "number"
      },
      {
        "name": "rONo",
        "csName": "RONo",
        "label": "RONo",
        "type": "text"
      },
      {
        "name": "status",
        "csName": "Status",
        "label": "Status",
        "type": "text"
      },
      {
        "name": "historyDate",
        "csName": "HistoryDate",
        "label": "HistoryDate",
        "type": "date"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-ro-warranty-report",
    "code": "SerROWarrantyReportDealer",
    "title": "Báo Cáo Bảo Hành  (Ser_ROWarrantyReport)",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ser-ro-warranty-report",
    "listPath": "/ser-ro-warranty-report/search-dl",
    "createPath": "/ser-ro-warranty-report/create",
    "updatePath": "/ser-ro-warranty-report/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-ro-warranty-report/{rowId:int}",
    "exportPath": "/ser-ro-warranty-report/export-dl",
    "wrapKey": "Ser_ROWarrantyReport",
    "keyParam": "rowId",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "createdDateFrom",
        "label": "createdDateFrom",
        "type": "date"
      },
      {
        "name": "createdDateTo",
        "label": "createdDateTo",
        "type": "date"
      },
      {
        "name": "rowTypeCode",
        "label": "rowTypeCode",
        "type": "text"
      },
      {
        "name": "rowTypeDtlCode",
        "label": "rowTypeDtlCode",
        "type": "text"
      },
      {
        "name": "isPending",
        "label": "isPending",
        "type": "text"
      },
      {
        "name": "isSent",
        "label": "isSent",
        "type": "text"
      },
      {
        "name": "isConfirmed",
        "label": "isConfirmed",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "rOWID",
        "csName": "ROWID",
        "label": "ROWID",
        "type": "number"
      },
      {
        "name": "rOWNo",
        "csName": "ROWNo",
        "label": "ROWNo",
        "type": "text"
      },
      {
        "name": "rOID",
        "csName": "ROID",
        "label": "ROID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "creator",
        "csName": "Creator",
        "label": "Creator",
        "type": "text"
      },
      {
        "name": "assistant",
        "csName": "Assistant",
        "label": "Assistant",
        "type": "text"
      },
      {
        "name": "startDate",
        "csName": "StartDate",
        "label": "StartDate",
        "type": "date"
      },
      {
        "name": "finishedDate",
        "csName": "FinishedDate",
        "label": "FinishedDate",
        "type": "date"
      },
      {
        "name": "rOWTypeCode",
        "csName": "ROWTypeCode",
        "label": "ROWTypeCode",
        "type": "text"
      },
      {
        "name": "rOWTypeDtlCode",
        "csName": "ROWTypeDtlCode",
        "label": "ROWTypeDtlCode",
        "type": "text"
      },
      {
        "name": "partIDError",
        "csName": "PartIDError",
        "label": "PartIDError",
        "type": "number"
      },
      {
        "name": "errorCodePN",
        "csName": "ErrorCodePN",
        "label": "ErrorCodePN",
        "type": "text"
      },
      {
        "name": "errorCodeCD",
        "csName": "ErrorCodeCD",
        "label": "ErrorCodeCD",
        "type": "text"
      },
      {
        "name": "cusRequest",
        "csName": "CusRequest",
        "label": "CusRequest",
        "type": "text"
      },
      {
        "name": "carStatus",
        "csName": "CarStatus",
        "label": "CarStatus",
        "type": "text"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      },
      {
        "name": "flagReadySend",
        "csName": "FlagReadySend",
        "label": "FlagReadySend",
        "type": "text"
      },
      {
        "name": "naturalCode",
        "csName": "NaturalCode",
        "label": "NaturalCode",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-ro-warranty-report-htc-rlu",
    "code": "SerROWarrantyReportHTCRLU",
    "title": "Báo Cáo Bảo Hành Xe CKD (HQ)",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ser-ro-warranty-report-htc-rlu",
    "listPath": "/ser-ro-warranty-report-htc-rlu/search-hq",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-ro-warranty-report-htc-rlu/export-hq",
    "wrapKey": null,
    "keyParam": "rowID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "fromDate",
        "label": "fromDate",
        "type": "date"
      },
      {
        "name": "toDate",
        "label": "toDate",
        "type": "date"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "rowID",
        "csName": "ROWID",
        "label": "ID BCBH",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "rowNo",
        "csName": "ROWNo",
        "label": "Số BCBH đại lý",
        "type": "text"
      },
      {
        "name": "htcrowNo",
        "csName": "HTCROWNo",
        "label": "Số BCBH HQ",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "dealerName",
        "csName": "DealerName",
        "label": "Tên đại lý",
        "type": "text"
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số RO",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Model xe CKD",
        "type": "text"
      },
      {
        "name": "km",
        "csName": "Km",
        "label": "Số Km",
        "type": "number"
      },
      {
        "name": "totalAmount",
        "csName": "TotalAmount",
        "label": "Tổng tiền BH",
        "type": "number"
      },
      {
        "name": "warrantyStatusText",
        "csName": "WarrantyStatusText",
        "label": "Trạng thái duyệt",
        "type": "text"
      },
      {
        "name": "hmcApiStatus",
        "csName": "HMCApiStatus",
        "label": "Trạng thái đồng bộ HMC",
        "type": "text"
      },
      {
        "name": "approvedDate",
        "csName": "ApprovedDate",
        "label": "Ngày duyệt",
        "type": "date"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-ro-warranty-report-htc-rluu",
    "code": "SerROWarrantyReportHTCRLUU",
    "title": "Báo Cáo Bảo Hành Xe SOLATI (HQ)",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ser-ro-warranty-report-htc-rluu",
    "listPath": "/ser-ro-warranty-report-htc-rluu/search-hq",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-ro-warranty-report-htc-rluu/export-search-hq",
    "wrapKey": null,
    "keyParam": "rowID",
    "filters": [],
    "fields": [
      {
        "name": "rowID",
        "csName": "ROWID",
        "label": "ID BCBH",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "rowNo",
        "csName": "ROWNo",
        "label": "Số BCBH đại lý",
        "type": "text"
      },
      {
        "name": "htcrowNo",
        "csName": "HTCROWNo",
        "label": "Số BCBH HQ",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "dealerName",
        "csName": "DealerName",
        "label": "Tên đại lý",
        "type": "text"
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số RO",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Model Solati",
        "type": "text"
      },
      {
        "name": "km",
        "csName": "Km",
        "label": "Số Km",
        "type": "number"
      },
      {
        "name": "totalAmount",
        "csName": "TotalAmount",
        "label": "Tổng tiền BH",
        "type": "number"
      },
      {
        "name": "warrantyStatusText",
        "csName": "WarrantyStatusText",
        "label": "Trạng thái duyệt",
        "type": "text"
      },
      {
        "name": "clmRcptNo",
        "csName": "ClmRcptNo",
        "label": "Số hồ sơ HMC",
        "type": "text"
      },
      {
        "name": "approvedDate",
        "csName": "ApprovedDate",
        "label": "Ngày duyệt",
        "type": "date"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-ro-warranty-report-htmv",
    "code": "SerROWarrantyReportHTMV",
    "title": "Báo Cáo Bảo Hành Xe HTMV (HQ)",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ser-ro-warranty-report-htmv",
    "listPath": "/ser-ro-warranty-report-htmv/search-hq",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-ro-warranty-report-htmv/export-hq",
    "wrapKey": null,
    "keyParam": "rowID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "fromDate",
        "label": "fromDate",
        "type": "date"
      },
      {
        "name": "toDate",
        "label": "toDate",
        "type": "date"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "rowID",
        "csName": "ROWID",
        "label": "ID BCBH",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "rowNo",
        "csName": "ROWNo",
        "label": "Số BCBH đại lý",
        "type": "text"
      },
      {
        "name": "htcrowNo",
        "csName": "HTCROWNo",
        "label": "Số BCBH HQ",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "dealerName",
        "csName": "DealerName",
        "label": "Tên đại lý",
        "type": "text"
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số RO",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Model xe HTMV",
        "type": "text"
      },
      {
        "name": "km",
        "csName": "Km",
        "label": "Số Km",
        "type": "number"
      },
      {
        "name": "totalAmount",
        "csName": "TotalAmount",
        "label": "Tổng tiền BH",
        "type": "number"
      },
      {
        "name": "warrantyStatusText",
        "csName": "WarrantyStatusText",
        "label": "Trạng thái duyệt",
        "type": "text"
      },
      {
        "name": "hmcApiStatus",
        "csName": "HMCApiStatus",
        "label": "Trạng thái gửi HMC",
        "type": "text"
      },
      {
        "name": "approvedDate",
        "csName": "ApprovedDate",
        "label": "Ngày duyệt",
        "type": "date"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-ro-warranty-report-npp",
    "code": "SerROWarrantyReportNPP",
    "title": "Duyệt Bảo Hành NPP/HQ  (Ser_ROWarrantyReport)",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ser-ro-warranty-report-npp",
    "listPath": "/ser-ro-warranty-report-npp/search-hq",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-ro-warranty-report-npp/export-hq",
    "wrapKey": null,
    "keyParam": "rowID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "rowNo",
        "label": "rowNo",
        "type": "text"
      },
      {
        "name": "htcRowNo",
        "label": "htcRowNo",
        "type": "text"
      },
      {
        "name": "frameNo",
        "label": "frameNo",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "createdDateFrom",
        "label": "createdDateFrom",
        "type": "date"
      },
      {
        "name": "createdDateTo",
        "label": "createdDateTo",
        "type": "date"
      },
      {
        "name": "approvedDateFrom",
        "label": "approvedDateFrom",
        "type": "date"
      },
      {
        "name": "approvedDateTo",
        "label": "approvedDateTo",
        "type": "date"
      },
      {
        "name": "rowTypeCode",
        "label": "rowTypeCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "rowID",
        "csName": "ROWID",
        "label": "ID BCBH",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "rowNo",
        "csName": "ROWNo",
        "label": "Số BCBH đại lý",
        "type": "text"
      },
      {
        "name": "htcrowNo",
        "csName": "HTCROWNo",
        "label": "Số BCBH NPP/HQ",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "dealerName",
        "csName": "DealerName",
        "label": "Tên đại lý",
        "type": "text"
      },
      {
        "name": "rowTypeName",
        "csName": "ROWTypeName",
        "label": "Loại bảo hành",
        "type": "text"
      },
      {
        "name": "rowTypeDtlName",
        "csName": "ROWTypeDtlName",
        "label": "Chi tiết loại BH",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số",
        "type": "text"
      },
      {
        "name": "km",
        "csName": "Km",
        "label": "Số Km",
        "type": "number"
      },
      {
        "name": "totalAmount",
        "csName": "TotalAmount",
        "label": "Tổng giá trị BH",
        "type": "number"
      },
      {
        "name": "warrantyStatus",
        "csName": "WarrantyStatus",
        "label": "Trạng thái duyệt",
        "type": "text"
      },
      {
        "name": "hmcApiStatus",
        "csName": "HMCApiStatus",
        "label": "Trạng thái HMC",
        "type": "text"
      },
      {
        "name": "approvedDate",
        "csName": "ApprovedDate",
        "label": "Ngày duyệt",
        "type": "date"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-reception-f",
    "code": "SerReceptionF",
    "title": "Phiếu Tiếp Nhận / Giao Xe",
    "group": "2. Lệnh sửa chữa & Xưởng (RO)",
    "path": "/ser-reception-f",
    "listPath": "/ser-reception-f/search-dl",
    "createPath": "/ser-reception-f/create-dl",
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": "/ser-reception-f/{receptionFNo}",
    "exportPath": "/ser-reception-f/export-dl",
    "wrapKey": null,
    "keyParam": "receptionFNo",
    "filters": [
      {
        "name": "receptionFNo",
        "label": "receptionFNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "cusName",
        "label": "cusName",
        "type": "text"
      },
      {
        "name": "status",
        "label": "status",
        "type": "text"
      },
      {
        "name": "createdDateTimeFrom",
        "label": "createdDateTimeFrom",
        "type": "date"
      },
      {
        "name": "createdDateTimeTo",
        "label": "createdDateTimeTo",
        "type": "date"
      }
    ],
    "fields": [
      {
        "name": "receptionFNo",
        "csName": "ReceptionFNo",
        "label": "ReceptionFNo",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "cusID",
        "csName": "CusID",
        "label": "CusID",
        "type": "number"
      },
      {
        "name": "carID",
        "csName": "CarID",
        "label": "CarID",
        "type": "number"
      },
      {
        "name": "km",
        "csName": "Km",
        "label": "Km",
        "type": "number"
      },
      {
        "name": "fuelLevel",
        "csName": "FuelLevel",
        "label": "FuelLevel",
        "type": "text"
      },
      {
        "name": "cusRequest",
        "csName": "CusRequest",
        "label": "CusRequest",
        "type": "text"
      },
      {
        "name": "backRepairStatus",
        "csName": "BackRepairStatus",
        "label": "BackRepairStatus",
        "type": "text"
      },
      {
        "name": "levelOfInspection",
        "csName": "LevelOfInspection",
        "label": "LevelOfInspection",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "PlateNo",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "ModelName",
        "type": "text"
      },
      {
        "name": "frameno",
        "csName": "Frameno",
        "label": "Frameno",
        "type": "text"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "CusName",
        "type": "text"
      },
      {
        "name": "cusMobile",
        "csName": "CusMobile",
        "label": "CusMobile",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Remark",
        "type": "text"
      },
      {
        "name": "receptionFStatus",
        "csName": "ReceptionFStatus",
        "label": "ReceptionFStatus",
        "type": "text"
      },
      {
        "name": "rONo",
        "csName": "RONo",
        "label": "RONo",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-service-package",
    "code": "SerServicePackage",
    "title": "Gói Dịch Vụ  (Ser_ServicePackage)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-service-package",
    "listPath": "/ser-service-package/search-dl",
    "createPath": "/ser-service-package/create",
    "updatePath": "/ser-service-package/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-service-package/{servicePackageId:int}",
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "servicePackageId",
    "filters": [
      {
        "name": "servicePackageNo",
        "label": "servicePackageNo",
        "type": "text"
      },
      {
        "name": "servicePackageName",
        "label": "servicePackageName",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "isPublicFlag",
        "label": "isPublicFlag",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "servicePackageID",
        "csName": "ServicePackageID",
        "label": "ServicePackageID",
        "type": "number"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "servicePackageNo",
        "csName": "ServicePackageNo",
        "label": "ServicePackageNo",
        "type": "text"
      },
      {
        "name": "servicePackageName",
        "csName": "ServicePackageName",
        "label": "ServicePackageName",
        "type": "text"
      },
      {
        "name": "takingTime",
        "csName": "TakingTime",
        "label": "TakingTime",
        "type": "number"
      },
      {
        "name": "description",
        "csName": "Description",
        "label": "Description",
        "type": "text"
      },
      {
        "name": "creator",
        "csName": "Creator",
        "label": "Creator",
        "type": "text"
      },
      {
        "name": "isPublicFlag",
        "csName": "IsPublicFlag",
        "label": "IsPublicFlag",
        "type": "text"
      },
      {
        "name": "isUserBasePrice",
        "csName": "IsUserBasePrice",
        "label": "IsUserBasePrice",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-supplier-debit-payment",
    "code": "SerSupplierDebitPayment",
    "title": "Công Nợ & Chi Trả Nhà Cung Cấp",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-supplier-debit-payment",
    "listPath": "/ser-supplier-debit-payment/search-dl",
    "createPath": "/ser-supplier-debit-payment/create-dl",
    "updatePath": "/ser-supplier-debit-payment/update-dl",
    "updateMethod": "PUT",
    "deletePath": "/ser-supplier-debit-payment/{paymentId:int}",
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "paymentId",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "supplierName",
        "label": "supplierName",
        "type": "text"
      },
      {
        "name": "isDebit",
        "label": "isDebit",
        "type": "text"
      },
      {
        "name": "supplierCode",
        "label": "supplierCode",
        "type": "text"
      },
      {
        "name": "supplierId",
        "label": "supplierId",
        "type": "number"
      }
    ],
    "fields": [
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "paymentID",
        "csName": "PaymentID",
        "label": "PaymentID",
        "type": "number"
      },
      {
        "name": "cusID",
        "csName": "CusID",
        "label": "CusID",
        "type": "number"
      },
      {
        "name": "insNo",
        "csName": "InsNo",
        "label": "InsNo",
        "type": "text"
      },
      {
        "name": "supplierID",
        "csName": "SupplierID",
        "label": "SupplierID",
        "type": "number"
      },
      {
        "name": "paymentAmount",
        "csName": "PaymentAmount",
        "label": "PaymentAmount",
        "type": "number"
      },
      {
        "name": "payPersonName",
        "csName": "PayPersonName",
        "label": "PayPersonName",
        "type": "text"
      },
      {
        "name": "payPersonIDCardNo",
        "csName": "PayPersonIDCardNo",
        "label": "PayPersonIDCardNo",
        "type": "text"
      },
      {
        "name": "payDate",
        "csName": "PayDate",
        "label": "PayDate",
        "type": "date"
      },
      {
        "name": "note",
        "csName": "Note",
        "label": "Note",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-supplier-payment",
    "code": "SerSupplierPayment",
    "title": "Xuất Trả Nhà Cung Cấp  (Ser_SupplierPayment)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-supplier-payment",
    "listPath": "/ser-supplier-payment/search-dl",
    "createPath": "/ser-supplier-payment/create-dl",
    "updatePath": "/ser-supplier-payment/update-dl",
    "updateMethod": "PUT",
    "deletePath": "/ser-supplier-payment/{supplierPaymentNo}",
    "exportPath": "/ser-supplier-payment/export-dl",
    "wrapKey": "Ser_SupplierPayment",
    "keyParam": "supplierPaymentNo",
    "filters": [
      {
        "name": "supplierPaymentNo",
        "label": "supplierPaymentNo",
        "type": "text"
      },
      {
        "name": "supplierId",
        "label": "supplierId",
        "type": "text"
      },
      {
        "name": "status",
        "label": "status",
        "type": "text"
      },
      {
        "name": "createFrom",
        "label": "createFrom",
        "type": "date"
      },
      {
        "name": "createTo",
        "label": "createTo",
        "type": "date"
      },
      {
        "name": "paymentFrom",
        "label": "paymentFrom",
        "type": "date"
      },
      {
        "name": "paymentTo",
        "label": "paymentTo",
        "type": "date"
      },
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "supplierPaymentNo",
        "csName": "SupplierPaymentNo",
        "label": "SupplierPaymentNo",
        "type": "text"
      },
      {
        "name": "supplierID",
        "csName": "SupplierID",
        "label": "SupplierID",
        "type": "text"
      },
      {
        "name": "supplierName",
        "csName": "SupplierName",
        "label": "SupplierName",
        "type": "text"
      },
      {
        "name": "address",
        "csName": "Address",
        "label": "Address",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "DealerCode",
        "type": "text"
      },
      {
        "name": "paymentDTime",
        "csName": "PaymentDTime",
        "label": "PaymentDTime",
        "type": "date"
      },
      {
        "name": "description",
        "csName": "Description",
        "label": "Description",
        "type": "text"
      },
      {
        "name": "paymentBy",
        "csName": "PaymentBy",
        "label": "PaymentBy",
        "type": "text"
      },
      {
        "name": "paymentType",
        "csName": "PaymentType",
        "label": "PaymentType",
        "type": "text"
      },
      {
        "name": "tSTRequestNo",
        "csName": "TSTRequestNo",
        "label": "TSTRequestNo",
        "type": "text"
      },
      {
        "name": "orderPartNo",
        "csName": "OrderPartNo",
        "label": "OrderPartNo",
        "type": "text"
      }
    ],
    "actions": [
      {
        "label": "approve-dl",
        "sub": "{supplierPaymentNo}/approve-dl"
      }
    ]
  },
  {
    "id": "ser-technical-library",
    "code": "SerTechnicalLibrary",
    "title": "Thư Viện Kỹ Thuật  (Ser_Technical_Library)",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/ser-technical-library",
    "listPath": "/ser-technical-library/search-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/ser-technical-library/export-dl",
    "wrapKey": null,
    "keyParam": "technicalLibraryCode",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "userDealerCode",
        "label": "userDealerCode",
        "type": "text"
      },
      {
        "name": "model",
        "label": "model",
        "type": "text"
      },
      {
        "name": "engine",
        "label": "engine",
        "type": "text"
      },
      {
        "name": "remark",
        "label": "remark",
        "type": "text"
      },
      {
        "name": "type",
        "label": "type",
        "type": "text"
      },
      {
        "name": "version",
        "label": "version",
        "type": "text"
      },
      {
        "name": "createdDateFrom",
        "label": "createdDateFrom",
        "type": "date"
      },
      {
        "name": "createdDateTo",
        "label": "createdDateTo",
        "type": "date"
      },
      {
        "name": "isActive",
        "label": "isActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "technicalLibraryCode",
        "csName": "TechnicalLibraryCode",
        "label": "Mã hồ sơ kỹ thuật",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "dealerName",
        "csName": "DealerName",
        "label": "Tên đại lý",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "model",
        "csName": "Model",
        "label": "Dòng xe",
        "type": "text"
      },
      {
        "name": "engine",
        "csName": "Engine",
        "label": "Động cơ",
        "type": "text"
      },
      {
        "name": "gear",
        "csName": "Gear",
        "label": "Hộp số",
        "type": "text"
      },
      {
        "name": "version",
        "csName": "Version",
        "label": "Đời xe / Phiên bản",
        "type": "text"
      },
      {
        "name": "reRepairType",
        "csName": "ReRepairType",
        "label": "Loại ca kỹ thuật",
        "type": "text"
      },
      {
        "name": "reRepairReason",
        "csName": "ReRepairReason",
        "label": "Nguyên nhân hư hỏng",
        "type": "text"
      },
      {
        "name": "reRepairSolution",
        "csName": "ReRepairSolution",
        "label": "Giải pháp khắc phục",
        "type": "text"
      },
      {
        "name": "type",
        "csName": "Type",
        "label": "Phân loại",
        "type": "text"
      },
      {
        "name": "isActive",
        "csName": "IsActive",
        "label": "Đã duyệt hiển thị",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "service-status",
    "code": "ServiceStatus",
    "title": "Tình Trạng Dịch Vụ",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/service-status",
    "listPath": "/service-status/search-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "roID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "flagChoSua",
        "label": "flagChoSua",
        "type": "text"
      },
      {
        "name": "flagDangSua",
        "label": "flagDangSua",
        "type": "text"
      },
      {
        "name": "flagRepaired",
        "label": "flagRepaired",
        "type": "text"
      },
      {
        "name": "flagCheckEnd",
        "label": "flagCheckEnd",
        "type": "text"
      },
      {
        "name": "flagPaid",
        "label": "flagPaid",
        "type": "text"
      },
      {
        "name": "flagFinished",
        "label": "flagFinished",
        "type": "text"
      },
      {
        "name": "flagReject",
        "label": "flagReject",
        "type": "text"
      },
      {
        "name": "flagKhongDung",
        "label": "flagKhongDung",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "roID",
        "csName": "ROID",
        "label": "ID RO",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số lệnh sửa chữa",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "Khách hàng",
        "type": "text"
      },
      {
        "name": "trademarkNameModel",
        "csName": "TrademarkNameModel",
        "label": "Hiệu / Model xe",
        "type": "text"
      },
      {
        "name": "creatorName",
        "csName": "CreatorName",
        "label": "Cố vấn dịch vụ",
        "type": "text"
      },
      {
        "name": "checkInDate",
        "csName": "CheckInDate",
        "label": "Giờ tiếp nhận",
        "type": "date"
      },
      {
        "name": "planedDeliveryDate",
        "csName": "PlanedDeliveryDate",
        "label": "Dự kiến giao xe",
        "type": "date"
      },
      {
        "name": "checkEndDate",
        "csName": "CheckEndDate",
        "label": "Giờ hoàn thành KCS",
        "type": "date"
      },
      {
        "name": "paidCreatedDate",
        "csName": "PaidCreatedDate",
        "label": "Giờ thanh toán",
        "type": "date"
      },
      {
        "name": "status",
        "csName": "Status",
        "label": "Mã trạng thái",
        "type": "text"
      },
      {
        "name": "statusName",
        "csName": "StatusName",
        "label": "Trạng thái tiến độ",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "status-service-admin",
    "code": "StatusServiceAdmin",
    "title": "Trạng Thái Dịch Vụ Cho KH",
    "group": "7. Danh mục Hệ thống (Mst / Map / File)",
    "path": "/status-service-admin",
    "listPath": "/status-service-admin/search-dl",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "roID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "roID",
        "csName": "ROID",
        "label": "ID RO",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số lệnh sửa chữa",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "trademarkNameModel",
        "csName": "TrademarkNameModel",
        "label": "Hiệu / Model xe",
        "type": "text"
      },
      {
        "name": "statusNew",
        "csName": "StatusNew",
        "label": "Trạng thái hiển thị KH",
        "type": "text"
      },
      {
        "name": "planedDeliveryDate",
        "csName": "PlanedDeliveryDate",
        "label": "Dự kiến giao xe",
        "type": "date"
      },
      {
        "name": "flagPause",
        "csName": "FlagPause",
        "label": "Cờ tạm dừng (0/1)",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "support-dealer",
    "code": "SupportDealer",
    "title": "Hỗ Trợ Đại Lý (Model / Bảo Hành RO)",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/support-dealer",
    "listPath": "/support-dealer",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "roID",
    "filters": [],
    "fields": [
      {
        "name": "roID",
        "csName": "ROID",
        "label": "ID RO",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số lệnh sửa chữa",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "Khách hàng",
        "type": "text"
      },
      {
        "name": "modelID",
        "csName": "ModelID",
        "label": "Mã ModelID",
        "type": "text"
      },
      {
        "name": "modelCode",
        "csName": "ModelCode",
        "label": "Mã Model",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Tên Model xe",
        "type": "text"
      },
      {
        "name": "warrantyRegistrationDate",
        "csName": "WarrantyRegistrationDate",
        "label": "Ngày ĐK BH",
        "type": "date"
      },
      {
        "name": "warrantyExpiresDate",
        "csName": "WarrantyExpiresDate",
        "label": "Ngày hết hạn BH",
        "type": "date"
      },
      {
        "name": "statusName",
        "csName": "StatusName",
        "label": "Trạng thái RO",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "support-npp",
    "code": "SupportNPP",
    "title": "Hỗ Trợ NPP (HQ)",
    "group": "5. Đặt hẹn · Khách hàng · CSKH",
    "path": "/support-npp",
    "listPath": "/support-npp/by-quotation-no-hq",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "roID",
    "filters": [
      {
        "name": "quotationNo",
        "label": "quotationNo",
        "type": "text"
      },
      {
        "name": "quatationNo",
        "label": "quatationNo",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "roID",
        "csName": "ROID",
        "label": "ID RO",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "roNo",
        "csName": "RONo",
        "label": "Số báo giá / RO",
        "type": "text"
      },
      {
        "name": "dealerCode",
        "csName": "DealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "cusName",
        "csName": "CusName",
        "label": "Khách hàng",
        "type": "text"
      },
      {
        "name": "plateNo",
        "csName": "PlateNo",
        "label": "Biển số xe",
        "type": "text"
      },
      {
        "name": "frameNo",
        "csName": "FrameNo",
        "label": "Số khung (VIN)",
        "type": "text"
      },
      {
        "name": "modelID",
        "csName": "ModelID",
        "label": "ModelID",
        "type": "text"
      },
      {
        "name": "modelCode",
        "csName": "ModelCode",
        "label": "Mã Model",
        "type": "text"
      },
      {
        "name": "modelName",
        "csName": "ModelName",
        "label": "Tên Model",
        "type": "text"
      },
      {
        "name": "status",
        "csName": "Status",
        "label": "Trạng thái RO",
        "type": "text"
      },
      {
        "name": "warrantyRegistrationDate",
        "csName": "WarrantyRegistrationDate",
        "label": "Ngày ĐK BH",
        "type": "date"
      },
      {
        "name": "warrantyExpiresDate",
        "csName": "WarrantyExpiresDate",
        "label": "Ngày hết hạn BH",
        "type": "date"
      }
    ],
    "actions": []
  },
  {
    "id": "tst-mst-exchange-unit",
    "code": "TSTMstExchangeUnit",
    "title": "Quy Đổi Đơn Vị Tính Phụ Tùng TST",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/tst-mst-exchange-unit",
    "listPath": "/tst-mst-exchange-unit/search",
    "createPath": "/tst-mst-exchange-unit/create",
    "updatePath": "/tst-mst-exchange-unit/update",
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/tst-mst-exchange-unit/export",
    "wrapKey": null,
    "keyParam": "tSTPartCode",
    "filters": [
      {
        "name": "tstPartCode",
        "label": "tstPartCode",
        "type": "text"
      },
      {
        "name": "vieName",
        "label": "vieName",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "tSTPartCode",
        "csName": "TSTPartCode",
        "label": "TSTPartCode",
        "type": "text"
      },
      {
        "name": "vieName",
        "csName": "VieName",
        "label": "VieName",
        "type": "text"
      },
      {
        "name": "tSTUnit",
        "csName": "TSTUnit",
        "label": "TSTUnit",
        "type": "text"
      },
      {
        "name": "dMSUnit",
        "csName": "DMSUnit",
        "label": "DMSUnit",
        "type": "text"
      },
      {
        "name": "exchangeRate",
        "csName": "ExchangeRate",
        "label": "ExchangeRate",
        "type": "number"
      }
    ],
    "actions": []
  },
  {
    "id": "tst-mst-part",
    "code": "TSTMstPart",
    "title": "Phụ Tùng Chính Hãng TST",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/tst-mst-part",
    "listPath": "/tst-mst-part/search",
    "createPath": null,
    "updatePath": "/tst-mst-part/update",
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": "/tst-mst-part/export-dl",
    "wrapKey": null,
    "keyParam": "tstPartCode",
    "filters": [
      {
        "name": "tstPartCode",
        "label": "tstPartCode",
        "type": "text"
      },
      {
        "name": "tstPartName",
        "label": "tstPartName",
        "type": "text"
      },
      {
        "name": "groupCode",
        "label": "groupCode",
        "type": "text"
      },
      {
        "name": "typeCode",
        "label": "typeCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "tstPartCode",
        "csName": "TSTPartCode",
        "label": "Mã phụ tùng TST",
        "type": "text"
      },
      {
        "name": "vieName",
        "csName": "VieName",
        "label": "Tên phụ tùng (Đại lý)",
        "type": "text"
      },
      {
        "name": "vieNameHTC",
        "csName": "VieNameHTC",
        "label": "Tên chuẩn HQ",
        "type": "text"
      },
      {
        "name": "unit",
        "csName": "Unit",
        "label": "ĐVT Đại lý",
        "type": "text"
      },
      {
        "name": "tstUnit",
        "csName": "TSTUnit",
        "label": "ĐVT TST",
        "type": "text"
      },
      {
        "name": "tstPrice",
        "csName": "TSTPrice",
        "label": "Giá TST hiện hành",
        "type": "number"
      },
      {
        "name": "tstPriceBefore",
        "csName": "TSTPriceBefore",
        "label": "Giá kỳ trước",
        "type": "number"
      },
      {
        "name": "tstCost",
        "csName": "TSTCost",
        "label": "Giá vốn TST",
        "type": "number"
      },
      {
        "name": "tstWarrantyPrice",
        "csName": "TSTWarrantyPrice",
        "label": "Giá bảo hành TST",
        "type": "number"
      },
      {
        "name": "vat",
        "csName": "VAT",
        "label": "Thuế VAT (%)",
        "type": "number"
      },
      {
        "name": "minOrderQuantity",
        "csName": "MinOrderQuantity",
        "label": "SL đặt tối thiểu",
        "type": "number"
      },
      {
        "name": "groupCode",
        "csName": "GroupCode",
        "label": "Mã nhóm VTPT",
        "type": "text"
      },
      {
        "name": "typeCode",
        "csName": "TypeCode",
        "label": "Mã phân loại VTPT",
        "type": "text"
      }
    ],
    "actions": [],
    "wrapArrayKey": "Lst_TST_Mst_Part"
  },
  {
    "id": "tst-mst-part-group",
    "code": "TSTMstPartGroup",
    "title": "Nhóm Vật Tư Phụ Tùng TST",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/tst-mst-part-group",
    "listPath": "/tst-mst-part-group/search",
    "createPath": "/tst-mst-part-group/save-hq",
    "updatePath": "/tst-mst-part-group/save-hq",
    "updateMethod": "POST",
    "deletePath": "/tst-mst-part-group/{groupCode}",
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "groupCode",
    "filters": [
      {
        "name": "groupCode",
        "label": "groupCode",
        "type": "text"
      },
      {
        "name": "groupName",
        "label": "groupName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Nhóm",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "groupCode",
        "csName": "GroupCode",
        "label": "Mã nhóm vật tư TST",
        "type": "text"
      },
      {
        "name": "groupName",
        "csName": "GroupName",
        "label": "Tên nhóm vật tư TST",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "partCount",
        "csName": "PartCount",
        "label": "Số mã phụ tùng thuộc nhóm",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "orgId",
        "csName": "OrgId",
        "label": "Tổ chức",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "logLUDTime",
        "csName": "LogLUDTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "tst-mst-part-type",
    "code": "TSTMstPartType",
    "title": "Phân Nhóm Vật Tư Phụ Tùng TST",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/tst-mst-part-type",
    "listPath": "/tst-mst-part-type/search",
    "createPath": "/tst-mst-part-type/save-hq",
    "updatePath": "/tst-mst-part-type/save-hq",
    "updateMethod": "POST",
    "deletePath": "/tst-mst-part-type/{typeCode}",
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "typeCode",
    "filters": [
      {
        "name": "typeCode",
        "label": "typeCode",
        "type": "text"
      },
      {
        "name": "typeName",
        "label": "typeName",
        "type": "text"
      },
      {
        "name": "flagActive",
        "label": "flagActive",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "id",
        "csName": "Id",
        "label": "ID Phân nhóm",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "typeCode",
        "csName": "TypeCode",
        "label": "Mã phân nhóm VTPT TST",
        "type": "text"
      },
      {
        "name": "typeName",
        "csName": "TypeName",
        "label": "Tên phân nhóm VTPT TST",
        "type": "text"
      },
      {
        "name": "flagActive",
        "csName": "FlagActive",
        "label": "Hiệu lực",
        "type": "text"
      },
      {
        "name": "partCount",
        "csName": "PartCount",
        "label": "Số mã phụ tùng thuộc loại",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "orgId",
        "csName": "OrgId",
        "label": "Tổ chức",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "logLUDTime",
        "csName": "LogLUDTime",
        "label": "Cập nhật lúc",
        "type": "date",
        "readOnly": true
      },
      {
        "name": "logLUBy",
        "csName": "LogLUBy",
        "label": "Người cập nhật",
        "type": "text",
        "readOnly": true
      }
    ],
    "actions": []
  },
  {
    "id": "tst-part",
    "code": "TSTPart",
    "title": "Tra Cứu Phụ Tùng TST & Phiếu Giao Hàng",
    "group": "3. Phụ tùng & Kho xưởng",
    "path": "/tst-part",
    "listPath": "/tst-part/search-hq",
    "createPath": null,
    "updatePath": null,
    "updateMethod": "PUT",
    "deletePath": null,
    "exportPath": null,
    "wrapKey": null,
    "keyParam": "productCodeUser",
    "filters": [
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "productCodeUser",
        "csName": "ProductCodeUser",
        "label": "Mã phụ tùng TST",
        "type": "text"
      },
      {
        "name": "productName",
        "csName": "ProductName",
        "label": "Tên phụ tùng",
        "type": "text"
      },
      {
        "name": "unitCode",
        "csName": "UnitCode",
        "label": "Mã ĐVT",
        "type": "text"
      },
      {
        "name": "unitName",
        "csName": "UnitName",
        "label": "Tên ĐVT",
        "type": "text"
      },
      {
        "name": "qtyOrderMin",
        "csName": "QtyOrderMin",
        "label": "SL đặt tối thiểu",
        "type": "number"
      },
      {
        "name": "vatRate",
        "csName": "VATRate",
        "label": "Thuế suất VAT (%)",
        "type": "number"
      },
      {
        "name": "carType",
        "csName": "CarType",
        "label": "Dòng xe áp dụng",
        "type": "text"
      },
      {
        "name": "productCodeUserNew",
        "csName": "ProductCodeUserNew",
        "label": "Mã thay thế mới",
        "type": "text"
      },
      {
        "name": "productCodeUserOld",
        "csName": "ProductCodeUserOld",
        "label": "Mã cũ",
        "type": "text"
      },
      {
        "name": "remark",
        "csName": "Remark",
        "label": "Ghi chú",
        "type": "text"
      }
    ],
    "actions": []
  },
  {
    "id": "ser-inv-stock-balance",
    "code": "SerInvStockBalance",
    "title": "Tồn Kho & Khả Dụng Phụ Tùng (Ser_Inv_StockBalance)",
    "group": "3. Kho phụ tùng & Giá bán",
    "path": "/ser-inv-stock-balance",
    "listPath": "/ser-inv-stock-balance/search-dl",
    "createPath": "/ser-inv-stock-balance/create",
    "updatePath": "/ser-inv-stock-balance/update",
    "updateMethod": "PUT",
    "deletePath": "/ser-inv-stock-balance/{partId}",
    "exportPath": "/ser-inv-stock-balance/export-xlsx",
    "wrapKey": null,
    "keyParam": "partID",
    "filters": [
      {
        "name": "dealerCode",
        "label": "Mã đại lý",
        "type": "text"
      },
      {
        "name": "partCode",
        "label": "Mã phụ tùng",
        "type": "text"
      },
      {
        "name": "locationCode",
        "label": "Vị trí kho",
        "type": "text"
      },
      {
        "name": "keyword",
        "label": "Từ khóa",
        "type": "text"
      }
    ],
    "fields": [
      {
        "name": "partID",
        "csName": "PartID",
        "label": "ID Phụ tùng",
        "type": "number"
      },
      {
        "name": "partCode",
        "csName": "PartCode",
        "label": "Mã phụ tùng",
        "type": "text"
      },
      {
        "name": "vieName",
        "csName": "VieName",
        "label": "Tên phụ tùng",
        "type": "text"
      },
      {
        "name": "unit",
        "csName": "Unit",
        "label": "Đơn vị tính",
        "type": "text"
      },
      {
        "name": "locationID",
        "csName": "LocationID",
        "label": "ID Vị trí kho",
        "type": "number"
      },
      {
        "name": "locationCode",
        "csName": "LocationCode",
        "label": "Mã vị trí kho",
        "type": "text"
      },
      {
        "name": "locationName",
        "csName": "LocationName",
        "label": "Tên vị trí kho",
        "type": "text"
      },
      {
        "name": "inStockQuantity",
        "csName": "InStockQuantity",
        "label": "Tồn kho vật lý",
        "type": "number"
      },
      {
        "name": "availableQuantity",
        "csName": "AvailableQuantity",
        "label": "Số lượng khả dụng",
        "type": "number",
        "readOnly": true
      },
      {
        "name": "stockOutQuantity",
        "csName": "StockOutQuantity",
        "label": "SL đang xuất / giữ",
        "type": "number"
      },
      {
        "name": "price",
        "csName": "Price",
        "label": "Đơn giá",
        "type": "number"
      },
      {
        "name": "vat",
        "csName": "VAT",
        "label": "Thuế VAT (%)",
        "type": "number"
      },
      {
        "name": "qtyPay",
        "csName": "QtyPay",
        "label": "SL thanh toán dự kiến",
        "type": "number",
        "readOnly": true
      }
    ],
    "actions": []
  }
];
