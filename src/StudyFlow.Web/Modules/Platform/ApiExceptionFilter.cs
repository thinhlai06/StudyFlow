using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Platform;

/// <summary>
/// Chuyen bon ngoai le dung chung cua use case thanh ProblemDetails cho /api (400, 404, 409, 422), tieu de tieng Viet,
/// co traceId, khong lo stack trace. Dung exception filter (khong IExceptionHandler) de chay o moi moi truong ma khong sua Program.cs.
/// Ngoai le khac khong bi nuot: van la loi 500 nhu cu.
/// </summary>
public sealed class ApiExceptionFilter(ProblemDetailsFactory problemFactory) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!context.HttpContext.Request.Path.StartsWithSegments("/api"))
        {
            return;
        }

        ProblemDetails? problem = context.Exception switch
        {
            NotFoundException e => Create(context, StatusCodes.Status404NotFound, "Không tìm thấy", e.Message),
            ConflictException e => Create(context, StatusCodes.Status409Conflict, "Xung đột dữ liệu", e.Message),
            LimitExceededException e => Create(context, StatusCodes.Status422UnprocessableEntity, "Vượt giới hạn", e.Message),
            ValidationFailedException e => CreateValidation(context, e),
            _ => null,
        };

        if (problem is null)
        {
            return;
        }

        context.Result = new ObjectResult(problem)
        {
            StatusCode = problem.Status,
            ContentTypes = { "application/problem+json" },
        };
        context.ExceptionHandled = true;
    }

    private ProblemDetails Create(ExceptionContext context, int status, string title, string detail) =>
        problemFactory.CreateProblemDetails(context.HttpContext, status, title, detail: detail);

    private ValidationProblemDetails CreateValidation(ExceptionContext context, ValidationFailedException exception)
    {
        var modelState = new ModelStateDictionary();
        foreach (var (field, messages) in exception.Errors)
        {
            foreach (var message in messages)
            {
                modelState.AddModelError(field, message);
            }
        }

        return problemFactory.CreateValidationProblemDetails(
            context.HttpContext, modelState, StatusCodes.Status400BadRequest, title: "Dữ liệu không hợp lệ");
    }
}
