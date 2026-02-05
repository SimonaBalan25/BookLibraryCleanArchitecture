using AutoMapper;
using BookLibraryCleanArchitecture.Domain.BookAggregate;
using BookLibraryCleanArchitecture.Domain.BookAggregate.Entities;
using BookLibraryCleanArchitecture.Domain.Contracts.Persistence;
using BookLibraryCleanArchitecture.Domain.UserAggregate;
using BookLibraryCleanArchitecture.Shared.Errors.General;
using CSharpFunctionalExtensions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BookLibraryCleanArchitecture.Application.Books.Commands.ReturnBook
{
    public class ReturnBookCommandHandler : IRequestHandler<ReturnBookCommand, Result<bool>>
    {
        private readonly IReaderRepository _readerRepository;
        private readonly IWriterRepository _writerRepository;
        private readonly IUserRepository _userRepository;
        private readonly ILogger<ReturnBookCommandHandler> _logger;
        private readonly IMapper _mapper;

        public ReturnBookCommandHandler(IReaderRepository readerRepository, IWriterRepository writerRepository, 
            IMapper mapper, IUserRepository userRepository, ILogger<ReturnBookCommandHandler> logger)
        {
            _readerRepository = readerRepository;
            _writerRepository = writerRepository;
            _mapper = mapper;
            _userRepository = userRepository;
            _logger = logger;
        }

        public async Task<Result<bool>> Handle(ReturnBookCommand command, CancellationToken cancellationToken)
        {
            var dbBook = (await _readerRepository.FindAsync<Book>(cancellationToken, b => b.Id == command.BookId))
                .FirstOrDefault();
            if (dbBook is null)
            {
                throw new BusinessException("error.book.notexists", "Selected book was not found in the system");
            }

            if (!(await dbBook.CanReturnAsync(command.BookId, command.AppUserId)).Allowed)
            {
                throw new BusinessException("error.book.notavailable", "Selected book is not registered to have been borrowed");
            }

            var dbLoan = (await _readerRepository.FindAsync<BookLoan>(cancellationToken, 
                l => l.BookId == command.BookId && l.UserId == command.AppUserId && l.Status == LoanStatus.Active)).First();
            dbLoan.ReturnedDate = DateTime.UtcNow;
            dbLoan.Status = LoanStatus.Finalized;
            dbBook.Return();

            //unblock the user if he is already blocked and he has no other loans that he hasn't returned
            var selectedUser = (await _userRepository.FindAsync(cancellationToken, usr => usr.Id.Equals(command.AppUserId))).FirstOrDefault();
            if (selectedUser?.Status == UserStatus.Blocked)
            {
                var notReturnedBooks = await (await _readerRepository.FindAsync<BookLoan>(cancellationToken, 
                    l => l.UserId.Equals(command.AppUserId) && l.DueDate < DateTime.Now && l.Status.Equals(LoanStatus.Active))).ToListAsync();
                if (notReturnedBooks.Count() == 0)
                {
                    selectedUser.Status = UserStatus.Active;
                }
            }

            await _writerRepository.UpdateAsync(dbBook, cancellationToken);
            await _writerRepository.SaveChangesAsync(cancellationToken);
            return Result.Success(true);
        }
    }
}
