using LeaseManager.Api.Extensions;
using LeaseManager.Api.Contracts.Common;
using Microsoft.AspNetCore.Authorization;
using LeaseManager.Api.Contracts.Clients;
using LeaseManager.Api.Data;
using LeaseManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LeaseManager.Api.Controllers;

[ApiController]
[Route("api/clients")]
[Authorize]
public class ClientsController : ControllerBase
{
    private readonly LeaseManagerDbContext _context;
    private readonly ILogger<ClientsController> _logger;

    public ClientsController(
        LeaseManagerDbContext context,
        ILogger<ClientsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // ==========================================
    // GET /api/clients
    // ==========================================

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ClientResponse>>> GetAll(
        [FromQuery] ClientQuery parameters,
        CancellationToken cancellationToken)
    {
        var query = GetClientsQuery();

        // Wyszukiwanie tekstowe
        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var search = parameters.Search.Trim();

            query = query.Where(x =>
                x.Name.Contains(search) ||
                x.NIP.Contains(search) ||
                x.City.Contains(search) ||
                x.Email.Contains(search) ||
                x.Phone.Contains(search)
            );
        }

        // Filtrowanie według miasta
        if (!string.IsNullOrWhiteSpace(parameters.City))
        {
            var city = parameters.City.Trim();

            query = query.Where(x => x.City == city);
        }

        var descending = parameters.SortOrder == "desc";

        var sortBy = parameters.SortBy?
            .Trim()
            .ToLowerInvariant() ?? "name";

        // Walidacja kolumn sortowania
        var allowedSortFields = new[]
        {
            "id",
            "name",
            "nip",
            "city",
            "createdat",
            "contractscount",
            "totalcontractsvalue"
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
        IOrderedQueryable<ClientResponse> orderedQuery =
            sortBy switch
            {
                "id" => descending
                    ? query.OrderByDescending(x => x.Id)
                    : query.OrderBy(x => x.Id),

                "nip" => descending
                    ? query.OrderByDescending(x => x.NIP)
                    : query.OrderBy(x => x.NIP),

                "city" => descending
                    ? query.OrderByDescending(x => x.City)
                    : query.OrderBy(x => x.City),

                "createdat" => descending
                    ? query.OrderByDescending(x => x.CreatedAt)
                    : query.OrderBy(x => x.CreatedAt),

                "contractscount" => descending
                    ? query.OrderByDescending(x => x.ContractsCount)
                    : query.OrderBy(x => x.ContractsCount),

                "totalcontractsvalue" => descending
                    ? query.OrderByDescending(x => x.TotalContractsValue)
                    : query.OrderBy(x => x.TotalContractsValue),

                _ => descending
                    ? query.OrderByDescending(x => x.Name)
                    : query.OrderBy(x => x.Name)
            };

        var result = await orderedQuery
            .ThenBy(x => x.Id)
            .ToPagedResultAsync(
                parameters.Page,
                parameters.PageSize,
                cancellationToken
            );

        _logger.LogInformation(
            "Retrieved clients. Page: {Page}, PageSize: {PageSize}, " +
            "TotalCount: {TotalCount}",
            result.Page,
            result.PageSize,
            result.TotalCount
        );

        return Ok(result);
    }

    // ==========================================
    // GET /api/clients/{id}
    // ==========================================

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClientResponse>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var client = await GetClientsQuery()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken
            );

        if (client is null)
        {
            return ClientNotFound(id);
        }

