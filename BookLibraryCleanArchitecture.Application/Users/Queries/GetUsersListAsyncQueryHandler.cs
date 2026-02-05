using AutoMapper;
using BookLibraryCleanArchitecture.Application.Entities.DataTransferObjects;
using BookLibraryCleanArchitecture.Domain.Contracts.Persistence;
using BookLibraryCleanArchitecture.Domain.UserAggregate;
using CSharpFunctionalExtensions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BookLibraryCleanArchitecture.Application.Users.Queries
{
    public class GetUsersListAsyncQueryHandler: IRequestHandler<GetUsersListAsyncQuery, Result<IEnumerable<UserDto>>>
    {
        private readonly IUserRepository _readerRepository;
        private readonly IMapper _mapper;

        public GetUsersListAsyncQueryHandler(IUserRepository readerRepository, IMapper mapper)
        {
            _readerRepository = readerRepository;
            _mapper = mapper;
        }

        public async Task<Result<IEnumerable<UserDto>>> Handle(GetUsersListAsyncQuery request, CancellationToken cancellationToken)
        {
            var users = await _readerRepository.Query()
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    Name = $"{u.FirstName} {u.LastName}",
                    UserName = u.UserName,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    Address = u.Address,
                })
                .ToListAsync(cancellationToken);
            //return users;
            return Result.Success<IEnumerable<UserDto>>(users);
        }
    }
}
