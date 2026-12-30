using Catalog.Api.Features.Relations.ColorRules;
using Catalog.Api.Features.Relations.ColorRules.Dto;
using Core.Attributes;
using Core.Controllers;
using Core.CQRS;

namespace Catalog.Api.Controllers.Relations;

[Route("api/for-admin/relations/color-rules"),
 OpenApiTagOrder(22)]
public sealed class RelationColorRulesForAdminController : BaseAdministrationApiController
{
    [HttpGet,
     EndpointSummary(nameof(RelationColorRules)),
     EndpointDescription("Правила цветовой индикации связей"),
     ProducesResponseType(typeof(GetRelationColorRulesQueryResult), StatusCodes.Status200OK, MediaTypeNames.Application.Json, Description = "Правила цветовой индикации связей")]
    public Task<GetRelationColorRulesQueryResult> RelationColorRules(
        [FromServices] IQueryHandler<GetRelationColorRulesQuery, GetRelationColorRulesQueryResult> handler) =>
        handler.Handle(new GetRelationColorRulesQuery(), HttpContext.RequestAborted);

    [HttpGet("{id:int}"),
     EndpointSummary(nameof(RelationColorRule)),
     EndpointDescription("Правило цветовой индикации"),
     ProducesResponseType(typeof(RelationColorRuleDto), StatusCodes.Status200OK, MediaTypeNames.Application.Json, Description = "Правило цветовой индикации")]
    public Task<RelationColorRuleDto> RelationColorRule(
        [FromRoute, Description("Id")] int id,
        [FromServices] IQueryHandler<GetRelationColorRuleQuery, RelationColorRuleDto> handler) =>
        handler.Handle(new GetRelationColorRuleQuery(id), HttpContext.RequestAborted);

    [HttpPost,
     EndpointSummary(nameof(CreateRelationColorRule)),
     EndpointDescription("Создание правила цветовой индикации"),
     ProducesResponseType(typeof(CreateRelationColorRuleCommandResult), StatusCodes.Status200OK, MediaTypeNames.Application.Json, Description = "Результат команды")]
    public Task<CreateRelationColorRuleCommandResult> CreateRelationColorRule(
        [FromBody, Description("Параметры правила цветовой индикации")] RelationColorRuleModel model,
        [FromServices] ICommandHandler<CreateRelationColorRuleCommand, CreateRelationColorRuleCommandResult> handler) =>
        handler.Handle(new CreateRelationColorRuleCommand(model), HttpContext.RequestAborted);

    [HttpPost("change-order-col"),
     EndpointSummary(nameof(ChangeSortingRelationColorRule)),
     EndpointDescription("Перемещение правила цветовой индикации"),
     ProducesResponseType(typeof(ChangeSortingRelationColorRuleCommandResult), StatusCodes.Status200OK, MediaTypeNames.Application.Json, Description = "Результат команды")]
    public Task<ChangeSortingRelationColorRuleCommandResult> ChangeSortingRelationColorRule(
        [FromBody, Description("Параметры перемещения")] ChangeSortingRelationColorRuleCommand command,
        [FromServices] ICommandHandler<ChangeSortingRelationColorRuleCommand, ChangeSortingRelationColorRuleCommandResult> handler) =>
        handler.Handle(command, HttpContext.RequestAborted);

    [HttpPut("{id:int}"),
     EndpointSummary(nameof(UpdateRelationColorRule)),
     EndpointDescription("Обновление правила цветовой индикации"),
     ProducesResponseType(typeof(UpdateRelationColorRuleCommandResult), StatusCodes.Status200OK, MediaTypeNames.Application.Json, Description = "Результат команды")]
    public Task<UpdateRelationColorRuleCommandResult> UpdateRelationColorRule(
        [FromRoute, Description("Id")] int id,
        [FromBody, Description("Параметры правила цветовой индикации")] RelationColorRuleModel model,
        [FromServices] ICommandHandler<UpdateRelationColorRuleCommand, UpdateRelationColorRuleCommandResult> handler) =>
        handler.Handle(new UpdateRelationColorRuleCommand(id, model), HttpContext.RequestAborted);

    [HttpDelete("{id:int}"),
     EndpointSummary(nameof(DeleteRelationColorRule)),
     EndpointDescription("Удаление правила цветовой индикации"),
     ProducesResponseType(typeof(DeleteRelationColorRuleCommandResult), StatusCodes.Status200OK, MediaTypeNames.Application.Json, Description = "Результат команды")]
    public Task<DeleteRelationColorRuleCommandResult> DeleteRelationColorRule(
        [FromRoute, Description("Id")] int id,
        [FromServices] ICommandHandler<DeleteRelationColorRuleCommand, DeleteRelationColorRuleCommandResult> handler) =>
        handler.Handle(new DeleteRelationColorRuleCommand(id), HttpContext.RequestAborted);
}