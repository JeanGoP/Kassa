using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TPV.Application.DTOs;
using TPV.Application.Interfaces;
using TPV.Domain.Entities;
using TPV.Domain.Interfaces;

namespace TPV.Application.Services
{
    public class BranchService : IBranchService
    {
        private const string BranchIncludes = "WorkshopManager,MainBrand";
        private readonly IRepository<Branch> _branchRepository;
        private readonly IRepository<WorkshopManager> _workshopManagerRepository;
        private readonly IRepository<Brand> _brandRepository;
        private readonly IRepository<Tenant> _tenantRepository;
        private readonly ICurrentTenantService _currentTenantService;
        private readonly IUserService _userService;

        public BranchService(
            IRepository<Branch> branchRepository,
            IRepository<WorkshopManager> workshopManagerRepository,
            IRepository<Brand> brandRepository,
            IRepository<Tenant> tenantRepository,
            ICurrentTenantService currentTenantService,
            IUserService userService)
        {
            _branchRepository = branchRepository;
            _workshopManagerRepository = workshopManagerRepository;
            _brandRepository = brandRepository;
            _tenantRepository = tenantRepository;
            _currentTenantService = currentTenantService;
            _userService = userService;
        }

        public async Task<IEnumerable<BranchDto>> GetAllAsync(bool includeManagementDetails = false)
        {
            var branches = await _branchRepository.GetAsync(
                orderBy: q => q.OrderBy(b => b.Name),
                includeString: includeManagementDetails ? BranchIncludes + ",InventoryLocations" : BranchIncludes
            );
            if (!includeManagementDetails) return branches.Select(branch => MapToDto(branch));

            var tenantIds = branches.Select(branch => branch.TenantId).Distinct().ToArray();
            var tenants = await _tenantRepository.GetAsync(tenant => tenantIds.Contains(tenant.Id));
            var tenantNames = tenants.ToDictionary(tenant => tenant.Id, tenant => tenant.Name);
            return branches.Select(branch => MapToDto(branch, tenantNames.GetValueOrDefault(branch.TenantId)));
        }

        public async Task<BranchDto> GetByIdAsync(int id)
        {
            var branch = (await _branchRepository.GetAsync(
                predicate: b => b.Id == id,
                includeString: BranchIncludes
            )).FirstOrDefault();
            return branch == null ? null : MapToDto(branch);
        }

        public async Task<BranchDto> GetCurrentForUserAsync(string userId)
        {
            var branchId = await _userService.GetUserBranchIdAsync(userId);
            if (!branchId.HasValue) return null;

            var branch = (await _branchRepository.GetAsync(
                predicate: b => b.Id == branchId.Value,
                includeString: BranchIncludes
            )).FirstOrDefault();

            return branch == null ? null : MapToDto(branch);
        }

        public async Task<BranchDto> CreateAsync(CreateBranchDto dto)
        {
            var tenant = await ResolveTenantForCreationAsync(dto.TenantId);
            var manager = await ResolveWorkshopManagerAsync(dto.WorkshopManagerId, tenant.Id);
            var mainBrand = await ResolveBrandAsync(dto.MainBrandId, tenant.Id);
            var branch = new Branch
            {
                TenantId = tenant.Id,
                Name = dto.Name,
                Address = dto.Address,
                Phone = dto.Phone,
                Email = dto.Email,
                CostCenter = string.IsNullOrWhiteSpace(dto.CostCenter) ? null : dto.CostCenter.Trim(),
                WorkshopType = NormalizeWorkshopType(dto.WorkshopType),
                IsActive = dto.IsActive ?? true,
                ManagerName = manager?.Name ?? dto.ManagerName,
                WorkshopManagerId = manager?.Id,
                WorkshopManager = manager,
                Department = dto.Department,
                City = dto.City,
                MainBrandId = mainBrand?.Id,
                MainBrand = mainBrand
            };

            await _branchRepository.AddAsync(branch);
            return MapToDto(branch, tenant.Name);
        }

