using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TPV.Application.DTOs;
using TPV.Application.Interfaces;
using TPV.Domain.Entities;
using TPV.Domain.Interfaces;

using Microsoft.Extensions.Logging;

namespace TPV.Application.Services
{
    public class CustomerService : ICustomerService
    {
        private static readonly HashSet<string> IdentificationCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            "RCN", "TI", "CC", "CD", "CE", "PA", "PEP", "PPT", "NUIP", "NIT"
        };
        private static readonly int[] NitDigitWeights = { 3, 7, 13, 17, 19, 23, 29, 37, 41, 43, 47, 53, 59, 67, 71 };

        private readonly IRepository<Customer> _customerRepository;
        private readonly ILogger<CustomerService> _logger;

        public CustomerService(IRepository<Customer> customerRepository, ILogger<CustomerService> logger)
        {
            _customerRepository = customerRepository;
            _logger = logger;
        }

        public async Task<IEnumerable<CustomerDto>> GetAllAsync(string? search = null)
        {
            var customers = await _customerRepository.GetAsync(
                predicate: c => string.IsNullOrEmpty(search) ||
                             c.FirstName.Contains(search) ||
                             c.LastName.Contains(search) ||
                             (c.TaxId != null && c.TaxId.Contains(search)),
                orderBy: q => q.OrderBy(c => c.LastName)
            );

            return customers.Select(MapCustomer);
        }

        public async Task<CustomerDto> GetByIdAsync(int id)
        {
            var c = await _customerRepository.GetByIdAsync(id);
            if (c == null) return null;
            return MapCustomer(c);
        }

        public async Task<CustomerDto> CreateAsync(CreateCustomerDto dto)
        {
            if (!string.IsNullOrEmpty(dto.TaxId))
            {
                dto.TaxId = dto.TaxId.Trim();
                var existing = await _customerRepository.GetAsync(c => c.TaxId.Trim() == dto.TaxId);
                if (existing.Any())
                {
                    throw new System.Exception($"Ya existe un cliente con la identificación {dto.TaxId}");
                }
            }

            var identificationType = NormalizeIdentificationType(dto.IdentificationType);
            var customer = new Customer
            {
                FirstName = dto.FirstName,
                LastName = dto.LastName,
                Email = dto.Email,
                Phone = dto.Phone,
                Address = dto.Address,
                IdentificationType = identificationType,
                TaxId = dto.TaxId,
                TaxVerificationDigit = CalculateTaxVerificationDigit(identificationType, dto.TaxId),
                Department = dto.Department,
                City = dto.City,
                IsActive = true
            };

            try
            {
                var created = await _customerRepository.AddAsync(customer);

                return MapCustomer(created);
            }
            catch (System.Exception ex)
            {
                // Check for inner exception related to database unique constraint
                if (ex.InnerException != null && ex.InnerException.Message.Contains("IX_Customers_TenantId_TaxId"))
                {
                    _logger.LogWarning("Intento de duplicar cliente con identificación {TaxId}", dto.TaxId);
                    throw new System.Exception($"Ya existe un cliente con la identificación {dto.TaxId} (Error de base de datos)");
                }
                _logger.LogError(ex, "Error al crear cliente con identificación {TaxId}", dto.TaxId);
                throw;
            }
        }

        public async Task UpdateAsync(int id, CreateCustomerDto dto)
        {
            var customer = await _customerRepository.GetByIdAsync(id);
            if (customer != null)
            {
                if (!string.IsNullOrEmpty(dto.TaxId))
                {
                    dto.TaxId = dto.TaxId.Trim();

                    if (dto.TaxId != customer.TaxId)
                    {
                        var existing = await _customerRepository.GetAsync(c => c.TaxId.Trim() == dto.TaxId && c.Id != id);
                        if (existing.Any())
                        {
                            throw new System.Exception($"Ya existe otro cliente con la identificación {dto.TaxId}");
                        }
                    }
                }

                var identificationType = NormalizeIdentificationType(dto.IdentificationType);
                var sameNit = IsNit(customer.IdentificationType) && IsNit(identificationType) && dto.TaxId == customer.TaxId;
                var verificationDigit = sameNit ? customer.TaxVerificationDigit : null;

                customer.FirstName = dto.FirstName;
                customer.LastName = dto.LastName;
                customer.Email = dto.Email;
                customer.Phone = dto.Phone;
                customer.Address = dto.Address;
                customer.IdentificationType = identificationType;
                customer.TaxId = dto.TaxId;
                customer.TaxVerificationDigit = verificationDigit ?? CalculateTaxVerificationDigit(identificationType, dto.TaxId);
                customer.Department = dto.Department;
                customer.City = dto.City;

                try
                {
                    await _customerRepository.UpdateAsync(customer);
                }
                catch (System.Exception ex)
                {
                    if (ex.InnerException != null && ex.InnerException.Message.Contains("IX_Customers_TenantId_TaxId"))
                    {
                        _logger.LogWarning("Intento de duplicar cliente con identificación {TaxId} en actualización", dto.TaxId);
                        throw new System.Exception($"Ya existe un cliente con la identificación {dto.TaxId} (Error de base de datos)");
                    }
                    _logger.LogError(ex, "Error al actualizar cliente {Id}", id);
                    throw;
                }
            }
        }

        public async Task DeleteAsync(int id)
        {
            var customer = await _customerRepository.GetByIdAsync(id);
            if (customer != null)
            {
                await _customerRepository.DeleteAsync(customer);
            }
        }

        private static CustomerDto MapCustomer(Customer customer) => new()
        {
            Id = customer.Id,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            Email = customer.Email,
            Phone = customer.Phone,
            Address = customer.Address,
            IdentificationType = customer.IdentificationType,
            TaxId = customer.TaxId,
            TaxVerificationDigit = customer.TaxVerificationDigit,
            Department = customer.Department,
            City = customer.City
        };

        private static string? NormalizeIdentificationType(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return value;
            var code = value.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries)[0];
            return IdentificationCodes.Contains(code) ? code.ToUpperInvariant() : value;
        }

        private static bool IsNit(string? identificationType) => NormalizeIdentificationType(identificationType) is "NIT" or "31";

        private static int? CalculateTaxVerificationDigit(string? identificationType, string? taxId)
        {
            if (!IsNit(identificationType) || string.IsNullOrEmpty(taxId) ||
                taxId.Length > NitDigitWeights.Length || !taxId.All(char.IsAsciiDigit)) return null;

            var sum = 0;
            for (var index = 0; index < taxId.Length; index++)
            {
                sum += (taxId[^(index + 1)] - '0') * NitDigitWeights[index];
            }

            var remainder = sum % 11;
            return remainder <= 1 ? remainder : 11 - remainder;
        }
    }
}
