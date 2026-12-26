using Microsoft.AspNetCore.Mvc;
using TechTrack.Services;

namespace TechTrack.ViewComponents
{
    public class StatsSummaryViewComponent : ViewComponent
    {
        private readonly IPostgresDataService _db;
        private readonly RoleContext _roleContext;

        public StatsSummaryViewComponent(IPostgresDataService db, RoleContext roleContext)
        {
            _db = db;
            _roleContext = roleContext;
        }

        public IViewComponentResult Invoke()
        {
            var model = _db.GetStatsSummary(_roleContext.ActiveRole);
            return View(model);
        }
    }
}
