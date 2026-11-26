using Data;
using Microsoft.EntityFrameworkCore;
using Security;

namespace Services;

public class ProjectAccessService : IProjectAccessService
{
    private readonly ApplicationDbContext _context;

    public ProjectAccessService(ApplicationDbContext context)
    {
        _context = context;
    }

    public Task<bool> UserOwnsProjectAsync(int userId, int projectId)
    {
        return _context.Projects
            .AsNoTracking()
            .AnyAsync(p => p.id == projectId && p.user_id == userId);
    }
}