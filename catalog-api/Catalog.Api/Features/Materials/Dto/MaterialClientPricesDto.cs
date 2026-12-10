namespace Catalog.Api.Features.Materials.Dto;

public sealed record MaterialClientPricesDto(
    [property: Description("Цена за лист для частного клиента, целые рубли")] decimal PrivateClientPrice,
    [property: Description("Цена за лист для оптового клиента, целые рубли")] decimal WholesaleClientPrice,
    [property: Description("Цена за лист для индивидуального клиента, целые рубли")] decimal IndividualClientPrice,
    [property: Description("Наценка для частного клиента, %")] int PrivateClientPercentage,
    [property: Description("Наценка для оптового клиента, %")] int WholesaleClientPercentage,
    [property: Description("Наценка для индивидуального клиента, %")] int IndividualClientPercentage);