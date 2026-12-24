using MiniService.Data;
using MiniService.Models;

namespace MiniService.Services;

/// <summary>Bảng chuyển trạng thái lệnh sửa chữa DUY NHẤT. Mọi đường (web, tablet, API, kho) đổi trạng thái qua <see cref="Move"/>.</summary>
public static class RoStatusFlow
{
    public static ROStatus[] Next(ROStatus s) => s switch
    {
        ROStatus.Created => [ROStatus.Printed, ROStatus.HasRO, ROStatus.Wait4Part, ROStatus.NotResponding, ROStatus.Rejected],
        ROStatus.Printed => [ROStatus.HasRO, ROStatus.Wait4Part, ROStatus.NotResponding, ROStatus.Rejected],
        ROStatus.Wait4Part => [ROStatus.HasPart, ROStatus.HasRO, ROStatus.NotResponding, ROStatus.Rejected],
        ROStatus.HasPart => [ROStatus.HasRO, ROStatus.Wait4Part, ROStatus.NotResponding, ROStatus.Rejected],
        ROStatus.NotResponding => [ROStatus.HasRO, ROStatus.Wait4Part, ROStatus.Rejected],
        ROStatus.HasRO => [ROStatus.InGarage, ROStatus.Wait4Part, ROStatus.Rejected],
        ROStatus.InGarage => [ROStatus.Repaired, ROStatus.Wait4Part, ROStatus.Rejected],
        // Lùi về "đang sửa" khi kiểm tra không đạt hoặc phát sinh việc trước khi thu tiền.
        ROStatus.Repaired => [ROStatus.CheckEnd, ROStatus.InGarage],
        ROStatus.CheckEnd => [ROStatus.Paid, ROStatus.InGarage],
        ROStatus.Paid => [ROStatus.Finished],
        _ => []
    };

    public static bool Can(ROStatus from, ROStatus to) => Next(from).Contains(to);

    /// <summary>Đổi trạng thái, đóng mốc thời gian và ghi nhật ký. Chưa lưu: người gọi SaveChanges trong giao dịch của mình.</summary>
    /// <param name="reopen">Chỉ dùng khi Hãng hoàn trả báo cáo bảo hành: lệnh đã giao xe lùi về kiểm tra cuối.</param>
    public static void Move(AppDbContext db, RepairOrder ro, ROStatus to, string? actor, string? note = null, bool reopen = false)
    {
        var from = ro.Status;
        if (!Can(from, to) && !(reopen && from == ROStatus.Finished && to == ROStatus.CheckEnd))
            throw new InvalidOperationException($"Không thể chuyển {SerRoStageCode.ToCode(from)} sang {SerRoStageCode.ToCode(to)}.");

        var now = DateTime.Now;
        ro.Status = to;
        switch (to)
        {
            case ROStatus.HasRO: ro.ROCreateBy = actor; ro.ROCreateDate = now; break;
            case ROStatus.InGarage:
                ro.StartDate ??= now; ro.IntakeAt ??= now;
                ro.FinishedDate = null; ro.CheckEndDate = null;
                break;
            case ROStatus.Repaired: ro.FinishedDate ??= now; ro.FlagPause = "0"; break;
            case ROStatus.CheckEnd: ro.CheckEndDate = now; break;
            case ROStatus.Paid: ro.PaidCreatedDate ??= now; break;
            case ROStatus.Finished: ro.FinishedAt ??= now; break;
        }
        if (!string.IsNullOrWhiteSpace(actor)) { ro.ModifyDate = now; ro.ModifyBy = actor; }
        db.SerROHistories.Add(new SerROHistory
        {
            OrgId = ro.OrgId, DealerCode = ro.DealerCode ?? "", ROID = ro.Id, RONo = ro.Code,
            Status = SerRoStageCode.ToCode(to), HistoryDate = now, CreatedDate = now, CreatedBy = actor,
            Note = string.IsNullOrWhiteSpace(note) ? $"{SerRoStageCode.ToCode(from)} → {SerRoStageCode.ToCode(to)}" : note.Trim()
        });
    }
}
