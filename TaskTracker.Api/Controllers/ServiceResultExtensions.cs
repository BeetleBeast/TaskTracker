using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Controllers;

/// <summary>Turns the outcome of a service operation into an HTTP response.</summary>
public static class ServiceResultExtensions
{
    /// <summary>
    /// 404 for NotFound, a 400 validation problem listing each field for Validation, a 409
    /// problem for Conflict and a 412 problem for PreconditionFailed. Validation errors go through ModelState, so the body has the same
    /// shape as the 400s ASP.NET produces itself.
    /// </summary>
    public static ActionResult ToActionResult(this ControllerBase controller, ServiceProblem problem)
    {
        switch (problem.Kind)
        {
            case ProblemKind.NotFound:
                return controller.NotFound();

            case ProblemKind.Validation:
                foreach (var (field, messages) in problem.Errors)
                    foreach (var message in messages)
                        controller.ModelState.AddModelError(field, message);
                return controller.ValidationProblem(controller.ModelState);

            case ProblemKind.Conflict when problem.Errors.Count > 0:
            {
                // A conflict that says what clashed (e.g. which tasks of a batch were refused, keyed by task
                // id): the same problem document, plus a `refused` map. Not called `errors`, because those
                // keys are ids, not the field names a 400's `errors` uses.
                var details = controller.ProblemDetailsFactory.CreateProblemDetails(
                    controller.HttpContext, StatusCodes.Status409Conflict, problem.Title, detail: problem.Detail);
                details.Extensions["refused"] = problem.Errors;
                return new ObjectResult(details) { StatusCode = StatusCodes.Status409Conflict };
            }

            case ProblemKind.Conflict:
                return controller.Problem(
                    title: problem.Title,
                    detail: problem.Detail,
                    statusCode: StatusCodes.Status409Conflict);

            case ProblemKind.PreconditionFailed:
                return controller.Problem(
                    title: problem.Title,
                    detail: problem.Detail,
                    statusCode: StatusCodes.Status412PreconditionFailed);

            default:
                throw new ArgumentOutOfRangeException(nameof(problem), problem.Kind, "Unknown problem kind.");
        }
    }

    /// <summary>The mapped problem, or <paramref name="onSuccess"/> of the value.</summary>
    public static ActionResult<TResponse> ToActionResult<T, TResponse>(
        this ControllerBase controller, ServiceResult<T> result, Func<T, TResponse> onSuccess) =>
        result.Problem is { } problem ? controller.ToActionResult(problem) : onSuccess(result.Value!);

    /// <summary>The mapped problem, or 204 No Content.</summary>
    public static IActionResult ToActionResult(this ControllerBase controller, ServiceResult result) =>
        result.Problem is { } problem ? controller.ToActionResult(problem) : controller.NoContent();
}
