using Microsoft.AspNetCore.Mvc;

namespace ArtsakhApp.Web.Controllers.Base;

[ApiController]
[Route("api/[controller]")]
public abstract class ApiBaseController : ControllerBase
{
}
