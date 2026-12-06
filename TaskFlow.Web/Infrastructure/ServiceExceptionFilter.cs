using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using TaskFlow.Services.Common.Exceptions;

namespace TaskFlow.Web.Infrastructure;

/// <summary>
/// The services of member 2 throw BusinessRuleException / NotFoundException / UnauthorizedOperationException / ValidationFailedException.
/// This filter turns them into a friendly message: JSON for the AJAX calls, a toast + redirect for normal pages.
/// </summary>
public class ServiceExceptionFilter : IExceptionFilter
{
    private readonly ITempDataDictionaryFactory _tempData;
    private readonly ILogger<ServiceExceptionFilter> _logger;

    public ServiceExceptionFilter(ITempDataDictionaryFactory tempData, ILogger<ServiceExceptionFilter> logger)
    {
        _tempData = tempData;
        _logger = logger;
    }

    public void OnException(ExceptionContext context)
    {
        string message;
        int status;
        switch (context.Exception)
        {
            case ValidationFailedException v: message = string.Join(" ", v.Errors); status = 400; break;
            case BusinessRuleException b: message = b.Message; status = 400; break;
            case NotFoundException n: message = n.Message; status = 404; break;
            case UnauthorizedOperationException u: message = u.Message; status = 403; break;
            default: return; // everything else is a real bug: let ASP.NET Core show its error page
        }

        _logger.LogInformation("Business exception ({Status}): {Message}", status, message);
        context.ExceptionHandled = true;
        var request = context.HttpContext.Request;

        var wantsJson = request.Headers["X-Requested-With"] == "XMLHttpRequest" || request.Headers.Accept.ToString().Contains("application/json");
        if (wantsJson)
        {
            context.Result = new JsonResult(new { ok = false, message }) { StatusCode = status };
            return;
        }

        var temp = _tempData.GetTempData(context.HttpContext);
        var isGet = HttpMethods.IsGet(request.Method);

        // a page that cannot be opened at all: a friendly full page
        if (isGet && (status == 404 || status == 403))
        {
            temp["ProblemMessage"] = message;
            temp["ProblemStatus"] = status;
            context.Result = new RedirectToActionResult("Oops", "Home", null);
            return;
        }

        // a rule that refused an action: go back to the page where the user was, with a red toast
        temp["Error"] = message;
        var back = "/";
        if (Uri.TryCreate(request.Headers.Referer.ToString(), UriKind.Absolute, out var referer) &&
            string.Equals(referer.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(referer.PathAndQuery, request.Path + request.QueryString, StringComparison.OrdinalIgnoreCase))
        {
            back = referer.PathAndQuery;
        }
        context.Result = new LocalRedirectResult(back);
    }
}
