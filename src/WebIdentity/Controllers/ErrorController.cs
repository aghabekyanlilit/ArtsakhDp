/*
 * Licensed under the Apache License, Version 2.0 (http://www.apache.org/licenses/LICENSE-2.0)
 * See https://github.com/openiddict/openiddict-core for more information concerning
 * the license and the contributors participating to this project.
 */

using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Mvc;
using NSwag.Annotations;
using WebIdentityCore.ViewModels.Shared;

namespace ArtsakhApp.WebIdentity.Controllers;

[OpenApiIgnore]
public class ErrorController : Controller
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true), Route("~/error")]
    public IActionResult Error()
    {
        // If the error originated from the OpenIddict server, render the error details.
        var response = HttpContext.GetOpenIddictServerResponse();
        if (response is not null)
        {
            return View(new ErrorViewModel
            {
                Error = response.Error ?? string.Empty,
                ErrorDescription = response.ErrorDescription ?? string.Empty
            });
        }

        return View(new ErrorViewModel());
    }
}
