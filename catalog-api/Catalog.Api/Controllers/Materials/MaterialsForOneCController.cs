using Catalog.Api.Features.Materials.ForOneC;
using Core.Attributes;
using Core.Controllers;
using Core.CQRS;
using Core.RequestResponseLogger;

namespace Catalog.Api.Controllers.Materials;

[Route("api/for-1c"),
 OpenApiTagOrder(21),
 AllowAnonymous]
public sealed class MaterialsForOneCController : BaseApiController
{
    [HttpGet("materials"),
     SkipResponseBodyLogging,
     EndpointSummary(nameof(Materials)),
     EndpointDescription("Цены материалов для 1С"),
     ProducesResponseType(typeof(GetMaterialPricesForOneCQueryResult), StatusCodes.Status200OK, MediaTypeNames.Application.Json, Description = "Материалы с ценами")]
    public Task<GetMaterialPricesForOneCQueryResult> Materials(
        [FromQuery, Description("Изменения цен с указанного момента включительно. Без даты — полный список")] DateTimeOffset? dateFrom,
        [FromServices] IQueryHandler<GetMaterialPricesForOneCQuery, GetMaterialPricesForOneCQueryResult> handler) =>
        handler.Handle(new GetMaterialPricesForOneCQuery(dateFrom), HttpContext.RequestAborted);
}