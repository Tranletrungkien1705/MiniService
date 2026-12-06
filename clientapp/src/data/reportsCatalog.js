// Danh mục 52 Báo cáo Dịch vụ (SerRpt*) chuẩn hóa cho Hyundai Service Workshop Pro
export const REPORTS_CATALOG = [
  {
    "id": "report-kpi",
    "code": "ReportKPI",
    "title": "Báo Cáo KPI Xưởng Dịch Vụ",
    "wave": "W1",
    "path": "/report-kpi/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/report-kpi/search-dl"
      },
      {
        "label": "search-hq",
        "path": "/report-kpi/search-hq"
      }
    ],
    "exportPath": "/report-kpi/export-year-hq",
    "filters": [
      {
        "name": "dateReport",
        "label": "dateReport",
        "type": "month"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "report-ro-by-date",
    "code": "ReportROByDate",
    "title": "Thống Kê Lệnh Sửa Chữa Theo Ngày",
    "wave": "W1",
    "path": "/report-ro-by-date/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/report-ro-by-date/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/report-ro-by-date/export-search-dl"
      }
    ],
    "exportPath": "/report-ro-by-date/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
        "name": "isChoSua",
        "label": "isChoSua",
        "type": "text"
      },
      {
        "name": "isDangSua",
        "label": "isDangSua",
        "type": "text"
      },
      {
        "name": "isSuaXong",
        "label": "isSuaXong",
        "type": "text"
      },
      {
        "name": "isEnd",
        "label": "isEnd",
        "type": "text"
      },
      {
        "name": "isThanhToanXong",
        "label": "isThanhToanXong",
        "type": "text"
      },
      {
        "name": "isDaGiaoXe",
        "label": "isDaGiaoXe",
        "type": "text"
      },
      {
        "name": "isKhongDung",
        "label": "isKhongDung",
        "type": "text"
      }
    ]
  },
  {
    "id": "rpt-ability-supply-parts",
    "code": "RptAbilitySupplyParts",
    "title": "Khả Năng Đáp Ứng Phụ Tùng",
    "wave": "W1",
    "path": "/rpt-ability-supply-parts/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/rpt-ability-supply-parts/search-dl"
      },
      {
        "label": "search-hq",
        "path": "/rpt-ability-supply-parts/search-hq"
      }
    ],
    "exportPath": "/rpt-ability-supply-parts/export-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "periodMonth",
        "label": "periodMonth",
        "type": "month"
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
        "name": "respondType",
        "label": "respondType",
        "type": "text"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "rpt-correct-repair-rate",
    "code": "RptCorrectRepairRate",
    "title": "Tỉ Lệ Sửa Chữa Đúng Lần Đầu",
    "wave": "W1",
    "path": "/rpt-correct-repair-rate/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/rpt-correct-repair-rate/search-dl"
      },
      {
        "label": "search-hq",
        "path": "/rpt-correct-repair-rate/search-hq"
      }
    ],
    "exportPath": "/rpt-correct-repair-rate/export-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
    ]
  },
  {
    "id": "rpt-chart-bao-hanh-area",
    "code": "RptChartBaoHanhByArea",
    "title": "Thống Kê Bảo Hành Theo Khu Vực",
    "wave": "W1",
    "path": "/rpt-chart-bao-hanh-area/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-chart-bao-hanh-area/search-hq"
      }
    ],
    "exportPath": "/rpt-chart-bao-hanh-area/export-hq",
    "filters": [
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
    ]
  },
  {
    "id": "rpt-chart-bao-hanh-dealer",
    "code": "RptChartBaoHanhByDealer",
    "title": "Thống Kê Bảo Hành Theo Đại Lý",
    "wave": "W1",
    "path": "/rpt-chart-bao-hanh-dealer/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-chart-bao-hanh-dealer/search-hq"
      }
    ],
    "exportPath": "/rpt-chart-bao-hanh-dealer/export-hq",
    "filters": [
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
    ]
  },
  {
    "id": "rpt-chart-bao-hanh-model",
    "code": "RptChartBaoHanhByModelB",
    "title": "Thống Kê Bảo Hành Theo Model (Chart)",
    "wave": "W1",
    "path": "/rpt-chart-bao-hanh-model/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-chart-bao-hanh-model/search-hq"
      }
    ],
    "exportPath": "/rpt-chart-bao-hanh-model/export-hq",
    "filters": [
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
    ]
  },
  {
    "id": "rpt-chart-bao-hanh-month",
    "code": "RptChartBaoHanhByMonth",
    "title": "Thống Kê Bảo Hành Theo Tháng",
    "wave": "W1",
    "path": "/rpt-chart-bao-hanh-month/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-chart-bao-hanh-month/search-hq"
      }
    ],
    "exportPath": "/rpt-chart-bao-hanh-month/export-hq",
    "filters": [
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
    ]
  },
  {
    "id": "rpt-chi-tieu-dai-ly",
    "code": "RptChiTieuDaiLy",
    "title": "Báo Cáo Chỉ Tiêu Đại Lý",
    "wave": "W1",
    "path": "/rpt-chi-tieu-dai-ly/search-by-month-hq",
    "searchModes": [
      {
        "label": "search-by-month-hq",
        "path": "/rpt-chi-tieu-dai-ly/search-by-month-hq"
      },
      {
        "label": "search-by-quarter-hq",
        "path": "/rpt-chi-tieu-dai-ly/search-by-quarter-hq"
      },
      {
        "label": "search-by-year-hq",
        "path": "/rpt-chi-tieu-dai-ly/search-by-year-hq"
      }
    ],
    "exportPath": null,
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "reportType",
        "label": "reportType",
        "type": "text"
      },
      {
        "name": "targetTypeCode",
        "label": "targetTypeCode",
        "type": "text"
      },
      {
        "name": "fromMonth",
        "label": "fromMonth",
        "type": "month"
      },
      {
        "name": "toMonth",
        "label": "toMonth",
        "type": "month"
      }
    ]
  },
  {
    "id": "rpt-dealer-net-price-part",
    "code": "RptDealerNetPricePart",
    "title": "Bảng Giá Net Đại Lý Phụ Tùng TST",
    "wave": "W1",
    "path": "/rpt-dealer-net-price-part/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-dealer-net-price-part/search-hq"
      }
    ],
    "exportPath": null,
    "filters": [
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
    ]
  },
  {
    "id": "rpt-parts-order-detail",
    "code": "RptPartsOrderDetail",
    "title": "Báo Cáo Chi Tiết Đơn Đặt Hàng Phụ Tùng (POD)",
    "wave": "W1",
    "path": "/rpt-parts-order-detail/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-parts-order-detail/search-hq"
      },
      {
        "label": "export-search-hq",
        "path": "/rpt-parts-order-detail/export-search-hq"
      }
    ],
    "exportPath": "/rpt-parts-order-detail/export-search-hq",
    "filters": [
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
    ]
  },
  {
    "id": "rpt-dms-claim",
    "code": "RptDMSClaim",
    "title": "Báo Cáo Tỉ Lệ Khiếu Nại DMS Claim",
    "wave": "W1",
    "path": "/rpt-dms-claim/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-dms-claim/search-hq"
      },
      {
        "label": "export-search-hq",
        "path": "/rpt-dms-claim/export-search-hq"
      }
    ],
    "exportPath": "/rpt-dms-claim/export-search-hq",
    "filters": [
      {
        "name": "tDate_From",
        "label": "tDate_From",
        "type": "date"
      },
      {
        "name": "tDate_To",
        "label": "tDate_To",
        "type": "date"
      },
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "rpt-thong-ke-bao-hanh-theo-model",
    "code": "RptThongKeBaoHanhTheoModel",
    "title": "Thống Kê Bảo Hành Theo Model (Tổng Hợp & Chi Tiết)",
    "wave": "W1",
    "path": "/rpt-thong-ke-bao-hanh-theo-model/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-thong-ke-bao-hanh-theo-model/search-hq"
      },
      {
        "label": "export-search-hq",
        "path": "/rpt-thong-ke-bao-hanh-theo-model/export-search-hq"
      },
      {
        "label": "export-detail-search-hq",
        "path": "/rpt-thong-ke-bao-hanh-theo-model/export-detail-search-hq"
      }
    ],
    "exportPath": "/rpt-thong-ke-bao-hanh-theo-model/export-search-hq",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "modelCode",
        "label": "modelCode",
        "type": "text"
      },
      {
        "name": "deliveryDateFrom",
        "label": "deliveryDateFrom",
        "type": "date"
      },
      {
        "name": "deliveryDateTo",
        "label": "deliveryDateTo",
        "type": "date"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "rpt-dms-ser-warranty-main-part",
    "code": "RptDMSSerWarrantyMainPart",
    "title": "Thống Kê Bảo Hành Theo Phụ Tùng",
    "wave": "W2",
    "path": "/rpt-dms-ser-warranty-main-part/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-dms-ser-warranty-main-part/search-hq"
      },
      {
        "label": "export-search-hq",
        "path": "/rpt-dms-ser-warranty-main-part/export-search-hq"
      }
    ],
    "exportPath": "/rpt-dms-ser-warranty-main-part/export-search-hq",
    "filters": [
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      },
      {
        "name": "reportDateFrom",
        "label": "reportDateFrom",
        "type": "date"
      },
      {
        "name": "reportDateTo",
        "label": "reportDateTo",
        "type": "date"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "rpt-dms-ser-xe-con-han-bao-hanh",
    "code": "RptDMSSerXeConHanBaoHanh",
    "title": "Thống Kê Xe Còn Hạn Bảo Hành",
    "wave": "W2",
    "path": "/rpt-dms-ser-xe-con-han-bao-hanh/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-dms-ser-xe-con-han-bao-hanh/search-hq"
      },
      {
        "label": "export-search-hq",
        "path": "/rpt-dms-ser-xe-con-han-bao-hanh/export-search-hq"
      }
    ],
    "exportPath": "/rpt-dms-ser-xe-con-han-bao-hanh/export-search-hq",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "orginal",
        "label": "orginal",
        "type": "text"
      },
      {
        "name": "modelCode",
        "label": "modelCode",
        "type": "text"
      },
      {
        "name": "vin",
        "label": "vin",
        "type": "text"
      },
      {
        "name": "warrantyDateStartFrom",
        "label": "warrantyDateStartFrom",
        "type": "date"
      },
      {
        "name": "warrantyDateStartTo",
        "label": "warrantyDateStartTo",
        "type": "date"
      },
      {
        "name": "warrantyDateEndFrom",
        "label": "warrantyDateEndFrom",
        "type": "date"
      },
      {
        "name": "warrantyDateEndTo",
        "label": "warrantyDateEndTo",
        "type": "date"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "rpt-dms-ser-xe-luu-kho",
    "code": "RptDMSSerXeLuuKho",
    "title": "Báo Cáo Xe Lưu Kho ĐL-NPP",
    "wave": "W2",
    "path": "/rpt-dms-ser-xe-luu-kho/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-dms-ser-xe-luu-kho/search-hq"
      },
      {
        "label": "export-search-hq",
        "path": "/rpt-dms-ser-xe-luu-kho/export-search-hq"
      }
    ],
    "exportPath": "/rpt-dms-ser-xe-luu-kho/export-search-hq",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "orginal",
        "label": "orginal",
        "type": "text"
      },
      {
        "name": "modelCode",
        "label": "modelCode",
        "type": "text"
      },
      {
        "name": "vin",
        "label": "vin",
        "type": "text"
      },
      {
        "name": "storeDateFrom",
        "label": "storeDateFrom",
        "type": "date"
      },
      {
        "name": "storeDateTo",
        "label": "storeDateTo",
        "type": "date"
      },
      {
        "name": "deliveryDateFrom",
        "label": "deliveryDateFrom",
        "type": "date"
      },
      {
        "name": "deliveryDateTo",
        "label": "deliveryDateTo",
        "type": "date"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "rpt-inventory-balance-group-by-part",
    "code": "RptInventoryBalanceGroupByPart",
    "title": "Tra Cứu Tồn Kho Phụ Tùng Theo Mã",
    "wave": "W2",
    "path": "/rpt-inventory-balance-group-by-part/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/rpt-inventory-balance-group-by-part/search-dl"
      },
      {
        "label": "search-hq",
        "path": "/rpt-inventory-balance-group-by-part/search-hq"
      }
    ],
    "exportPath": "/rpt-inventory-balance-group-by-part/export-excel-hq",
    "filters": [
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
    ]
  },
  {
    "id": "rpt-inventory-balance-station-inv-qty-min",
    "code": "RptInventoryBalanceStationInvQtyMin",
    "title": "Báo Cáo Pivot Chạm Tồn Tối Thiểu",
    "wave": "W2",
    "path": "/rpt-inventory-balance-station-inv-qty-min/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-inventory-balance-station-inv-qty-min/search-hq"
      }
    ],
    "exportPath": "/rpt-inventory-balance-station-inv-qty-min/export-hq",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "bomCode",
        "label": "bomCode",
        "type": "text"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "rpt-ser-cam-marketing-htc-summary",
    "code": "RptSerCamMarketingHTCSummary",
    "title": "Báo Cáo Chiến Dịch HTC",
    "wave": "W2",
    "path": "/rpt-ser-cam-marketing-htc-summary/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-ser-cam-marketing-htc-summary/search-hq"
      },
      {
        "label": "export-search-hq",
        "path": "/rpt-ser-cam-marketing-htc-summary/export-search-hq"
      }
    ],
    "exportPath": "/rpt-ser-cam-marketing-htc-summary/export-search-hq",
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
        "name": "camMarketingNo",
        "label": "camMarketingNo",
        "type": "text"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "rpt-ser-ro-detail",
    "code": "RptSerRODetail",
    "title": "Báo Cáo Chi Tiết RO",
    "wave": "W2",
    "path": "/rpt-ser-ro-detail/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/rpt-ser-ro-detail/search-dl"
      },
      {
        "label": "search-hq",
        "path": "/rpt-ser-ro-detail/search-hq"
      }
    ],
    "exportPath": "/rpt-ser-ro-detail/export-excel-dl",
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
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "rpt-slow-rotation-parts",
    "code": "RptSlowRotationParts",
    "title": "Báo Cáo Phụ Tùng Chậm Luân Chuyển",
    "wave": "W2",
    "path": "/rpt-slow-rotation-parts/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/rpt-slow-rotation-parts/search-hq"
      },
      {
        "label": "search-dl",
        "path": "/rpt-slow-rotation-parts/search-dl"
      },
      {
        "label": "export-search-hq",
        "path": "/rpt-slow-rotation-parts/export-search-hq"
      },
      {
        "label": "export-search-dl",
        "path": "/rpt-slow-rotation-parts/export-search-dl"
      }
    ],
    "exportPath": "/rpt-slow-rotation-parts/export-search-hq",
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
        "name": "rotationTimeValueFrom",
        "label": "rotationTimeValueFrom",
        "type": "text"
      },
      {
        "name": "rotationTimeValueTo",
        "label": "rotationTimeValueTo",
        "type": "text"
      },
      {
        "name": "tradingDateFrom",
        "label": "tradingDateFrom",
        "type": "date"
      },
      {
        "name": "tradingDateTo",
        "label": "tradingDateTo",
        "type": "date"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "rpt-vehicle-service-frequency",
    "code": "RptVehicleServiceFrequency",
    "title": "Báo Cáo Tần Suất Xe Làm Dịch Vụ",
    "wave": "W2",
    "path": "/rpt-vehicle-service-frequency/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/rpt-vehicle-service-frequency/search-dl"
      },
      {
        "label": "search-hq",
        "path": "/rpt-vehicle-service-frequency/search-hq"
      }
    ],
    "exportPath": "/rpt-vehicle-service-frequency/export-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
    ]
  },
  {
    "id": "ser-inv-report-cus-debit-rpt",
    "code": "SerInvReportCusDebitRpt",
    "title": "Báo Cáo Công Nợ Khách Hàng",
    "wave": "W2",
    "path": "/ser-inv-report-cus-debit-rpt/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-inv-report-cus-debit-rpt/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-inv-report-cus-debit-rpt/export-search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-cus-debit-rpt/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
    ]
  },
  {
    "id": "ser-campaign-dealer-rpt",
    "code": "SerCampaignDealerRpt",
    "title": "Báo Cáo Tổng Hợp Chiến Dịch Khuyến Mại",
    "wave": "W2",
    "path": "/ser-campaign-dealer-rpt/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/ser-campaign-dealer-rpt/search-hq"
      },
      {
        "label": "search-dl",
        "path": "/ser-campaign-dealer-rpt/search-dl"
      }
    ],
    "exportPath": "/ser-campaign-dealer-rpt/export-hq",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "camID",
        "label": "camID",
        "type": "text"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-count-customer",
    "code": "SerCountCustomer",
    "title": "Thống Kê Dịch Vụ Khách Hàng",
    "wave": "W2",
    "path": "/ser-count-customer/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-count-customer/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-count-customer/export-search-dl"
      }
    ],
    "exportPath": "/ser-count-customer/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
      },
      {
        "name": "tradeMarkCode",
        "label": "tradeMarkCode",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-count-customer-only-htc",
    "code": "SerCountCustomerOnlyHTC",
    "title": "Thống Kê Dịch Vụ Bảo Dưỡng / Sửa Chữa (Only HTC)",
    "wave": "W2",
    "path": "/ser-count-customer-only-htc/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/ser-count-customer-only-htc/search-hq"
      },
      {
        "label": "export-search-hq",
        "path": "/ser-count-customer-only-htc/export-search-hq"
      }
    ],
    "exportPath": "/ser-count-customer-only-htc/export-search-hq",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
        "name": "vin",
        "label": "vin",
        "type": "text"
      },
      {
        "name": "plateNo",
        "label": "plateNo",
        "type": "text"
      },
      {
        "name": "model",
        "label": "model",
        "type": "text"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-count-customer-to-htc",
    "code": "SerCountCustomerToHTC",
    "title": "Thống Kê Dịch Vụ Khách Hàng (Gửi HTC)",
    "wave": "W2",
    "path": "/ser-count-customer-to-htc/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-count-customer-to-htc/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-count-customer-to-htc/export-search-dl"
      }
    ],
    "exportPath": "/ser-count-customer-to-htc/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
      },
      {
        "name": "tradeMarkCode",
        "label": "tradeMarkCode",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-customer-care-rpt",
    "code": "SerCustomerCareRpt",
    "title": "Báo Cáo Chăm Sóc Khách Hàng",
    "wave": "W2",
    "path": "/ser-customer-care-rpt/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-customer-care-rpt/search-dl"
      }
    ],
    "exportPath": null,
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
    ]
  },
  {
    "id": "ser-inventory-report-in-out-balance",
    "code": "SerInventoryReportInOutBalance",
    "title": "Tổng Hợp Nhập - Xuất - Tồn",
    "wave": "W3",
    "path": "/ser-inventory-report-in-out-balance/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/ser-inventory-report-in-out-balance/search-hq"
      },
      {
        "label": "search-dl",
        "path": "/ser-inventory-report-in-out-balance/search-dl"
      },
      {
        "label": "export-search-hq",
        "path": "/ser-inventory-report-in-out-balance/export-search-hq"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-inventory-report-in-out-balance/export-search-dl"
      }
    ],
    "exportPath": "/ser-inventory-report-in-out-balance/export-search-hq",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
    ]
  },
  {
    "id": "ser-inv-report-balance-rpt",
    "code": "SerInvReportBalanceRpt",
    "title": "Báo Cáo Hàng Tồn Kho",
    "wave": "W3",
    "path": "/ser-inv-report-balance-rpt/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/ser-inv-report-balance-rpt/search-hq"
      },
      {
        "label": "search-dl",
        "path": "/ser-inv-report-balance-rpt/search-dl"
      },
      {
        "label": "export-search-hq",
        "path": "/ser-inv-report-balance-rpt/export-search-hq"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-inv-report-balance-rpt/export-search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-balance-rpt/export-search-hq",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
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
      },
      {
        "name": "typeReport",
        "label": "typeReport",
        "type": "text"
      },
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-inv-report-card-stock-rpt",
    "code": "SerInvReportCardStockRpt",
    "title": "Thẻ Kho Phụ Tùng",
    "wave": "W3",
    "path": "/ser-inv-report-card-stock-rpt/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-inv-report-card-stock-rpt/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-inv-report-card-stock-rpt/export-search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-card-stock-rpt/export-search-dl",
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
    ]
  },
  {
    "id": "ser-inv-report-insurance-debit-rpt",
    "code": "SerInvReportInsuranceDebitRpt",
    "title": "Công Nợ Bảo Hiểm",
    "wave": "W3",
    "path": "/ser-inv-report-insurance-debit-rpt/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-inv-report-insurance-debit-rpt/search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-insurance-debit-rpt/export-excel-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
    ]
  },
  {
    "id": "ser-inv-report-part",
    "code": "SerInvReportPart",
    "title": "Đặt Hàng Tồn Kho Tối Ưu",
    "wave": "W3",
    "path": "/ser-inv-report-part/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-inv-report-part/search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-part/export-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "chukiDH",
        "label": "chukiDH",
        "type": "number"
      },
      {
        "name": "thoigianDP",
        "label": "thoigianDP",
        "type": "number"
      },
      {
        "name": "tgveA",
        "label": "tgveA",
        "type": "number"
      },
      {
        "name": "tgveB",
        "label": "tgveB",
        "type": "number"
      },
      {
        "name": "tgveC",
        "label": "tgveC",
        "type": "number"
      },
      {
        "name": "tgveD",
        "label": "tgveD",
        "type": "number"
      }
    ]
  },
  {
    "id": "ser-inv-report-part-min-quantity",
    "code": "SerInvReportPartMinQuantity",
    "title": "Phụ Tùng Dưới Mức Tồn Tối Thiểu",
    "wave": "W3",
    "path": "/ser-inv-report-part-min-quantity/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-inv-report-part-min-quantity/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-inv-report-part-min-quantity/export-search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-part-min-quantity/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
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
    ]
  },
  {
    "id": "ser-inv-report-part-top-profit",
    "code": "SerInvReportPartTopProfit",
    "title": "Top Phụ Tùng Lợi Nhuận Cao Nhất",
    "wave": "W3",
    "path": "/ser-inv-report-part-top-profit/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-inv-report-part-top-profit/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-inv-report-part-top-profit/export-search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-part-top-profit/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
      },
      {
        "name": "top",
        "label": "top",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-inv-report-part-top-revenue",
    "code": "SerInvReportPartTopRevenue",
    "title": "Top Phụ Tùng Doanh Thu Cao Nhất",
    "wave": "W3",
    "path": "/ser-inv-report-part-top-revenue/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-inv-report-part-top-revenue/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-inv-report-part-top-revenue/export-search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-part-top-revenue/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
      },
      {
        "name": "top",
        "label": "top",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-inv-report-part-top-rotate",
    "code": "SerInvReportPartTopRotate",
    "title": "Top Phụ Tùng Luân Chuyển Nhanh",
    "wave": "W3",
    "path": "/ser-inv-report-part-top-rotate/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-inv-report-part-top-rotate/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-inv-report-part-top-rotate/export-search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-part-top-rotate/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
      },
      {
        "name": "top",
        "label": "top",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-inv-report-part-top-variation-price",
    "code": "SerInvReportPartTopVariationPrice",
    "title": "Top Phụ Tùng Biến Động Giá",
    "wave": "W3",
    "path": "/ser-inv-report-part-top-variation-price/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-inv-report-part-top-variation-price/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-inv-report-part-top-variation-price/export-search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-part-top-variation-price/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
        "name": "top",
        "label": "top",
        "type": "text"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-inv-report-revenue-rpt",
    "code": "SerInvReportRevenueRpt",
    "title": "Báo Cáo Doanh Thu Dịch Vụ",
    "wave": "W3",
    "path": "/ser-inv-report-revenue-rpt/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-inv-report-revenue-rpt/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-inv-report-revenue-rpt/export-search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-revenue-rpt/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
        "name": "userCode",
        "label": "userCode",
        "type": "text"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-inv-report-total-stock-in-detail-rpt",
    "code": "SerInvReportTotalStockInDetailRpt",
    "title": "Tổng Hợp Nhập Kho Chi Tiết",
    "wave": "W3",
    "path": "/ser-inv-report-total-stock-in-detail-rpt/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/ser-inv-report-total-stock-in-detail-rpt/search-hq"
      },
      {
        "label": "search-dl",
        "path": "/ser-inv-report-total-stock-in-detail-rpt/search-dl"
      },
      {
        "label": "export-search-hq",
        "path": "/ser-inv-report-total-stock-in-detail-rpt/export-search-hq"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-inv-report-total-stock-in-detail-rpt/export-search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-total-stock-in-detail-rpt/export-search-hq",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
    ]
  },
  {
    "id": "ser-inv-report-total-stock-in-rpt",
    "code": "SerInvReportTotalStockInRpt",
    "title": "Tổng Hợp Nhập Kho",
    "wave": "W3",
    "path": "/ser-inv-report-total-stock-in-rpt/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-inv-report-total-stock-in-rpt/search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-total-stock-in-rpt/export-excel-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
    ]
  },
  {
    "id": "ser-inv-report-total-stock-out-detail-rpt",
    "code": "SerInvReportTotalStockOutDetailRpt",
    "title": "Tổng Hợp Xuất Kho Chi Tiết",
    "wave": "W3",
    "path": "/ser-inv-report-total-stock-out-detail-rpt/search-hq",
    "searchModes": [
      {
        "label": "search-hq",
        "path": "/ser-inv-report-total-stock-out-detail-rpt/search-hq"
      },
      {
        "label": "search-dl",
        "path": "/ser-inv-report-total-stock-out-detail-rpt/search-dl"
      },
      {
        "label": "export-search-hq",
        "path": "/ser-inv-report-total-stock-out-detail-rpt/export-search-hq"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-inv-report-total-stock-out-detail-rpt/export-search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-total-stock-out-detail-rpt/export-search-hq",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
    ]
  },
  {
    "id": "ser-inv-report-total-stock-out-rpt",
    "code": "SerInvReportTotalStockOutRpt",
    "title": "Tổng Hợp Xuất Kho",
    "wave": "W3",
    "path": "/ser-inv-report-total-stock-out-rpt/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-inv-report-total-stock-out-rpt/search-dl"
      }
    ],
    "exportPath": "/ser-inv-report-total-stock-out-rpt/export-excel-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
    ]
  },
  {
    "id": "ser-report-customer-not-back",
    "code": "SerReportCustomerNotBack",
    "title": "Khách Hàng Không Quay Lại",
    "wave": "W4",
    "path": "/ser-report-customer-not-back/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-report-customer-not-back/search-dl"
      },
      {
        "label": "search-hq",
        "path": "/ser-report-customer-not-back/search-hq"
      }
    ],
    "exportPath": "/ser-report-customer-not-back/export-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "dateCount",
        "label": "dateCount",
        "type": "text"
      },
      {
        "name": "flagDataWH",
        "label": "flagDataWH",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-report-history-cost",
    "code": "SerReportHistoryCost",
    "title": "Theo Dõi Lịch Sử Giá Nhập",
    "wave": "W4",
    "path": "/ser-report-history-cost/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-report-history-cost/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-report-history-cost/export-search-dl"
      }
    ],
    "exportPath": "/ser-report-history-cost/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
      },
      {
        "name": "partCode",
        "label": "partCode",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-report-receivable-debit-rpt",
    "code": "SerReportReceivableDebitRpt",
    "title": "Báo Cáo Công Nợ Phải Thu",
    "wave": "W4",
    "path": "/ser-report-receivable-debit-rpt/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-report-receivable-debit-rpt/search-dl"
      }
    ],
    "exportPath": "/ser-report-receivable-debit-rpt/export-excel-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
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
    ]
  },
  {
    "id": "ser-report-ro-variance-cost",
    "code": "SerReportRoVarianceCost",
    "title": "Báo Giá Chênh Lệch Chuẩn",
    "wave": "W4",
    "path": "/ser-report-ro-variance-cost/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-report-ro-variance-cost/search-dl"
      },
      {
        "label": "search-hq",
        "path": "/ser-report-ro-variance-cost/search-hq"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-report-ro-variance-cost/export-search-dl"
      },
      {
        "label": "export-search-hq",
        "path": "/ser-report-ro-variance-cost/export-search-hq"
      }
    ],
    "exportPath": "/ser-report-ro-variance-cost/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
        "name": "flagStockOut",
        "label": "flagStockOut",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-ro-report-result-revenue",
    "code": "SerROReportResultRevenue",
    "title": "Báo Cáo Kết Quả Kinh Doanh",
    "wave": "W4",
    "path": "/ser-ro-report-result-revenue/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-ro-report-result-revenue/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-ro-report-result-revenue/export-search-dl"
      }
    ],
    "exportPath": "/ser-ro-report-result-revenue/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
        "type": "text"
      },
      {
        "name": "fromDatePaid",
        "label": "fromDatePaid",
        "type": "date"
      },
      {
        "name": "toDatePaid",
        "label": "toDatePaid",
        "type": "date"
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
    ]
  },
  {
    "id": "ser-ro-statistic-service-by-group",
    "code": "SerROStatisticServiceByGroup",
    "title": "Thống Kê Công Việc Theo Tổ",
    "wave": "W4",
    "path": "/ser-ro-statistic-service-by-group/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-ro-statistic-service-by-group/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-ro-statistic-service-by-group/export-search-dl"
      }
    ],
    "exportPath": "/ser-ro-statistic-service-by-group/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
        "name": "isChoSua",
        "label": "isChoSua",
        "type": "text"
      },
      {
        "name": "isDangSua",
        "label": "isDangSua",
        "type": "text"
      },
      {
        "name": "isSuaXong",
        "label": "isSuaXong",
        "type": "text"
      },
      {
        "name": "isEnd",
        "label": "isEnd",
        "type": "text"
      },
      {
        "name": "isThanhToanXong",
        "label": "isThanhToanXong",
        "type": "text"
      },
      {
        "name": "isDaGiaoXe",
        "label": "isDaGiaoXe",
        "type": "text"
      },
      {
        "name": "isKhongDung",
        "label": "isKhongDung",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-ro-statistic-service",
    "code": "SerROStatisticService",
    "title": "Thống Kê Công Việc",
    "wave": "W4",
    "path": "/ser-ro-statistic-service/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-ro-statistic-service/search-dl"
      },
      {
        "label": "export-search-dl",
        "path": "/ser-ro-statistic-service/export-search-dl"
      }
    ],
    "exportPath": "/ser-ro-statistic-service/export-search-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
        "name": "isChoSua",
        "label": "isChoSua",
        "type": "text"
      },
      {
        "name": "isDangSua",
        "label": "isDangSua",
        "type": "text"
      },
      {
        "name": "isSuaXong",
        "label": "isSuaXong",
        "type": "text"
      },
      {
        "name": "isEnd",
        "label": "isEnd",
        "type": "text"
      },
      {
        "name": "isThanhToanXong",
        "label": "isThanhToanXong",
        "type": "text"
      },
      {
        "name": "isDaGiaoXe",
        "label": "isDaGiaoXe",
        "type": "text"
      },
      {
        "name": "isROReject",
        "label": "isROReject",
        "type": "text"
      }
    ]
  },
  {
    "id": "ser-warranty-accept-rpt",
    "code": "SerWarrantyAcceptRpt",
    "title": "Báo Cáo Chấp Thuận Bảo Hành",
    "wave": "W4",
    "path": "/ser-warranty-accept-rpt/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/ser-warranty-accept-rpt/search-dl"
      },
      {
        "label": "search-hq",
        "path": "/ser-warranty-accept-rpt/search-hq"
      }
    ],
    "exportPath": "/ser-warranty-accept-rpt/export-dl",
    "filters": [
      {
        "name": "dealerCode",
        "label": "dealerCode",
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
    ]
  },
  {
    "id": "total-stock-repair-order",
    "code": "TotalStockRepairOrder",
    "title": "Tổng Hợp Xuất Theo Lệnh",
    "wave": "W4",
    "path": "/total-stock-repair-order/search-dl",
    "searchModes": [
      {
        "label": "search-dl",
        "path": "/total-stock-repair-order/search-dl"
      },
      {
        "label": "search-wh-dl",
        "path": "/total-stock-repair-order/search-wh-dl"
      }
    ],
    "exportPath": null,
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
        "name": "flagFinished",
        "label": "flagFinished",
        "type": "text"
      },
      {
        "name": "flagReject",
        "label": "flagReject",
        "type": "text"
      }
    ]
  }
]
