using Librairie.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Librairie.Web.Areas.Client.Controllers;

[Area("Client")]
[Authorize(Roles = Roles.Client)]
public class DashboardController : Controller
{
    public IActionResult Index() => View();
}
