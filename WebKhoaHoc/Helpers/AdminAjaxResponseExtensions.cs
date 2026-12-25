using Microsoft.AspNetCore.Mvc;

namespace WebKhoaHoc.Helpers;

public static class AdminAjaxResponseExtensions
{
    public static bool IsAdminAjaxRequest(this Controller controller) =>
        string.Equals(
            controller.Request.Headers["X-Requested-With"],
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase);

    public static IActionResult RedirectOrJson(
        this Controller controller,
        string actionName,
        object? routeValues = null)
    {
        if (!controller.IsAdminAjaxRequest())
            return controller.RedirectToAction(actionName, routeValues)!;

        var redirectUrl = controller.Url.Action(actionName, routeValues);
        if (string.IsNullOrWhiteSpace(redirectUrl))
            throw new InvalidOperationException($"Could not generate an admin redirect URL for action '{actionName}'.");

        return controller.Json(new { redirectUrl });
    }

    public static IActionResult ErrorOrRedirect(
        this Controller controller,
        string message,
        string actionName,
        object? routeValues = null,
        int statusCode = StatusCodes.Status400BadRequest)
    {
        if (controller.IsAdminAjaxRequest())
        {
            controller.TempData.Remove("Error");
            return controller.StatusCode(statusCode, new { message });
        }

        controller.TempData["Error"] = message;
        return controller.RedirectToAction(actionName, routeValues)!;
    }
}
