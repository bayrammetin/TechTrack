using TechTrack.Models;

namespace TechTrack.Services
{
    /// <summary>
    /// Aktif HTTP isteği için seçili PostgreSQL rolünü (role_admin, role_technician, role_support) çözer.
    /// API için X-DB-Role başlığını, Web arayüzü için TechTrack.DbRole çerezini kullanır.
    /// </summary>
    public class RoleContext
    {
        public const string CookieName = "TechTrack.DbRole";
        public const string HeaderName = "X-DB-Role";

        private readonly IHttpContextAccessor _httpContextAccessor;

        public RoleContext(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string ActiveRole
        {
            get
            {
                var ctx = _httpContextAccessor.HttpContext;
                if (ctx == null) return DbRoles.Admin;

                if (ctx.Request.Headers.TryGetValue(HeaderName, out var headerVal))
                {
                    var candidate = headerVal.ToString().Trim().ToLowerInvariant();
                    if (DbRoles.Allowed.Contains(candidate))
                        return candidate;
                }

                if (ctx.Request.Cookies.TryGetValue(CookieName, out var cookieVal))
                {
                    var candidate = cookieVal.Trim().ToLowerInvariant();
                    if (DbRoles.Allowed.Contains(candidate))
                        return candidate;
                }

                return DbRoles.Admin;
            }
        }
    }
}
