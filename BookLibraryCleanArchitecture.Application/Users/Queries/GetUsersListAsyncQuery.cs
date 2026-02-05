using BookLibraryCleanArchitecture.Application.Entities.DataTransferObjects;
using CSharpFunctionalExtensions;
using MediatR;


namespace BookLibraryCleanArchitecture.Application.Users.Queries
{
    public record GetUsersListAsyncQuery: IRequest<Result<IEnumerable<UserDto>>>;
}
