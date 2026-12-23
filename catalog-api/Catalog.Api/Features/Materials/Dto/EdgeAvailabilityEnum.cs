namespace Catalog.Api.Features.Materials.Dto;

[JsonConverter(typeof(StrictStringEnumConverter))]
public enum EdgeAvailabilityEnum
{
    InStock = 1,
    ToOrder = 2,
    Unavailable = 3
}