

using BookLibraryCleanArchitecture.Domain.UserAggregate;
using Microsoft.EntityFrameworkCore.Query;
using System.Linq.Expressions;

namespace BookLibraryCleanArchitecture.Domain.Contracts.Persistence
{
    public interface IUserRepository
    {
        IQueryable<ApplicationUser> Query();
        Task<ApplicationUser> GetByIdAsync(string id, CancellationToken cancellationToken);
        // Add other methods as needed
        Task<IQueryable<ApplicationUser>> FindAsync(CancellationToken cancellationToken,
                                                        Expression<Func<ApplicationUser, bool>> filter = null,
                                                        Func<IQueryable<ApplicationUser>, IOrderedQueryable<ApplicationUser>> orderBy = null,
                                                        Func<IQueryable<ApplicationUser>, IIncludableQueryable<ApplicationUser, object>> include = null);
    }
}
