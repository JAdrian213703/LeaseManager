using System.ComponentModel.DataAnnotations;

namespace LeaseManager.Api.Contracts.Common;

public class PaginationQuery
{
    [Range(
        1,
        1000000,
        ErrorMessage = "Numer strony musi wynosić od 1 do 1000000."
    )]
    public int Page { get; set; } = 1;

    [Range(
        1,
        100,
        ErrorMessage = "Liczba rekordów musi wynosić od 1 do 100."
    )]
    public int PageSize { get; set; } = 10;

    [MaxLength(
        200,
        ErrorMessage = "Wyszukiwana fraza może mieć maksymalnie 200 znaków."
    )]
    public string? Search { get; set; }

    [MaxLength(50)]
    public string? SortBy { get; set; }

    [Required]
    [RegularExpression(
        @"^(asc|desc)$",
        ErrorMessage = "Kierunek sortowania musi wynosić asc lub desc."
    )]
    public string SortOrder { get; set; } = "asc";
}