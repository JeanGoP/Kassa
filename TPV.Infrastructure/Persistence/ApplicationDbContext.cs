using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TPV.Domain.Entities;
using TPV.Infrastructure.Identity;
using TPV.Application.Interfaces;
using TPV.Domain.Common;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace TPV.Infrastructure.Persistence
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        private readonly ICurrentTenantService _currentTenantService;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            ICurrentTenantService currentTenantService)
            : base(options)
        {
            _currentTenantService = currentTenantService;
        }

        public int? CurrentTenantId => _currentTenantService.TenantId;

        public DbSet<Tenant> Tenants { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<Stock> Stocks { get; set; }
        public DbSet<Sale> Sales { get; set; }
        public DbSet<SaleDetail> SaleDetails { get; set; }
        public DbSet<SaleAdjustment> SaleAdjustments { get; set; }
        public DbSet<SaleAdjustmentDetail> SaleAdjustmentDetails { get; set; }
        public DbSet<CashSession> CashSessions { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<Purchase> Purchases { get; set; }
        public DbSet<PurchaseDetail> PurchaseDetails { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<CustomerAdvanceMovement> CustomerAdvanceMovements { get; set; }
        public DbSet<ServiceOrder> ServiceOrders { get; set; }
        public DbSet<ServiceOrderPayerRule> ServiceOrderPayerRules { get; set; }
        public DbSet<ServiceOrderWork> ServiceOrderWorks { get; set; }
        public DbSet<ServiceOrderWorkSession> ServiceOrderWorkSessions { get; set; }
        public DbSet<ServiceOrderPart> ServiceOrderParts { get; set; }
        public DbSet<ServiceOrderStatusHistory> ServiceOrderStatusHistories { get; set; }
        public DbSet<Technician> Technicians { get; set; }
        public DbSet<TechnicianShift> TechnicianShifts { get; set; }
        public DbSet<TechnicianAbsence> TechnicianAbsences { get; set; }
        public DbSet<WorkshopManager> WorkshopManagers { get; set; }
        public DbSet<Warranty> Warranties { get; set; }
        public DbSet<WarrantyReplacementPart> WarrantyReplacementParts { get; set; }
        public DbSet<WarrantyStatusHistory> WarrantyStatusHistories { get; set; }
        public DbSet<WarrantyManufacturerInvoice> WarrantyManufacturerInvoices { get; set; }
        public DbSet<QuotationSearchHistory> QuotationSearchHistories { get; set; }
        public DbSet<Quotation> Quotations { get; set; }
        public DbSet<QuotationDetail> QuotationDetails { get; set; }
        public DbSet<AppointmentSchedule> AppointmentSchedules { get; set; }
        public DbSet<AppointmentAvailabilityRule> AppointmentAvailabilityRules { get; set; }
        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<MotorcycleService> MotorcycleServices { get; set; }
        public DbSet<PreparationOrder> PreparationOrders { get; set; }
        public DbSet<PreparationOrderItem> PreparationOrderItems { get; set; }
        public DbSet<Vehicle> Vehicles { get; set; }
        public DbSet<VehicleOwnerHistory> VehicleOwnerHistories { get; set; }
        public DbSet<Brand> Brands { get; set; }
        public DbSet<VehicleModel> VehicleModels { get; set; }
        public DbSet<UnitOfMeasure> UnitsOfMeasure { get; set; }
        public DbSet<ProductUnitConversion> ProductUnitConversions { get; set; }
        public DbSet<ProductApplicability> ProductApplicabilities { get; set; }
        public DbSet<ProductReferenceRelation> ProductReferenceRelations { get; set; }
        public DbSet<ProductKitComponent> ProductKitComponents { get; set; }
        public DbSet<InventoryLocation> InventoryLocations { get; set; }
        public DbSet<InventoryLocationBalance> InventoryLocationBalances { get; set; }
        public DbSet<InventoryMovement> InventoryMovements { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Apply Global Query Filter for Multi-Tenancy
            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                if (typeof(IMustHaveTenant).IsAssignableFrom(entityType.ClrType))
                {
                    var method = typeof(ApplicationDbContext)
                        .GetMethod(nameof(SetGlobalQueryFilter), BindingFlags.NonPublic | BindingFlags.Instance)
                        ?.MakeGenericMethod(entityType.ClrType);
                    method?.Invoke(this, new object[] { builder });
                }
            }

            // Configuraciones adicionales de Fluent API

            // Purchase configuration
            builder.Entity<Purchase>()
                .Property(p => p.TotalAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Purchase>()
                .Property(p => p.ItemsSubTotal)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Purchase>()
                .Property(p => p.ItemsTaxAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Purchase>()
                .Property(p => p.Freight)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Purchase>()
                .Property(p => p.FreightTaxRate)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Purchase>()
                .Property(p => p.FreightTaxAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Purchase>()
                .Property(p => p.AccountingStatus)
                .HasMaxLength(40);

            builder.Entity<Purchase>()
                .Property(p => p.AccountingReference)
                .HasMaxLength(120);

            builder.Entity<Purchase>()
                .Property(p => p.CreatedByUserId)
                .HasMaxLength(450);

            builder.Entity<Purchase>().Property(p => p.PurchaseOrderNumber).HasMaxLength(80);
            builder.Entity<Purchase>().Property(p => p.SupplierType).HasMaxLength(20);
            builder.Entity<Purchase>().Property(p => p.OfficialBrandName).HasMaxLength(120);

            builder.Entity<Purchase>()
                .HasOne(p => p.InventoryLocation)
                .WithMany()
                .HasForeignKey(p => p.InventoryLocationId)
                .OnDelete(DeleteBehavior.Restrict);
            
            builder.Entity<PurchaseDetail>()
                .Property(pd => pd.UnitCost)
                .HasColumnType("decimal(18,2)");
            
            builder.Entity<PurchaseDetail>()
                .Property(pd => pd.SubTotal)
                .HasColumnType("decimal(18,2)");

            builder.Entity<PurchaseDetail>()
                .Property(pd => pd.TaxRate)
                .HasColumnType("decimal(18,2)");

            builder.Entity<PurchaseDetail>()
                .Property(pd => pd.TaxAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<PurchaseDetail>().Property(pd => pd.BrandName).HasMaxLength(120);

            builder.Entity<Supplier>().Property(s => s.SupplierType).HasMaxLength(20);
            builder.Entity<Supplier>()
                .HasOne(s => s.OfficialBrand)
                .WithMany()
                .HasForeignKey(s => s.OfficialBrandId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<SaleDetail>().Property(d => d.DiscountAmount).HasColumnType("decimal(18,2)");
            builder.Entity<Sale>().Property(s => s.AmountReceived).HasColumnType("decimal(18,2)");
            builder.Entity<Sale>().Property(s => s.CustomerAdvanceApplied).HasColumnType("decimal(18,2)");
            builder.Entity<Sale>().Property(s => s.CustomerAdvanceCreated).HasColumnType("decimal(18,2)");
            builder.Entity<Sale>().Property(s => s.ChangeAmount).HasColumnType("decimal(18,2)");
            builder.Entity<CustomerAdvanceMovement>().Property(m => m.MovementType).HasMaxLength(30);
            builder.Entity<CustomerAdvanceMovement>().Property(m => m.Amount).HasColumnType("decimal(18,2)");
            builder.Entity<CustomerAdvanceMovement>().Property(m => m.PaymentMethod).HasMaxLength(40);
            builder.Entity<CustomerAdvanceMovement>().Property(m => m.Reference).HasMaxLength(120);
            builder.Entity<CustomerAdvanceMovement>().Property(m => m.Notes).HasMaxLength(500);
            builder.Entity<CustomerAdvanceMovement>().Property(m => m.CreatedByUserId).HasMaxLength(450);
            builder.Entity<CustomerAdvanceMovement>().HasIndex(m => new { m.TenantId, m.CustomerId, m.Date });
            builder.Entity<CustomerAdvanceMovement>().HasOne(m => m.Customer).WithMany().HasForeignKey(m => m.CustomerId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<CustomerAdvanceMovement>().HasOne(m => m.Branch).WithMany().HasForeignKey(m => m.BranchId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<CustomerAdvanceMovement>().HasOne(m => m.Sale).WithMany().HasForeignKey(m => m.SaleId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<SaleDetail>().Property(d => d.UnitCost).HasColumnType("decimal(18,4)");
            builder.Entity<SaleDetail>().Property(d => d.TotalCost).HasColumnType("decimal(18,2)");
            builder.Entity<SaleDetail>().Property(d => d.BrandName).HasMaxLength(120);
            builder.Entity<SaleDetail>().Property(d => d.AccountingClassification).HasMaxLength(200);
            builder.Entity<Sale>()
                .HasOne(s => s.Quotation)
                .WithMany(q => q.Sales)
                .HasForeignKey(s => s.QuotationId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<SaleDetail>()
                .HasOne(d => d.QuotationDetail)
                .WithMany(q => q.SaleDetails)
                .HasForeignKey(d => d.QuotationDetailId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<SaleAdjustment>().Property(a => a.DocumentType).HasMaxLength(20);
            builder.Entity<SaleAdjustment>().Property(a => a.DocumentNumber).HasMaxLength(80);
            builder.Entity<SaleAdjustment>().Property(a => a.Reason).HasMaxLength(500);
            builder.Entity<SaleAdjustment>().Property(a => a.Status).HasMaxLength(20);
            builder.Entity<SaleAdjustment>().Property(a => a.CreatedByUserId).HasMaxLength(450);
            builder.Entity<SaleAdjustment>().Property(a => a.TotalAmount).HasColumnType("decimal(18,2)");
            builder.Entity<SaleAdjustment>().HasIndex(a => new { a.TenantId, a.DocumentNumber }).IsUnique();
            builder.Entity<SaleAdjustment>()
                .HasOne(a => a.Sale)
                .WithMany(s => s.Adjustments)
                .HasForeignKey(a => a.SaleId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<SaleAdjustment>()
                .HasOne(a => a.Branch)
                .WithMany()
                .HasForeignKey(a => a.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<SaleAdjustmentDetail>().Property(d => d.Quantity).HasColumnType("decimal(18,4)");
            builder.Entity<SaleAdjustmentDetail>().Property(d => d.QuantityBase).HasColumnType("decimal(18,4)");
            builder.Entity<SaleAdjustmentDetail>().Property(d => d.UnitPrice).HasColumnType("decimal(18,2)");
            builder.Entity<SaleAdjustmentDetail>().Property(d => d.DiscountAmount).HasColumnType("decimal(18,2)");
            builder.Entity<SaleAdjustmentDetail>().Property(d => d.TaxRate).HasColumnType("decimal(18,2)");
            builder.Entity<SaleAdjustmentDetail>().Property(d => d.TaxAmount).HasColumnType("decimal(18,2)");
            builder.Entity<SaleAdjustmentDetail>().Property(d => d.SubTotal).HasColumnType("decimal(18,2)");
            builder.Entity<SaleAdjustmentDetail>().Property(d => d.UnitCost).HasColumnType("decimal(18,4)");
            builder.Entity<SaleAdjustmentDetail>().Property(d => d.TotalCost).HasColumnType("decimal(18,2)");
            builder.Entity<SaleAdjustmentDetail>().Property(d => d.UnitCode).HasMaxLength(20);
            builder.Entity<SaleAdjustmentDetail>().Property(d => d.BrandName).HasMaxLength(120);
            builder.Entity<SaleAdjustmentDetail>().Property(d => d.AccountingClassification).HasMaxLength(200);
            builder.Entity<SaleAdjustmentDetail>()
                .HasOne(d => d.SaleAdjustment)
                .WithMany(a => a.Details)
                .HasForeignKey(d => d.SaleAdjustmentId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<SaleAdjustmentDetail>()
                .HasOne(d => d.SaleDetail)
                .WithMany(d => d.AdjustmentDetails)
                .HasForeignKey(d => d.SaleDetailId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<SaleAdjustmentDetail>()
                .HasOne(d => d.Product)
                .WithMany()
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // Stock: Clave compuesta o única por Producto + Sucursal
            builder.Entity<Stock>()
                .HasIndex(s => new { s.ProductId, s.BranchId })
                .IsUnique();

            builder.Entity<Stock>().Property(s => s.Quantity).HasColumnType("decimal(18,4)");
            builder.Entity<Stock>().Property(s => s.MinStockLevel).HasColumnType("decimal(18,4)");
            builder.Entity<Stock>().Property(s => s.MaxStockLevel).HasColumnType("decimal(18,4)");

            builder.Entity<UnitOfMeasure>().Property(u => u.Code).HasMaxLength(20);
            builder.Entity<UnitOfMeasure>().Property(u => u.Name).HasMaxLength(80);
            builder.Entity<UnitOfMeasure>().Property(u => u.Symbol).HasMaxLength(20);
            builder.Entity<UnitOfMeasure>().HasIndex(u => new { u.TenantId, u.Code }).IsUnique();

            builder.Entity<Product>()
                .HasOne(p => p.BaseUnit)
                .WithMany()
                .HasForeignKey(p => p.BaseUnitId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Product>()
                .HasOne(p => p.PurchaseUnit)
                .WithMany()
                .HasForeignKey(p => p.PurchaseUnitId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Product>()
                .HasOne(p => p.SaleUnit)
                .WithMany()
                .HasForeignKey(p => p.SaleUnitId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Product>().Property(p => p.CatalogStatus).HasMaxLength(20);
            builder.Entity<Product>().Property(p => p.OriginType).HasMaxLength(20);
            builder.Entity<Product>().Property(p => p.Manufacturer).HasMaxLength(160);
            builder.Entity<Product>().Property(p => p.ReferenceType).HasMaxLength(20);
            builder.Entity<Product>().Property(p => p.MinimumOrderQuantity).HasColumnType("decimal(18,4)");
            builder.Entity<Product>().Property(p => p.OrderMultiple).HasColumnType("decimal(18,4)");
            builder.Entity<Product>().Property(p => p.WeightKg).HasColumnType("decimal(18,4)");
            builder.Entity<Product>().Property(p => p.LengthCm).HasColumnType("decimal(18,4)");
            builder.Entity<Product>().Property(p => p.WidthCm).HasColumnType("decimal(18,4)");
            builder.Entity<Product>().Property(p => p.HeightCm).HasColumnType("decimal(18,4)");
            builder.Entity<Product>().Property(p => p.ReorderPoint).HasColumnType("decimal(18,4)");
            builder.Entity<Product>().Property(p => p.MinimumStock).HasColumnType("decimal(18,4)");
            builder.Entity<Product>().Property(p => p.MaximumStock).HasColumnType("decimal(18,4)");

            builder.Entity<ProductApplicability>().Property(a => a.SourceType).HasMaxLength(30);
            builder.Entity<ProductApplicability>()
                .HasIndex(a => new { a.TenantId, a.ProductId, a.VehicleModelId })
                .IsUnique();
            builder.Entity<ProductApplicability>()
                .HasOne(a => a.Product)
                .WithMany(p => p.Applicabilities)
                .HasForeignKey(a => a.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ProductApplicability>()
                .HasOne(a => a.VehicleModel)
                .WithMany()
                .HasForeignKey(a => a.VehicleModelId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ProductReferenceRelation>().Property(r => r.RelationType).HasMaxLength(30);
            builder.Entity<ProductReferenceRelation>().Property(r => r.SourceType).HasMaxLength(30);
            builder.Entity<ProductReferenceRelation>()
                .HasIndex(r => new { r.TenantId, r.ProductId, r.RelatedProductId, r.RelationType })
                .IsUnique();
            builder.Entity<ProductReferenceRelation>()
                .HasOne(r => r.Product)
                .WithMany(p => p.OutgoingReferenceRelations)
                .HasForeignKey(r => r.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ProductReferenceRelation>()
                .HasOne(r => r.RelatedProduct)
                .WithMany(p => p.IncomingReferenceRelations)
                .HasForeignKey(r => r.RelatedProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ProductKitComponent>().Property(c => c.Quantity).HasColumnType("decimal(18,4)");
            builder.Entity<ProductKitComponent>()
                .HasIndex(c => new { c.TenantId, c.KitProductId, c.ComponentProductId })
                .IsUnique();
            builder.Entity<ProductKitComponent>()
                .HasOne(c => c.KitProduct)
                .WithMany(p => p.KitComponents)
                .HasForeignKey(c => c.KitProductId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ProductKitComponent>()
                .HasOne(c => c.ComponentProduct)
                .WithMany(p => p.IncludedInKits)
                .HasForeignKey(c => c.ComponentProductId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<ProductKitComponent>()
                .HasOne(c => c.UnitOfMeasure)
                .WithMany()
                .HasForeignKey(c => c.UnitOfMeasureId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ProductUnitConversion>().Property(c => c.UsageType).HasMaxLength(20);
            builder.Entity<ProductUnitConversion>().Property(c => c.FactorToBase).HasColumnType("decimal(18,6)");
            builder.Entity<ProductUnitConversion>()
                .HasIndex(c => new { c.TenantId, c.ProductId, c.UsageType })
                .IsUnique();
            builder.Entity<ProductUnitConversion>()
                .HasOne(c => c.Product)
                .WithMany(p => p.UnitConversions)
                .HasForeignKey(c => c.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Entity<ProductUnitConversion>()
                .HasOne(c => c.UnitOfMeasure)
                .WithMany(u => u.ProductConversions)
                .HasForeignKey(c => c.UnitOfMeasureId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<InventoryLocation>().Property(l => l.Code).HasMaxLength(40);
            builder.Entity<InventoryLocation>().Property(l => l.Name).HasMaxLength(120);
            builder.Entity<InventoryLocation>().Property(l => l.Description).HasMaxLength(300);
            builder.Entity<InventoryLocation>()
                .HasIndex(l => new { l.TenantId, l.BranchId, l.Code })
                .IsUnique();
            builder.Entity<InventoryLocation>()
                .HasOne(l => l.Branch)
                .WithMany(b => b.InventoryLocations)
                .HasForeignKey(l => l.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<InventoryLocationBalance>().Property(b => b.QuantityBase).HasColumnType("decimal(18,4)");
            builder.Entity<InventoryLocationBalance>()
                .HasIndex(b => new { b.TenantId, b.ProductId, b.InventoryLocationId })
                .IsUnique();
            builder.Entity<InventoryLocationBalance>()
                .HasOne(b => b.Product)
                .WithMany()
                .HasForeignKey(b => b.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
            builder.Entity<InventoryLocationBalance>()
                .HasOne(b => b.InventoryLocation)
                .WithMany(l => l.Balances)
                .HasForeignKey(b => b.InventoryLocationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<InventoryMovement>().Property(m => m.MovementType).HasMaxLength(40);
            builder.Entity<InventoryMovement>().Property(m => m.Quantity).HasColumnType("decimal(18,4)");
            builder.Entity<InventoryMovement>().Property(m => m.UnitCode).HasMaxLength(20);
            builder.Entity<InventoryMovement>().Property(m => m.FactorToBase).HasColumnType("decimal(18,6)");
            builder.Entity<InventoryMovement>().Property(m => m.BaseQuantity).HasColumnType("decimal(18,4)");
            builder.Entity<InventoryMovement>().Property(m => m.DocumentType).HasMaxLength(40);
            builder.Entity<InventoryMovement>().Property(m => m.DocumentNumber).HasMaxLength(80);
            builder.Entity<InventoryMovement>().Property(m => m.Reason).HasMaxLength(500);
            builder.Entity<InventoryMovement>().Property(m => m.UserId).HasMaxLength(450);
            builder.Entity<InventoryMovement>().HasIndex(m => new { m.TenantId, m.OccurredAt });
            builder.Entity<InventoryMovement>().HasOne(m => m.Product).WithMany().HasForeignKey(m => m.ProductId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<InventoryMovement>().HasOne(m => m.Branch).WithMany().HasForeignKey(m => m.BranchId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<InventoryMovement>().HasOne(m => m.InventoryLocation).WithMany().HasForeignKey(m => m.InventoryLocationId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<InventoryMovement>().HasOne(m => m.DestinationBranch).WithMany().HasForeignKey(m => m.DestinationBranchId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<InventoryMovement>().HasOne(m => m.DestinationLocation).WithMany().HasForeignKey(m => m.DestinationLocationId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<InventoryMovement>().HasOne(m => m.UnitOfMeasure).WithMany().HasForeignKey(m => m.UnitOfMeasureId).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<SaleDetail>().Property(d => d.Quantity).HasColumnType("decimal(18,4)");
            builder.Entity<SaleDetail>().Property(d => d.QuantityBase).HasColumnType("decimal(18,4)");
            builder.Entity<SaleDetail>().Property(d => d.UnitCode).HasMaxLength(20);
            builder.Entity<SaleDetail>().HasOne(d => d.UnitOfMeasure).WithMany().HasForeignKey(d => d.UnitOfMeasureId).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PurchaseDetail>().Property(d => d.Quantity).HasColumnType("decimal(18,4)");
            builder.Entity<PurchaseDetail>().Property(d => d.QuantityBase).HasColumnType("decimal(18,4)");
            builder.Entity<PurchaseDetail>().Property(d => d.UnitCode).HasMaxLength(20);
            builder.Entity<PurchaseDetail>().HasOne(d => d.UnitOfMeasure).WithMany().HasForeignKey(d => d.UnitOfMeasureId).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ServiceOrderPart>().Property(d => d.Quantity).HasColumnType("decimal(18,4)");
            builder.Entity<ServiceOrderPart>().Property(d => d.QuantityBase).HasColumnType("decimal(18,4)");
            builder.Entity<ServiceOrderPart>().Property(d => d.UnitCode).HasMaxLength(20);
            builder.Entity<ServiceOrderPart>().HasOne(d => d.UnitOfMeasure).WithMany().HasForeignKey(d => d.UnitOfMeasureId).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<WorkshopManager>()
                .Property(m => m.Name)
                .HasMaxLength(150);

            builder.Entity<WorkshopManager>()
                .Property(m => m.Phone)
                .HasMaxLength(80);

            builder.Entity<WorkshopManager>()
                .Property(m => m.Email)
                .HasMaxLength(200);

            builder.Entity<WorkshopManager>()
                .Property(m => m.Notes)
                .HasMaxLength(500);

            builder.Entity<WorkshopManager>()
                .HasIndex(m => new { m.TenantId, m.Name })
                .IsUnique();

            builder.Entity<Technician>()
                .HasOne(t => t.Branch)
                .WithMany()
                .HasForeignKey(t => t.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<TechnicianShift>(shift =>
            {
                shift.HasOne<Technician>().WithMany().HasForeignKey(s => s.TechnicianId).OnDelete(DeleteBehavior.Restrict);
                shift.HasOne<Branch>().WithMany().HasForeignKey(s => s.BranchId).OnDelete(DeleteBehavior.Restrict);
                shift.HasIndex(s => new { s.TenantId, s.BranchId, s.StartsAt }).HasFilter("[IsActive] = 1");
                shift.HasIndex(s => new { s.TenantId, s.TechnicianId, s.StartsAt }).HasFilter("[IsActive] = 1");
                shift.ToTable(table => table.HasCheckConstraint("CK_TechnicianShifts_PositiveInterval", "[EndsAt] > [StartsAt]"));
            });

            builder.Entity<TechnicianAbsence>(absence =>
            {
                absence.HasOne<Technician>().WithMany().HasForeignKey(a => a.TechnicianId).OnDelete(DeleteBehavior.Restrict);
                absence.HasOne<Branch>().WithMany().HasForeignKey(a => a.BranchId).OnDelete(DeleteBehavior.Restrict);
                absence.HasIndex(a => new { a.TenantId, a.BranchId, a.StartsAt }).HasFilter("[IsActive] = 1");
                absence.Property(a => a.Category).HasMaxLength(20);
                absence.ToTable(table =>
                {
                    table.HasCheckConstraint("CK_TechnicianAbsences_PositiveInterval", "[EndsAt] > [StartsAt]");
                    table.HasCheckConstraint("CK_TechnicianAbsences_Category",
                        "[Category] IN ('VACACIONES', 'INCAPACIDAD', 'CAPACITACION', 'OTRA')");
                });
            });

            builder.Entity<ApplicationUser>()
                .Property(user => user.CreatedAt)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Entity<Branch>()
                .HasOne(b => b.WorkshopManager)
                .WithMany()
                .HasForeignKey(b => b.WorkshopManagerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<QuotationSearchHistory>()
                .Property(h => h.SearchTerm)
                .HasMaxLength(450);

            builder.Entity<QuotationSearchHistory>()
                .Property(h => h.UserId)
                .HasMaxLength(450);

            builder.Entity<QuotationSearchHistory>()
                .HasIndex(h => h.SearchTerm);

            builder.Entity<QuotationSearchHistory>()
                .HasIndex(h => new { h.TenantId, h.SearchedAt });

            builder.Entity<QuotationSearchHistory>()
                .Property(h => h.TotalQuantity)
                .HasColumnType("decimal(18,4)");

            builder.Entity<Quotation>()
                .Property(q => q.QuotationNumber)
                .HasMaxLength(40);

            builder.Entity<Quotation>()
                .Property(q => q.RequestedByName)
                .HasMaxLength(200);

            builder.Entity<Quotation>()
                .Property(q => q.RequestedByPhone)
                .HasMaxLength(80);

            builder.Entity<Quotation>()
                .Property(q => q.RequestedByEmail)
                .HasMaxLength(200);

            builder.Entity<Quotation>()
                .Property(q => q.TotalAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Quotation>()
                .HasIndex(q => new { q.TenantId, q.Date });

            builder.Entity<Quotation>()
                .HasIndex(q => q.QuotationNumber);

            builder.Entity<Quotation>()
                .HasMany(q => q.Details)
                .WithOne(d => d.Quotation)
                .HasForeignKey(d => d.QuotationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Quotation>()
                .HasOne(q => q.Customer)
                .WithMany()
                .HasForeignKey(q => q.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<QuotationDetail>()
                .Property(d => d.ProductName)
                .HasMaxLength(250);

            builder.Entity<QuotationDetail>()
                .Property(d => d.SKU)
                .HasMaxLength(100);

            builder.Entity<QuotationDetail>()
                .Property(d => d.Barcode)
                .HasMaxLength(100);

            builder.Entity<QuotationDetail>()
                .Property(d => d.UnitPrice)
                .HasColumnType("decimal(18,2)");

            builder.Entity<QuotationDetail>()
                .Property(d => d.SubTotal)
                .HasColumnType("decimal(18,2)");

            builder.Entity<QuotationDetail>()
                .Property(d => d.AvailableQuantity)
                .HasColumnType("decimal(18,4)");

            builder.Entity<QuotationDetail>()
                .HasOne(d => d.Product)
                .WithMany()
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<AppointmentSchedule>()
                .Property(s => s.Name)
                .HasMaxLength(150);

            builder.Entity<AppointmentSchedule>()
                .Property(s => s.PublicSlug)
                .HasMaxLength(120);

            builder.Entity<AppointmentSchedule>()
                .Property(s => s.CalendarProvider)
                .HasMaxLength(40);

            builder.Entity<AppointmentSchedule>()
                .Property(s => s.ExternalCalendarId)
                .HasMaxLength(300);

            builder.Entity<AppointmentSchedule>()
                .Property(s => s.TimeZone)
                .HasMaxLength(80);

            builder.Entity<AppointmentSchedule>()
                .HasIndex(s => s.PublicSlug)
                .IsUnique();

            builder.Entity<AppointmentSchedule>()
                .HasIndex(s => new { s.TenantId, s.BranchId });

            builder.Entity<AppointmentSchedule>()
                .HasOne(s => s.Branch)
                .WithMany()
                .HasForeignKey(s => s.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<AppointmentSchedule>()
                .HasMany(s => s.AvailabilityRules)
                .WithOne(r => r.AppointmentSchedule)
                .HasForeignKey(r => r.AppointmentScheduleId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<AppointmentAvailabilityRule>()
                .HasIndex(r => new { r.AppointmentScheduleId, r.DayOfWeek });

            builder.Entity<Appointment>()
                .Property(a => a.CustomerName)
                .HasMaxLength(200);

            builder.Entity<Appointment>()
                .Property(a => a.CustomerPhone)
                .HasMaxLength(80);

            builder.Entity<Appointment>()
                .Property(a => a.CustomerEmail)
                .HasMaxLength(200);

            builder.Entity<Appointment>()
                .Property(a => a.ServiceType)
                .HasMaxLength(160);

            builder.Entity<Appointment>()
                .Property(a => a.VehiclePlate)
                .HasMaxLength(40);

            builder.Entity<Appointment>()
                .Property(a => a.VehicleBrand)
                .HasMaxLength(80);

            builder.Entity<Appointment>()
                .Property(a => a.VehicleModel)
                .HasMaxLength(120);

            builder.Entity<Appointment>()
                .Property(a => a.Notes)
                .HasMaxLength(800);

            builder.Entity<Appointment>()
                .Property(a => a.Status)
                .HasMaxLength(40);

            builder.Entity<Appointment>()
                .Property(a => a.Source)
                .HasMaxLength(40);

            builder.Entity<Appointment>()
                .Property(a => a.ConfirmationCode)
                .HasMaxLength(40);

            builder.Entity<Appointment>()
                .Property(a => a.CreatedByUserId)
                .HasMaxLength(450);

            builder.Entity<Appointment>()
                .HasIndex(a => new { a.AppointmentScheduleId, a.StartAt });

            builder.Entity<Appointment>()
                .HasIndex(a => new { a.TenantId, a.StartAt });

            builder.Entity<Appointment>()
                .HasOne(a => a.AppointmentSchedule)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.AppointmentScheduleId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.Branch)
                .WithMany()
                .HasForeignKey(a => a.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<MotorcycleService>()
                .Property(s => s.Name)
                .HasMaxLength(160);

            builder.Entity<MotorcycleService>()
                .Property(s => s.Description)
                .HasMaxLength(500);

            builder.Entity<MotorcycleService>()
                .Property(s => s.Price)
                .HasColumnType("decimal(18,2)");

            builder.Entity<MotorcycleService>()
                .Property(s => s.TaxRate)
                .HasColumnType("decimal(5,2)");

            builder.Entity<MotorcycleService>()
                .HasIndex(s => new { s.TenantId, s.Name })
                .IsUnique();

            builder.Entity<Brand>()
                .Property(b => b.Code)
                .HasMaxLength(40);

            builder.Entity<Brand>()
                .Property(b => b.Name)
                .HasMaxLength(100);

            builder.Entity<Brand>()
                .HasIndex(b => new { b.TenantId, b.Code })
                .IsUnique();

            builder.Entity<Brand>()
                .HasIndex(b => new { b.TenantId, b.Name })
                .IsUnique();

            builder.Entity<VehicleModel>()
                .Property(m => m.Code)
                .HasMaxLength(60);

            builder.Entity<VehicleModel>()
                .Property(m => m.Name)
                .HasMaxLength(120);
            builder.Entity<VehicleModel>()
                .Property(m => m.DisplacementCc).HasColumnType("decimal(9,2)");
            builder.Entity<VehicleModel>()
                .Property(m => m.FuelSystem).HasMaxLength(20);
            builder.Entity<VehicleModel>()
                .Property(m => m.Alias).HasMaxLength(100);

            builder.Entity<VehicleModel>()
                .HasIndex(m => new { m.TenantId, m.BrandId, m.Code })
                .IsUnique();

            builder.Entity<VehicleModel>()
                .HasIndex(m => new { m.TenantId, m.BrandId, m.Name })
                .IsUnique();

            builder.Entity<VehicleModel>()
                .HasOne(m => m.Brand)
                .WithMany(b => b.VehicleModels)
                .HasForeignKey(m => m.BrandId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Vehicle>()
                .Property(v => v.ChassisNumber)
                .HasMaxLength(17);

            builder.Entity<Vehicle>()
                .Property(v => v.EngineNumber)
                .HasMaxLength(80);

            builder.Entity<Vehicle>()
                .Property(v => v.Plate)
                .HasMaxLength(40);

            builder.Entity<Vehicle>()
                .Property(v => v.Brand)
                .HasMaxLength(80);

            builder.Entity<Vehicle>()
                .Property(v => v.Model)
                .HasMaxLength(120);

            builder.Entity<Vehicle>()
                .Property(v => v.LastKnownMileage)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Vehicle>()
                .HasIndex(v => new { v.TenantId, v.ChassisNumber })
                .IsUnique();

            builder.Entity<Vehicle>()
                .HasIndex(v => new { v.TenantId, v.Plate });

            builder.Entity<Vehicle>()
                .HasOne(v => v.Branch)
                .WithMany()
                .HasForeignKey(v => v.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Vehicle>()
                .HasOne(v => v.CurrentOwner)
                .WithMany()
                .HasForeignKey(v => v.CurrentOwnerId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Vehicle>()
                .HasOne(v => v.BrandCatalog)
                .WithMany()
                .HasForeignKey(v => v.BrandId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Vehicle>()
                .HasOne(v => v.VehicleModel)
                .WithMany()
                .HasForeignKey(v => v.VehicleModelId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<VehicleOwnerHistory>()
                .HasIndex(h => new { h.VehicleId, h.OwnedFrom });

            builder.Entity<VehicleOwnerHistory>()
                .HasOne(h => h.Vehicle)
                .WithMany(v => v.OwnerHistory)
                .HasForeignKey(h => h.VehicleId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<VehicleOwnerHistory>()
                .HasOne(h => h.Customer)
                .WithMany()
                .HasForeignKey(h => h.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PreparationOrder>()
                .Property(o => o.OrderNumber)
                .HasMaxLength(40);

            builder.Entity<PreparationOrder>()
                .Property(o => o.CommercialDocumentReference)
                .HasMaxLength(120);

            builder.Entity<PreparationOrder>()
                .Property(o => o.Status)
                .HasMaxLength(40);

            builder.Entity<PreparationOrder>()
                .Property(o => o.ChassisNumber)
                .HasMaxLength(80);

            builder.Entity<PreparationOrder>()
                .Property(o => o.EngineNumber)
                .HasMaxLength(80);

            builder.Entity<PreparationOrder>()
                .Property(o => o.Plate)
                .HasMaxLength(40);

            builder.Entity<PreparationOrder>()
                .Property(o => o.Brand)
                .HasMaxLength(80);

            builder.Entity<PreparationOrder>()
                .Property(o => o.Model)
                .HasMaxLength(120);

            builder.Entity<PreparationOrder>()
                .Property(o => o.Mileage)
                .HasColumnType("decimal(18,2)");

            builder.Entity<PreparationOrder>()
                .Property(o => o.ExecutedBy)
                .HasMaxLength(160);

            builder.Entity<PreparationOrder>()
                .Property(o => o.RequestedByUserId)
                .HasMaxLength(450);

            builder.Entity<PreparationOrder>()
                .HasIndex(o => o.OrderNumber)
                .IsUnique();

            builder.Entity<PreparationOrder>()
                .HasIndex(o => new { o.TenantId, o.RequestedAt });

            builder.Entity<PreparationOrder>()
                .HasIndex(o => new { o.TenantId, o.ChassisNumber });

            builder.Entity<PreparationOrder>()
                .HasOne(o => o.Branch)
                .WithMany()
                .HasForeignKey(o => o.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PreparationOrder>()
                .HasOne(o => o.Customer)
                .WithMany()
                .HasForeignKey(o => o.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<PreparationOrder>()
                .HasOne(o => o.Vehicle)
                .WithMany(v => v.PreparationOrders)
                .HasForeignKey(o => o.VehicleId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<PreparationOrder>()
                .HasOne(o => o.BrandCatalog)
                .WithMany()
                .HasForeignKey(o => o.BrandId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PreparationOrder>()
                .HasOne(o => o.VehicleModel)
                .WithMany()
                .HasForeignKey(o => o.VehicleModelId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PreparationOrder>()
                .HasMany(o => o.Items)
                .WithOne(i => i.PreparationOrder)
                .HasForeignKey(i => i.PreparationOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<PreparationOrderItem>()
                .Property(i => i.Reference)
                .HasMaxLength(100);

            builder.Entity<PreparationOrderItem>()
                .Property(i => i.Description)
                .HasMaxLength(250);

            builder.Entity<PreparationOrderItem>()
                .Property(i => i.Quantity)
                .HasColumnType("decimal(18,3)");

            builder.Entity<PreparationOrderItem>()
                .Property(i => i.QuantityBase)
                .HasColumnType("decimal(18,4)");

            builder.Entity<PreparationOrderItem>()
                .Property(i => i.Unit)
                .HasMaxLength(40);

            builder.Entity<PreparationOrderItem>()
                .Property(i => i.UnitValue)
                .HasColumnType("decimal(18,2)");

            builder.Entity<PreparationOrderItem>()
                .Property(i => i.TotalValue)
                .HasColumnType("decimal(18,2)");

            builder.Entity<PreparationOrderItem>()
                .HasOne(i => i.Product)
                .WithMany()
                .HasForeignKey(i => i.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<PreparationOrderItem>()
                .HasOne(i => i.UnitOfMeasure)
                .WithMany()
                .HasForeignKey(i => i.UnitOfMeasureId)
                .OnDelete(DeleteBehavior.Restrict);

            // Unique Index for Customer (TenantId + TaxId)
            builder.Entity<Customer>()
                .HasIndex(c => new { c.TenantId, c.TaxId })
                .IsUnique();

            // Unique Index for Supplier (TenantId + TaxId)
            builder.Entity<Supplier>()
                .HasIndex(s => new { s.TenantId, s.TaxId })
                .IsUnique();

            // Precisiones decimales para dinero (SQL Server requiere esto)
            builder.Entity<Product>()
                .Property(p => p.Price)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Product>()
                .Property(p => p.ProfitabilityPercentage)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Stock>()
                .Property(s => s.Cost)
                .HasColumnType("decimal(18,2)");
            
            builder.Entity<Product>()
                .Property(p => p.IvaRate)
                .HasColumnType("decimal(18,2)");
            
            builder.Entity<Product>()
                .Property(p => p.ImpoconsumoRate)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Sale>()
                .Property(s => s.TotalAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<SaleDetail>()
                .Property(sd => sd.UnitPrice)
                .HasColumnType("decimal(18,2)");

            builder.Entity<SaleDetail>()
                .Property(sd => sd.SubTotal)
                .HasColumnType("decimal(18,2)");

            builder.Entity<SaleDetail>()
                .Property(sd => sd.TaxRate)
                .HasColumnType("decimal(18,2)");

            builder.Entity<SaleDetail>()
                .Property(sd => sd.TaxAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<CashSession>()
                .Property(c => c.OpeningBalance)
                .HasColumnType("decimal(18,2)");
            builder.Entity<CashSession>()
                .Property(c => c.ClosingBalance)
                .HasColumnType("decimal(18,2)");
            builder.Entity<CashSession>()
                .Property(c => c.TotalSystemSales)
                .HasColumnType("decimal(18,2)");
            builder.Entity<CashSession>()
                .Property(c => c.Difference)
                .HasColumnType("decimal(18,2)");

            builder.Entity<ServiceOrderPayerRule>(rule =>
            {
                rule.HasIndex(item => new { item.TenantId, item.ServiceType }).IsUnique();
                rule.Property(item => item.ServiceType).HasMaxLength(30);
                rule.Property(item => item.WorkPayer).HasMaxLength(20);
                rule.Property(item => item.PartPayer).HasMaxLength(20);
                rule.HasOne<Tenant>().WithMany().HasForeignKey(item => item.TenantId).OnDelete(DeleteBehavior.Restrict);
            });

            builder.Entity<ServiceOrder>()
                .Property(so => so.Mileage)
                .HasColumnType("decimal(18,2)");

            builder.Entity<ServiceOrder>()
                .HasIndex(so => new { so.TenantId, so.OrderNumber })
                .IsUnique();

            builder.Entity<ServiceOrder>()
                .Property(so => so.CompanyName)
                .HasMaxLength(200);

            builder.Entity<ServiceOrder>()
                .Property(so => so.CompanyNit)
                .HasMaxLength(50);

            builder.Entity<ServiceOrder>()
                .Property(so => so.OrderNumber)
                .HasMaxLength(40);

            builder.Entity<ServiceOrder>()
                .Property(so => so.OrderType)
                .HasMaxLength(40);

            builder.Entity<ServiceOrder>()
                .Property(so => so.Origin)
                .HasMaxLength(30);

            builder.Entity<ServiceOrder>()
                .Property(so => so.ChassisNumber)
                .HasMaxLength(17);

            builder.Entity<ServiceOrder>()
                .Property(so => so.EngineNumber)
                .HasMaxLength(80);

            builder.Entity<ServiceOrder>()
                .HasOne(so => so.Branch)
                .WithMany()
                .HasForeignKey(so => so.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ServiceOrder>()
                .HasOne(so => so.Vehicle)
                .WithMany(v => v.ServiceOrders)
                .HasForeignKey(so => so.VehicleId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<ServiceOrder>()
                .Property(so => so.VisualEvidenceImagesJson)
                .HasColumnType("nvarchar(max)");

            builder.Entity<ServiceOrder>()
                .Property(so => so.IntakeCustomerSignatureDataUrl)
                .HasColumnType("nvarchar(max)");

            builder.Entity<ServiceOrder>()
                .Property(so => so.ProblemDescription)
                .HasMaxLength(2000);

            builder.Entity<ServiceOrder>()
                .Property(so => so.TechnicalDiagnosis)
                .HasMaxLength(4000);

            builder.Entity<ServiceOrder>()
                .Property(so => so.DiagnosedByUserId)
                .HasMaxLength(450);

            builder.Entity<ServiceOrder>()
                .Property(so => so.DiagnosedByName)
                .HasMaxLength(200);

            builder.Entity<ServiceOrderWork>()
                .Property(w => w.LaborCost)
                .HasColumnType("decimal(18,2)");
            builder.Entity<ServiceOrderWork>()
                .Property(w => w.TaxRate)
                .HasColumnType("decimal(5,2)");
            builder.Entity<ServiceOrderWork>()
                .Property(w => w.EstimatedTimeHours)
                .HasColumnType("decimal(9,2)");
            builder.Entity<ServiceOrderWork>()
                .Property(w => w.ActualTimeHours)
                .HasColumnType("decimal(9,2)");

            builder.Entity<ServiceOrderWorkSession>(session =>
            {
                session.HasOne(s => s.Work).WithMany().HasForeignKey(s => s.ServiceOrderWorkId);
                session.HasIndex(s => new { s.ServiceOrderWorkId, s.StartedAt });
                session.HasIndex(s => s.ServiceOrderWorkId, "IX_ServiceOrderWorkSessions_ActiveWork")
                    .IsUnique().HasFilter("[EndedAt] IS NULL");
                session.Property(s => s.StartedByUserId).HasMaxLength(450);
                session.Property(s => s.EndedByUserId).HasMaxLength(450);
                session.Property(s => s.EndReason).HasMaxLength(20);
                session.Property(s => s.PauseReason).HasMaxLength(300);
            });

            builder.Entity<ServiceOrderPart>()
                .Property(p => p.UnitPrice)
                .HasColumnType("decimal(18,2)");

            builder.Entity<ServiceOrderPart>()
                .Property(p => p.DiscountAmount)
                .HasColumnType("decimal(18,2)");

            builder.Entity<ServiceOrderPart>()
                .Property(p => p.DiscountValue)
                .HasColumnType("decimal(18,2)");

            builder.Entity<ServiceOrderPart>()
                .Property(p => p.SubTotal)
                .HasColumnType("decimal(18,2)");
            builder.Entity<ServiceOrderPart>()
                .Property(p => p.EstimatedTimeHours)
                .HasColumnType("decimal(9,2)");
            builder.Entity<ServiceOrderPart>()
                .Property(p => p.ActualTimeHours)
                .HasColumnType("decimal(9,2)");

            builder.Entity<ServiceOrderStatusHistory>()
                .HasOne(h => h.ServiceOrder)
                .WithMany(o => o.StatusHistory)
                .HasForeignKey(h => h.ServiceOrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ServiceOrderStatusHistory>()
                .HasIndex(h => new { h.TenantId, h.ServiceOrderId, h.ChangedAt });

            // Relaciones obligatorias
            builder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Product>()
                .HasOne(p => p.Brand)
                .WithMany()
                .HasForeignKey(p => p.BrandId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Branch>()
                .HasOne(b => b.MainBrand)
                .WithMany()
                .HasForeignKey(b => b.MainBrandId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Sale>()
                .HasOne(s => s.Branch)
                .WithMany(b => b.Sales)
                .HasForeignKey(s => s.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Sale>()
                .HasOne(s => s.Customer)
                .WithMany(c => c.Sales)
                .HasForeignKey(s => s.CustomerId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<ServiceOrder>()
                .Property(so => so.LaborCost)
                .HasColumnType("decimal(18,2)");

            builder.Entity<ServiceOrder>()
                .HasOne(so => so.Sale)
                .WithOne(s => s.ServiceOrder)
                .HasForeignKey<Sale>(s => s.ServiceOrderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ServiceOrder>()
                .HasOne(so => so.BrandCatalog)
                .WithMany()
                .HasForeignKey(so => so.BrandId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ServiceOrder>()
                .HasOne(so => so.VehicleModel)
                .WithMany()
                .HasForeignKey(so => so.VehicleModelId)
                .OnDelete(DeleteBehavior.Restrict);

            // Warranty Configuration
            builder.Entity<Warranty>()
                .Property(w => w.StartMileage)
                .HasColumnType("decimal(18,2)");
            builder.Entity<Warranty>()
                .Property(w => w.LimitMileage1)
                .HasColumnType("decimal(18,2)");
            builder.Entity<Warranty>()
                .Property(w => w.LimitMileage2)
                .HasColumnType("decimal(18,2)");
            builder.Entity<Warranty>()
                .Property(w => w.LimitMileage3)
                .HasColumnType("decimal(18,2)");

            builder.Entity<Warranty>()
                .HasIndex(w => new { w.TenantId, w.WarrantyNumber })
                .IsUnique();
            builder.Entity<Warranty>().Property(w => w.WarrantyNumber).HasMaxLength(40);
            builder.Entity<Warranty>().Property(w => w.CompanyName).HasMaxLength(200);
            builder.Entity<Warranty>().Property(w => w.CompanyNit).HasMaxLength(50);
            builder.Entity<Warranty>().Property(w => w.BranchName).HasMaxLength(200);
            builder.Entity<Warranty>().Property(w => w.BrandName).HasMaxLength(120);
            builder.Entity<Warranty>().Property(w => w.ClaimType).HasMaxLength(30);
            builder.Entity<Warranty>().Property(w => w.DetectionMoment).HasMaxLength(30);
            builder.Entity<Warranty>().Property(w => w.ChassisNumber).HasMaxLength(17);
            builder.Entity<Warranty>().Property(w => w.CausingPartReference).HasMaxLength(120);
            builder.Entity<Warranty>().Property(w => w.ManufacturerStatus).HasMaxLength(120);
            builder.Entity<Warranty>().Property(w => w.FailureMileage).HasColumnType("decimal(18,2)");
            builder.Entity<Warranty>().Property(w => w.RecognizedLaborHours).HasColumnType("decimal(9,2)");
            builder.Entity<Warranty>().Property(w => w.RecognizedLaborValue).HasColumnType("decimal(18,2)");
            builder.Entity<Warranty>().Property(w => w.CustomerEquivalentValue).HasColumnType("decimal(18,2)");
            builder.Entity<Warranty>().Property(w => w.ApprovedValue).HasColumnType("decimal(18,2)");
            builder.Entity<Warranty>().Property(w => w.RejectedValue).HasColumnType("decimal(18,2)");
            builder.Entity<Warranty>().Property(w => w.RecognizedValue).HasColumnType("decimal(18,2)");

            builder.Entity<Warranty>().HasOne(w => w.Branch).WithMany().HasForeignKey(w => w.BranchId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Warranty>().HasOne(w => w.BrandCatalog).WithMany().HasForeignKey(w => w.BrandId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Warranty>().HasOne(w => w.Vehicle).WithMany().HasForeignKey(w => w.VehicleId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Warranty>().HasOne(w => w.ServiceOrder).WithMany().HasForeignKey(w => w.ServiceOrderId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Warranty>().HasOne(w => w.CausingPartProduct).WithMany().HasForeignKey(w => w.CausingPartProductId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Warranty>().HasOne(w => w.ManufacturerInvoice).WithMany(i => i.Warranties).HasForeignKey(w => w.ManufacturerInvoiceId).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<WarrantyReplacementPart>().Property(p => p.Quantity).HasColumnType("decimal(18,4)");
            builder.Entity<WarrantyReplacementPart>().Property(p => p.QuantityBase).HasColumnType("decimal(18,4)");
            builder.Entity<WarrantyReplacementPart>().Property(p => p.UnitValue).HasColumnType("decimal(18,2)");
            builder.Entity<WarrantyReplacementPart>().Property(p => p.TotalValue).HasColumnType("decimal(18,2)");
            builder.Entity<WarrantyReplacementPart>().Property(p => p.Reference).HasMaxLength(120);
            builder.Entity<WarrantyReplacementPart>().Property(p => p.Unit).HasMaxLength(30);
            builder.Entity<WarrantyReplacementPart>().HasOne(p => p.Warranty).WithMany(w => w.ReplacementParts).HasForeignKey(p => p.WarrantyId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<WarrantyReplacementPart>().HasOne(p => p.Product).WithMany().HasForeignKey(p => p.ProductId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<WarrantyReplacementPart>().HasOne(p => p.UnitOfMeasure).WithMany().HasForeignKey(p => p.UnitOfMeasureId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<WarrantyReplacementPart>().HasIndex(p => new { p.TenantId, p.WarrantyId });

            builder.Entity<WarrantyStatusHistory>().Property(h => h.ManufacturerStatus).HasMaxLength(120);
            builder.Entity<WarrantyStatusHistory>().HasOne(h => h.Warranty).WithMany(w => w.StatusHistory).HasForeignKey(h => h.WarrantyId).OnDelete(DeleteBehavior.Cascade);
            builder.Entity<WarrantyStatusHistory>().HasIndex(h => new { h.TenantId, h.WarrantyId, h.ChangedAt });

            builder.Entity<WarrantyManufacturerInvoice>().Property(i => i.InvoiceNumber).HasMaxLength(80);
            builder.Entity<WarrantyManufacturerInvoice>().Property(i => i.TotalAmount).HasColumnType("decimal(18,2)");
            builder.Entity<WarrantyManufacturerInvoice>().HasIndex(i => new { i.TenantId, i.InvoiceNumber }).IsUnique();
        }
        private void SetGlobalQueryFilter<T>(ModelBuilder builder) where T : class, IMustHaveTenant
        {
            // If CurrentTenantId is null (Host/SuperAdmin), show all data.
            // Otherwise, filter by the current tenant.
            builder.Entity<T>().HasQueryFilter(e => !CurrentTenantId.HasValue || e.TenantId == CurrentTenantId);
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = new CancellationToken())
        {
            foreach (var entry in ChangeTracker.Entries<IMustHaveTenant>())
            {
                if (entry.State == EntityState.Added)
                {
                    if (CurrentTenantId.HasValue)
                    {
                        entry.Entity.TenantId = CurrentTenantId.Value;
                    }
                }
            }
            return base.SaveChangesAsync(cancellationToken);
        }
    }
}
