using System.Security.Claims;
using QestByQest.Application.Abstractions;
using QestByQest.Application.Common;

namespace QestByQest.Api.Infrastructure;

public class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    public Guid UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue("sub"), out var id)
            ? id
            : throw new AuthFailedException("invalid_session", "The session is no longer valid.");
}
