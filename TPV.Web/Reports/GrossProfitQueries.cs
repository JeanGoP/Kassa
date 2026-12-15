using Microsoft.EntityFrameworkCore;
using TPV.Application.DTOs;
using TPV.Application.Services;
using TPV.Domain.Entities;
using TPV.Infrastructure.Persistence;

namespace TPV.Web.Reports;

internal static class GrossProfitQueries
{
    private static readonly DateTime TaxDetailsCutoff = new(2026, 1, 28);

    public static IQueryable<ServiceOrder> FilteredOrders(ApplicationDbContext db, WorkshopReportScope scope, GrossProfitQuery filters) =>
        scope.Orders(db).Where(order =>
            (!filters.ModelId.HasValue || order.VehicleModelId == filters.ModelId) &&
            (!filters.TechnicianId.HasValue || order.TechnicianId == filters.TechnicianId) &&
            (filters.OrderType == null || (order.OrderType != null && order.OrderType.Trim() == filters.OrderType) ||
                (filters.OrderType == TechnicianPerformanceReport.UnspecifiedOrderType &&
                    (order.OrderType == null || order.OrderType.Trim() == ""))));

    public static async Task<IReadOnlyList<GrossProfitSaleFact>> SalesAsync(ApplicationDbContext db,
        WorkshopReportScope scope, GrossProfitQuery filters, IQueryable<ServiceOrder> filteredOrders, CancellationToken cancellationToken)
    {
        var dateFrom = filters.Start.ToDateTime(TimeOnly.MinValue);
        var dateUntil = filters.End.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var (utcFrom, utcUntil) = TechnicianPerformanceReport.Period(filters.Start, filters.End);
        var adjustmentFrom = utcFrom.UtcDateTime;
        var adjustmentUntil = utcUntil.UtcDateTime;
        var ordersOnly = filters.ModelId.HasValue || filters.TechnicianId.HasValue || filters.OrderType != null;
        var salesInScope = db.Sales.AsNoTracking().Where(sale => sale.IsActive && sale.TenantId == scope.TenantId &&
            sale.Branch.TenantId == scope.TenantId && (!scope.BranchId.HasValue || sale.BranchId == scope.BranchId) &&
            (!sale.ServiceOrderId.HasValue && !ordersOnly || filteredOrders.Any(order =>
                order.Id == sale.ServiceOrderId && order.BranchId == sale.BranchId)));

        var sold = await (from detail in db.SaleDetails.AsNoTracking()
                          join sale in salesInScope on detail.SaleId equals sale.Id
                          where detail.IsActive && sale.Date >= dateFrom && sale.Date < dateUntil &&
                              (!filters.BrandId.HasValue || detail.BrandId == filters.BrandId ||
                                  sale.ServiceOrderId.HasValue && sale.ServiceOrder.BrandId == filters.BrandId)
                          select new GrossProfitSaleFact("Venta", sale.Date, sale.BranchId, sale.Id, sale.InvoiceNumber,
                              sale.ServiceOrderId, sale.ServiceOrderId.HasValue ? sale.ServiceOrder.OrderNumber : null,
                              detail.Product.SKU, detail.AccountingClassification, detail.SubTotal, detail.TaxAmount,
                              detail.UnitCost, detail.TotalCost, true, false, sale.CreatedAt >= TaxDetailsCutoff || detail.TaxAmount != 0,
                              detail.BrandId, sale.ServiceOrderId.HasValue ? sale.ServiceOrder.BrandId : null))
            .ToListAsync(cancellationToken);

        var adjustments = await (from detail in db.SaleAdjustmentDetails.AsNoTracking()
                                 join sale in salesInScope on detail.SaleAdjustment.SaleId equals sale.Id
                                 let adjustment = detail.SaleAdjustment
                                 where detail.IsActive && adjustment.IsActive && adjustment.Status == "APLICADA" &&
                                     adjustment.TenantId == scope.TenantId && adjustment.BranchId == sale.BranchId &&
                                     detail.SaleDetail.SaleId == sale.Id && adjustment.Date >= adjustmentFrom &&
                                     adjustment.Date < adjustmentUntil &&
                                     (adjustment.DocumentType == "DEVOLUCION" || adjustment.DocumentType == "NOTA_CREDITO") &&
                                     (!filters.BrandId.HasValue || detail.BrandId == filters.BrandId ||
                                         sale.ServiceOrderId.HasValue && sale.ServiceOrder.BrandId == filters.BrandId)
                                 select new GrossProfitSaleFact(adjustment.DocumentType == "DEVOLUCION" ? "Devolución" : "Nota crédito",
                                     adjustment.Date, adjustment.BranchId, adjustment.Id, adjustment.DocumentNumber,
                                     sale.ServiceOrderId, sale.ServiceOrderId.HasValue ? sale.ServiceOrder.OrderNumber : null,
                                     detail.Product.SKU, detail.AccountingClassification, detail.SubTotal, detail.TaxAmount,
                                     detail.UnitCost, detail.TotalCost, adjustment.RestocksInventory, true,
                                     sale.CreatedAt >= TaxDetailsCutoff || detail.SaleDetail.TaxAmount != 0,
                                     detail.BrandId, sale.ServiceOrderId.HasValue ? sale.ServiceOrder.BrandId : null))
            .ToListAsync(cancellationToken);

        sold.AddRange(adjustments.Select(line => line with
        {
            Date = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(line.Date, DateTimeKind.Utc), WorkshopOperationalReport.TimeZone)
        }));
        return sold;
    }

    public static async Task<IReadOnlyList<GrossProfitFactoryReview>> FactoryReviewsAsync(ApplicationDbContext db,
        GrossProfitQuery filters, IQueryable<ServiceOrder> filteredOrders, IReadOnlyList<GrossProfitReviewRecognition> recognitions,
        CancellationToken cancellationToken)
    {
        var from = filters.Start.ToDateTime(TimeOnly.MinValue);
        var until = filters.End.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var (utcFrom, utcUntil) = TechnicianPerformanceReport.Period(filters.Start, filters.End);
        var recognizedOrders = recognitions.Where(record => record.RecognizedOn >= filters.Start && record.RecognizedOn <= filters.End)
            .Select(record => record.OrderId).Distinct().ToArray();
        var completed = from work in db.ServiceOrderWorks.AsNoTracking()
                        join order in filteredOrders on work.ServiceOrderId equals order.Id
                        where work.IsActive && work.Payer == "FABRICA" && work.Status == "REALIZADO" &&
                            order.IsActive && order.CancelledAt == null && order.Status != "ANULADA" && order.Status != "CANCELADA" &&
                            (!filters.BrandId.HasValue || order.BrandId == filters.BrandId)
                        let isReview = work.ServiceType == "PREVENTIVO" || work.ServiceType == "REVISION_PLAN" ||
                            order.OrderType == "REVISION_GARANTIA" && work.MaintenanceReviewMileage.HasValue
                        group work by new
                        {
                            order.Id, order.OrderNumber, order.BranchId, order.BrandId, order.VehicleModelId,
                            FuelSystem = order.VehicleModel != null && order.VehicleModel.TenantId == order.TenantId
                                ? order.VehicleModel.FuelSystem : null,
                            ReviewMileage = isReview ? work.MaintenanceReviewMileage : null, IsReview = isReview,
                            order.ExitDateTime, order.IntakeDateTime
                        }
            into reviewed
                        select new { reviewed.Key, CompletedAt = reviewed.Min(work => work.CompletedAt) };

        var entries = await completed.Where(row =>
            row.CompletedAt != null && row.CompletedAt >= utcFrom && row.CompletedAt < utcUntil ||
            row.CompletedAt == null && (row.Key.ExitDateTime ?? row.Key.IntakeDateTime) >= from &&
                (row.Key.ExitDateTime ?? row.Key.IntakeDateTime) < until ||
            recognizedOrders.Contains(row.Key.Id)).ToListAsync(cancellationToken);

        return entries.Select(row =>
        {
            var date = row.CompletedAt.HasValue
                ? TimeZoneInfo.ConvertTime(row.CompletedAt.Value, WorkshopOperationalReport.TimeZone).DateTime
                : row.Key.ExitDateTime ?? row.Key.IntakeDateTime;
            var issue = row.Key.IsReview ? row.CompletedAt == null && row.Key.ExitDateTime == null
                ? "Fecha de realización sin verificar" : null
                : "Mano de obra de fábrica sin revisión o valoración verificable";
            return new GrossProfitFactoryReview(row.Key.Id, row.Key.OrderNumber, row.Key.BranchId!.Value,
                row.Key.BrandId, row.Key.VehicleModelId, row.Key.FuelSystem, row.Key.ReviewMileage, DateOnly.FromDateTime(date), issue);
        }).ToArray();
    }
}