        return Ok(client);
    }

    // ==========================================
    // POST /api/clients
    // ==========================================

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClientResponse>> Create(
        [FromBody] CreateClientRequest request,
        CancellationToken cancellationToken)
    {
        if (!IsValidNip(request.NIP))
        {
            ModelState.AddModelError(
                nameof(request.NIP),
                "Niepoprawna suma kontrolna NIP."
            );

            return ValidationProblem(ModelState);
        }

        var nipExists = await _context.Clients
            .AnyAsync(
                x => x.NIP == request.NIP,
                cancellationToken
            );

        if (nipExists)
        {
            return DuplicateNip();
        }

        var client = new Client
        {
            Name = request.Name.Trim(),
            NIP = request.NIP,
            City = request.City.Trim(),
            Email = request.Email.Trim(),
            Phone = request.Phone.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Clients.Add(client);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
            when (IsUniqueConstraintViolation(exception))
        {
            return DuplicateNip();
        }

        _logger.LogInformation(
            "Client {ClientId} was created.",
            client.Id
        );

        var response = await GetClientsQuery()
            .SingleAsync(
                x => x.Id == client.Id,
                cancellationToken
            );

        return CreatedAtAction(
            nameof(GetById),
            new { id = client.Id },
            response
        );
    }

    // ==========================================
    // PUT /api/clients/{id}
    // ==========================================

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ClientResponse>> Update(
        int id,
        [FromBody] UpdateClientRequest request,
        CancellationToken cancellationToken)
    {
        var client = await _context.Clients
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken
            );

        if (client is null)
        {
            return ClientNotFound(id);
        }

        if (!IsValidNip(request.NIP))
        {
            ModelState.AddModelError(
                nameof(request.NIP),
                "Niepoprawna suma kontrolna NIP."
            );

            return ValidationProblem(ModelState);
        }

        if (!client.RowVersion.SequenceEqual(request.RowVersion))
        {
            return ConcurrencyConflict();
        }

        var nipExists = await _context.Clients
            .AnyAsync(
                x => x.NIP == request.NIP && x.Id != id,
                cancellationToken
            );

        if (nipExists)
        {
            return DuplicateNip();
        }

        _context.Entry(client)
            .Property(x => x.RowVersion)
            .OriginalValue = request.RowVersion;

        client.Name = request.Name.Trim();
        client.NIP = request.NIP;
        client.City = request.City.Trim();
        client.Email = request.Email.Trim();
        client.Phone = request.Phone.Trim();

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
            return DuplicateNip();
        }

        _logger.LogInformation(
            "Client {ClientId} was updated.",
            client.Id
        );

        var response = await GetClientsQuery()
            .SingleAsync(
                x => x.Id == client.Id,
                cancellationToken
            );

        return Ok(response);
    }

    // ==========================================
    // DELETE /api/clients/{id}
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
        var client = await _context.Clients
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken
            );

        if (client is null)
        {
            return ClientNotFound(id);
        }

        var hasContracts = await _context.LeaseContracts
            .AnyAsync(
                x => x.ClientId == id,
                cancellationToken
            );

        if (hasContracts)
        {
            return ClientHasContracts();
        }

        _context.Clients.Remove(client);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConcurrencyConflict();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException
                  { Number: 547 })
        {
            return ClientHasContracts();
        }

        _logger.LogInformation(
            "Client {ClientId} was deleted.",
            client.Id
        );

        return NoContent();
    }

    // ==========================================
    // GET /api/clients/{id}/contracts
    // ==========================================

    [HttpGet("{id:int}/contracts")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ClientContractResponse>>>
        GetClientContracts(
            int id,
            CancellationToken cancellationToken)
    {
        var clientExists = await _context.Clients
            .AnyAsync(
                x => x.Id == id,
                cancellationToken
            );

        if (!clientExists)
        {
            return ClientNotFound(id);
        }

        var contracts = await _context.LeaseContracts
            .AsNoTracking()
            .Where(x => x.ClientId == id)
            .OrderByDescending(x => x.StartDate)
            .Select(x => new ClientContractResponse
            {
                Id = x.Id,
                Name = x.Name,
                AssetName = x.AssetName,
                NetValue = x.NetValue,
                InitialPaymentPercent = x.InitialPaymentPercent,
                ResidualValuePercent = x.ResidualValuePercent,
                StartDate = x.StartDate,
                EndDate = x.EndDate,
                Status = x.Status.ToString()
            })
            .ToListAsync(cancellationToken);

        return Ok(contracts);
    }

    // ==========================================
    // CLIENT RESPONSE QUERY
    // ==========================================

    private IQueryable<ClientResponse> GetClientsQuery()
    {
        return _context.Clients
            .AsNoTracking()
            .Select(x => new ClientResponse
            {
                Id = x.Id,
                Name = x.Name,
                NIP = x.NIP,
                City = x.City,
                Email = x.Email,
                Phone = x.Phone,
                CreatedAt = x.CreatedAt,
                RowVersion = x.RowVersion,

                ContractsCount = x.LeaseContracts.Count(),

                TotalContractsValue = x.LeaseContracts
                    .Sum(c => (decimal?)c.NetValue) ?? 0m
            });
    }

    // ==========================================
    // NIP VALIDATION
    // ==========================================

    private static bool IsValidNip(string nip)
    {
        if (string.IsNullOrWhiteSpace(nip) ||
            nip.Length != 10 ||
            !nip.All(char.IsAsciiDigit))
        {
            return false;
        }

        if (nip.All(x => x == nip[0]))
        {
            return false;
        }

        int[] weights = { 6, 5, 7, 2, 3, 4, 5, 6, 7 };

        int sum = 0;

        for (int i = 0; i < weights.Length; i++)
        {
            sum += (nip[i] - '0') * weights[i];
        }

        int checksum = sum % 11;

        return checksum != 10 &&
               checksum == nip[9] - '0';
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

    // ==========================================
    // PROBLEM DETAILS
    // ==========================================

    private ObjectResult ClientNotFound(int id)
    {
        return Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Nie znaleziono klienta",
            detail: $"Klient o ID {id} nie istnieje."
        );
    }

    private ObjectResult DuplicateNip()
    {
        return Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Konflikt danych",
            detail: "Klient o podanym numerze NIP już istnieje."
        );
    }

    private ObjectResult ClientHasContracts()
    {
        return Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Nie można usunąć klienta",
            detail: "Klient posiada przypisane umowy leasingowe."
        );
    }

    private ObjectResult ConcurrencyConflict()
    {
        return Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Konflikt aktualizacji",
            detail:
                "Rekord został zmodyfikowany lub usunięty " +
                "przez innego użytkownika. Odśwież dane."
        );
    }
}