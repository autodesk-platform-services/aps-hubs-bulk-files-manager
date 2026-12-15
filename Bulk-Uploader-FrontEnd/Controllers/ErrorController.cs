using Bulk_Uploader_Electron.Utils;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Bulk_Uploader_Electron.Controllers;

public class ErrorController : Controller
{
    [Route("/Error")]
    public IActionResult Index()
    {
        var feature = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        var message = feature?.Error?.Message ?? "An unexpected error occurred.";
        var detail = feature?.Error?.ToString() ?? string.Empty;

        ViewBag.Message = message;
        ViewBag.Detail = detail;
        ViewBag.LogPath = AppPaths.ExceptionsLogPath;
        return View("Error");
    }
}