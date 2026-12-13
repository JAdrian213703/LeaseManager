using LeaseManager.Api.Contracts.Common;
using LeaseManager.Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using LeaseManager.Api.Contracts.LeaseContracts;
using LeaseManager.Api.Data;
using LeaseManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LeaseManager.Api.Controllers;

[ApiController]
[Route("api/contracts")]
[Authorize]
public class LeaseContractsController : ControllerBase
{
    private readonly LeaseManagerDbContext _context;

    private readonly ILogger<LeaseContractsController> _logger;


    public LeaseContractsController(
        LeaseManagerDbContext context,
        ILogger<LeaseContractsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // ==========================================
    // GET /api/contracts
    // ==========================================

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<LeaseContractResponse>>> GetAll(
        [FromQuery] LeaseContractQuery parameters,
        CancellationToken cancellationToken)
    {
        var query = _context.LeaseContracts
            .AsNoTracking()
            .AsQueryable();

        // Wyszukiwanie tekstowe
        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var search = parameters.Search.Trim();

            query = query.Where(x =>
                x.Name.Contains(search) ||
                x.AssetName.Contains(search) ||
                x.Client.Name.Contains(search) ||
                x.Client.NIP.Contains(search) ||
                (x.Description != null &&
                 x.Description.Contains(search))
            );
        }

        // Filtrowanie według statusu
        if (!string.IsNullOrWhiteSpace(parameters.Status))
        {
            var status = Enum.Parse<ContractStatus>(
                parameters.Status,
                true
            );

            query = query.Where(x => x.Status == status);
        }

        // Filtrowanie według klienta
        if (parameters.ClientId.HasValue)
        {
            query = query.Where(
                x => x.ClientId == parameters.ClientId.Value
            );
        }

        // Minimalna wartość netto
        if (parameters.MinValue.HasValue)
        {
            query = query.Where(
                x => x.NetValue >= parameters.MinValue.Value
            );
        }

        // Maksymalna wartość netto
        if (parameters.MaxValue.HasValue)
        {
            query = query.Where(
                x => x.NetValue <= parameters.MaxValue.Value
            );
        }

        var descending = parameters.SortOrder == "desc";

        var sortBy = parameters.SortBy?
            .Trim()
            .ToLowerInvariant() ?? "name";

        var allowedSortFields = new[]
        {
            "id",
            "name",
            "clientname",
            "assetname",
            "netvalue",
            "initialpaymentpercent",
            "residualvaluepercent",
            "startdate",
            "enddate",
            "createdat",
            "status",
            "createdby"
        };

        if (!allowedSortFields.Contains(sortBy))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Niepoprawne sortowanie",
                detail: "Wybrana kolumna sortowania nie istnieje."
            );
        }

        // Sortowanie
        IOrderedQueryable<LeaseContract> orderedQuery =
            sortBy switch
            {
                "id" => descending
                    ? query.OrderByDescending(x => x.Id)
                    : query.OrderBy(x => x.Id),

                "clientname" => descending
                    ? query.OrderByDescending(x => x.Client.Name)
                    : query.OrderBy(x => x.Client.Name),

                "assetname" => descending
                    ? query.OrderByDescending(x => x.AssetName)
                    : query.OrderBy(x => x.AssetName),

                "netvalue" => descending
                    ? query.OrderByDescending(x => x.NetValue)
                    : query.OrderBy(x => x.NetValue),

                "initialpaymentpercent" => descending
                    ? query.OrderByDescending(x => x.InitialPaymentPercent)
                    : query.OrderBy(x => x.InitialPaymentPercent),

                "residualvaluepercent" => descending
                    ? query.OrderByDescending(x => x.ResidualValuePercent)
                    : query.OrderBy(x => x.ResidualValuePercent),

                "startdate" => descending
                    ? query.OrderByDescending(x => x.StartDate)
                    : query.OrderBy(x => x.StartDate),

                "enddate" => descending
                    ? query.OrderByDescending(x => x.EndDate)
                    : query.OrderBy(x => x.EndDate),

                "createdat" => descending
                    ? query.OrderByDescending(x => x.CreatedAt)
                    : query.OrderBy(x => x.CreatedAt),

                "status" => descending
                    ? query.OrderByDescending(x => x.Status)
                    : query.OrderBy(x => x.Status),

                "createdby" => descending
                    ? query.OrderByDescending(x => x.CreatedBy.Username)
                    : query.OrderBy(x => x.CreatedBy.Username),

                _ => descending
                    ? query.OrderByDescending(x => x.Name)
                    : query.OrderBy(x => x.Name)
            };

        var result = await GetContractsQuery(
                orderedQuery.ThenBy(x => x.Id)
            )
            .ToPagedResultAsync(
                parameters.Page,
                parameters.PageSize,
                cancellationToken
            );

        _logger.LogInformation(
            "Retrieved contracts. Page: {Page}, PageSize: {PageSize}, " +
            "TotalCount: {TotalCount}",
            result.Page,
            result.PageSize,
            result.TotalCount
        );

        return Ok(result);
    }

    // ==========================================
    // GET /api/contracts/{id}
    // ==========================================

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LeaseContractResponse>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var contract = await GetContractsQuery()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken
            );

        if (contract is null)
        {
            return ContractNotFound(id);
        }

        return Ok(contract);
    }

    // ==========================================
    // POST /api/contracts
    // ==========================================

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LeaseContractResponse>> Create(
        [FromBody] CreateLeaseContractRequest request,
        CancellationToken cancellationToken)
    {
        var contractNumber = request.Name.Trim();

        var contractExists = await _context.LeaseContracts
            .AnyAsync(
                x => x.Name == contractNumber,
                cancellationToken
            );

        if (contractExists)
        {
            return DuplicateContractNumber();
        }

        var clientExists = await _context.Clients
            .AnyAsync(
                x => x.Id == request.ClientId,
                cancellationToken
            );

        if (!clientExists)
        {
            return ClientNotFound(request.ClientId);
        }

        // Pobranie autora umowy z tokenu JWT
        var creatorId = User.GetUserId();

        if (creatorId is null)
        {
            return Unauthorized();
        }

        var creatorExists = await _context.Users
            .AnyAsync(
                x => x.Id == creatorId.Value,
                cancellationToken
            );

        if (!creatorExists)
        {
            return Unauthorized();
        }

        var contract = new LeaseContract
        {
            Name = contractNumber,

            ClientId = request.ClientId,

            AssetName = request.AssetName.Trim(),

            NetValue = request.NetValue,

            InitialPaymentPercent =
                request.InitialPaymentPercent,

            ResidualValuePercent =
                request.ResidualValuePercent,

            StartDate = request.StartDate!.Value,

            EndDate = request.EndDate!.Value,

            Status = Enum.Parse<ContractStatus>(
                request.Status,
                true
            ),

            Description = request.Description?.Trim(),

            CreatedAt = DateTime.UtcNow,

            CreatedById = creatorId.Value
        };

        _context.LeaseContracts.Add(contract);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (IsUniqueConstraintViolation(exception))
        {
            return DuplicateContractNumber();
        }
        catch (DbUpdateException exception)
            when (IsForeignKeyViolation(exception))
        {
            return RelatedRecordConflict();
        }

        _logger.LogInformation(
            "Lease contract {ContractId} created for client {ClientId} " +
            "by user {UserId}.",
            contract.Id,
            contract.ClientId,
            contract.CreatedById
        );

        var response = await GetContractsQuery()
            .SingleAsync(
                x => x.Id == contract.Id,
                cancellationToken
            );

        return CreatedAtAction(
            nameof(GetById),
            new { id = contract.Id },
            response
        );
    }

    // ==========================================
    // PUT /api/contracts/{id}
    // ==========================================

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LeaseContractResponse>> Update(
        int id,
        [FromBody] UpdateLeaseContractRequest request,
        CancellationToken cancellationToken)
    {
        var contract = await _context.LeaseContracts
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken
            );

        if (contract is null)
        {
            return ContractNotFound(id);
        }

        if (!contract.RowVersion.SequenceEqual(request.RowVersion))
        {
            return ConcurrencyConflict();
        }

        var contractNumber = request.Name.Trim();

        var contractExists = await _context.LeaseContracts
            .AnyAsync(
                x => x.Name == contractNumber && x.Id != id,
                cancellationToken
            );

        if (contractExists)
        {
            return DuplicateContractNumber();
        }

        var clientExists = await _context.Clients
            .AnyAsync(
                x => x.Id == request.ClientId,
                cancellationToken
            );

        if (!clientExists)
        {
            return ClientNotFound(request.ClientId);
        }

        _context.Entry(contract)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        contract.Name = contractNumber;

        contract.ClientId = request.ClientId;

        contract.AssetName = request.AssetName.Trim();

        contract.NetValue = request.NetValue;

        contract.InitialPaymentPercent =
            request.InitialPaymentPercent;

        contract.ResidualValuePercent =
            request.ResidualValuePercent;

        contract.StartDate = request.StartDate!.Value;

        contract.EndDate = request.EndDate!.Value;

        contract.Status = Enum.Parse<ContractStatus>(
            request.Status,
            true
        );

        contract.Description = request.Description?.Trim();

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConcurrencyConflict();
        }
        catch (DbUpdateException exception)
            when (IsUniqueConstraintViolation(exception))
        {
            return DuplicateContractNumber();
        }
        catch (DbUpdateException exception)
            when (IsForeignKeyViolation(exception))
        {
            return RelatedRecordConflict();
        }

        _logger.LogInformation(
            "Lease contract {ContractId} was updated.",
            contract.Id
        );

        var response = await GetContractsQuery()
            .SingleAsync(
                x => x.Id == contract.Id,
                cancellationToken
            );

        return Ok(response);
    }

    // ==========================================
    // DELETE /api/contracts/{id}
    // ==========================================

    [HttpDelete("{id:int}")]
    [Authorize(Policy = "AdminOnly")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var contract = await _context.LeaseContracts
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken
            );

        if (contract is null)
        {
            return ContractNotFound(id);
        }

        _context.LeaseContracts.Remove(contract);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConcurrencyConflict();
        }

        _logger.LogInformation(
            "Lease contract {ContractId} was deleted.",
            contract.Id
        );

        return NoContent();
    }

    // ==========================================
    // CONTRACT RESPONSE QUERY
    // ==========================================

    private IQueryable<LeaseContractResponse> GetContractsQuery(
        IQueryable<LeaseContract>? source = null)
    {
        return (source ?? _context.LeaseContracts)
            .AsNoTracking()
            .Select(x => new LeaseContractResponse
            {
                Id = x.Id,

                Name = x.Name,

                ClientId = x.ClientId,

                ClientName = x.Client.Name,

                ClientNIP = x.Client.NIP,

                AssetName = x.AssetName,

                NetValue = x.NetValue,

                InitialPaymentPercent =
                    x.InitialPaymentPercent,

                ResidualValuePercent =
                    x.ResidualValuePercent,

                StartDate = x.StartDate,

                EndDate = x.EndDate,

                Status = x.Status.ToString(),

                Description = x.Description,

                CreatedAt = x.CreatedAt,

                CreatedById = x.CreatedById,

                CreatedBy = x.CreatedBy.Username,

                RowVersion = x.RowVersion
            });
    }

    // ==========================================
    // DATABASE ERRORS
    // ==========================================

    private static bool IsUniqueConstraintViolation(
        DbUpdateException exception)
    {
        return exception.InnerException is SqlException
        {
            Number: 2601 or 2627
        };
    }

    private static bool IsForeignKeyViolation(
        DbUpdateException exception)
    {
        return exception.InnerException is SqlException
        {
            Number: 547
        };
    }

    // ==========================================
    // PROBLEM DETAILS
    // ==========================================

    private ObjectResult ContractNotFound(int id)
    {
        return Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Nie znaleziono umowy",
            detail: $"Umowa o ID {id} nie istnieje."
        );
    }

    private ObjectResult ClientNotFound(int id)
    {
        return Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Nie znaleziono klienta",
            detail: $"Klient o ID {id} nie istnieje."
        );
    }

    private ObjectResult DuplicateContractNumber()
    {
        return Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Konflikt danych",
            detail: "Umowa o podanym numerze już istnieje."
        );
    }

    private ObjectResult RelatedRecordConflict()
    {
        return Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Konflikt danych",
            detail: "Nie można zapisać umowy. Sprawdź powiązane dane."
        );
    }

    private ObjectResult ConcurrencyConflict()
    {
        return Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Konflikt aktualizacji",
            detail:
                "Umowa została zmodyfikowana lub usunięta " +
                "przez innego użytkownika. Odśwież dane."
        );
    }
}