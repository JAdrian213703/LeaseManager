using System.ComponentModel.DataAnnotations;
using LeaseManager.Api.Contracts.Common;

namespace LeaseManager.Api.Contracts.Clients;

public class ClientQuery : PaginationQuery
{
    [MaxLength(
        100,
        ErrorMessage = "Nazwa miasta jest zbyt długa."
    )]
    public string? City { get; set; }
}