        public async Task UpdateAsync(int id, CreateBranchDto dto)
        {
            var branch = (await _branchRepository.GetAsync(b => b.Id == id,
                includeString: BranchIncludes, disableTracking: false)).FirstOrDefault();
            if (branch == null) throw new KeyNotFoundException("Sucursal no encontrada.");
            if (dto.TenantId.HasValue && dto.TenantId.Value != branch.TenantId)
                throw new InvalidOperationException("La sucursal debe conservar su empresa. Cree un punto en la otra empresa para operar allí.");

            var manager = dto.WorkshopManagerId == branch.WorkshopManagerId
                ? branch.WorkshopManager : await ResolveWorkshopManagerAsync(dto.WorkshopManagerId, branch.TenantId);
            var mainBrand = dto.MainBrandId == branch.MainBrandId
                ? branch.MainBrand : await ResolveBrandAsync(dto.MainBrandId, branch.TenantId);
            var workshopType = dto.WorkshopType == null ? branch.WorkshopType : NormalizeWorkshopType(dto.WorkshopType);

            branch.Name = dto.Name;
            branch.Address = dto.Address;
            branch.Phone = dto.Phone;
            branch.Email = dto.Email;
            if (dto.CostCenter != null) branch.CostCenter = string.IsNullOrWhiteSpace(dto.CostCenter) ? null : dto.CostCenter.Trim();
            branch.WorkshopType = workshopType;
            if (dto.IsActive.HasValue) branch.IsActive = dto.IsActive.Value;
            branch.ManagerName = manager?.Name ?? dto.ManagerName;
            branch.WorkshopManagerId = dto.WorkshopManagerId;
            branch.WorkshopManager = manager;
            branch.Department = dto.Department;
            branch.City = dto.City;
            branch.MainBrandId = dto.MainBrandId;
            branch.MainBrand = mainBrand;

            await _branchRepository.UpdateAsync(branch);
        }

        public async Task DeleteAsync(int id)
        {
            var branch = await _branchRepository.GetByIdAsync(id);
            if (branch == null) throw new KeyNotFoundException("Sucursal no encontrada.");

            await _branchRepository.DeleteAsync(branch);
        }

        private static BranchDto MapToDto(Branch branch, string? tenantName = null)
        {
            var workshopManagerName = branch.WorkshopManager?.Name ?? branch.ManagerName;
            return new BranchDto
            {
                Id = branch.Id,
                TenantId = branch.TenantId,
                TenantName = tenantName,
                Name = branch.Name,
                Address = branch.Address,
                Phone = branch.Phone,
                Email = branch.Email,
                CostCenter = branch.CostCenter,
                WorkshopType = branch.WorkshopType,
                IsActive = branch.IsActive,
                ManagerName = workshopManagerName,
                WorkshopManagerId = branch.WorkshopManagerId,
                WorkshopManagerName = workshopManagerName,
                Department = branch.Department,
                City = branch.City,
                MainBrandId = branch.MainBrandId,
                MainBrandName = branch.MainBrand?.Name,
                Locations = branch.InventoryLocations
                    .Where(location => location.TenantId == branch.TenantId)
                    .OrderByDescending(location => location.IsDefault)
                    .ThenBy(location => location.Code)
                    .Select(location => new InventoryLocationDto
                    {
                        Id = location.Id,
                        BranchId = branch.Id,
                        BranchName = branch.Name,
                        Code = location.Code,
                        Name = location.Name,
                        Description = location.Description,
                        IsDefault = location.IsDefault,
                        IsActive = location.IsActive
                    }).ToList()
            };
        }

        private async Task<Tenant> ResolveTenantForCreationAsync(int? requestedTenantId)
        {
            var currentTenantId = _currentTenantService.TenantId;
            if (currentTenantId.HasValue && requestedTenantId.HasValue && requestedTenantId.Value != currentTenantId.Value)
                throw new UnauthorizedAccessException();

            var tenantId = currentTenantId ?? requestedTenantId;
            if (tenantId is null or <= 0)
                throw new InvalidOperationException("Seleccione la empresa de la sucursal.");
            var tenant = await _tenantRepository.GetByIdAsync(tenantId.Value);
            if (tenant == null || !tenant.IsActive)
                throw new InvalidOperationException("Seleccione una empresa activa.");
            return tenant;
        }

        private static string? NormalizeWorkshopType(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var type = value.Trim().ToUpperInvariant();
            if (type is not ("PROPIO" or "TERCERIZADO"))
                throw new InvalidOperationException("Seleccione taller propio o tercerizado.");
            return type;
        }

        private async Task<WorkshopManager?> ResolveWorkshopManagerAsync(int? workshopManagerId, int tenantId)
        {
            if (!workshopManagerId.HasValue) return null;

            var manager = (await _workshopManagerRepository.GetAsync(
                m => m.Id == workshopManagerId.Value && m.TenantId == tenantId,
                disableTracking: false)).FirstOrDefault();

            if (manager == null)
            {
                throw new InvalidOperationException("Seleccione un jefe de taller de la empresa de la sucursal.");
            }

            return manager;
        }

        private async Task<Brand?> ResolveBrandAsync(int? brandId, int tenantId)
        {
            if (!brandId.HasValue) return null;
            var brand = await _brandRepository.GetByIdAsync(brandId.Value);
            if (brand == null || !brand.IsActive || brand.TenantId != tenantId)
                throw new InvalidOperationException("Seleccione una marca principal activa de la empresa de la sucursal.");
            return brand;
        }
    }
}
