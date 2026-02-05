using BookLibraryCleanArchitecture.Domain.BookAggregate;
using BookLibraryCleanArchitecture.Domain.BookAggregate.Entities;
using BookLibraryCleanArchitecture.Domain.Contracts.Persistence;
using BookLibraryCleanArchitecture.Shared.Errors.General;
using CSharpFunctionalExtensions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BookLibraryCleanArchitecture.Application.Books.Commands.BorrowBook
{
    public class BorrowBookCommandHandler : IRequestHandler<BorrowBookCommand, Result<int>>
    {
        private readonly IReaderRepository _readerRepository;
        private readonly IUserRepository _userRepository;
        private readonly IWriterRepository _writerRepository;
        private readonly ILogger<BorrowBookCommandHandler> _logger;
        private readonly IUnitOfWork _unitOfWork;
        private const int NoOfDaysForBookOnReturn = 10;

        public BorrowBookCommandHandler(IReaderRepository readerRepository, IUserRepository userRepository,
           IWriterRepository writerRepository, IUnitOfWork unitOfWork, ILogger<BorrowBookCommandHandler> logger)
        {
            _readerRepository = readerRepository;
            _userRepository = userRepository;
            _writerRepository = writerRepository;
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        public async Task<Result<int>> Handle(BorrowBookCommand command, CancellationToken cancellationToken)
        {
            var dbBook = (await _readerRepository.FindAsync<Book>(cancellationToken, b=>b.Id == command.BookId))
                .FirstOrDefault();

            if (dbBook == null)
            {
                throw new BusinessException("error.book.notexists", "Selected book was not found in the system");
            }

            var appUser = (await _userRepository.FindAsync(cancellationToken, u => u.Id.Equals(command.AppUserId)))
                .FirstOrDefault();
            if (appUser == null)
            {
                throw new BusinessException("error.user.notexists", "Selected user was not found in the system");
            }
                
            var canBorrow = await dbBook.CanBorrowAsync(appUser);
            if (!canBorrow.Allowed)
            {
                throw new BusinessException("error.book.notavailable", $"Selected book is not available for borrowing: {canBorrow.Reason}");
            }

            //borrow the book           
            try
            {
                await _unitOfWork.BeginTransactionAsync(cancellationToken);
                dbBook.Borrow();
                //_dbContext.Books.Update(selectedBook);

                //add loan
                var bookLoan = new BookLoan() { UserId = appUser.Id, BookId = dbBook.Id, BorrowedDate = DateTime.UtcNow, DueDate = DateTime.Now.AddDays(NoOfDaysForBookOnReturn), ReturnedDate = null, Status = LoanStatus.Active };

                //update reservation status if exists
                var reservation = dbBook.Reservations.FirstOrDefault(r => r.BookId.Equals(dbBook.Id) &&
                        r.Id.Equals(appUser.Id) && r.Status.Equals(ReservationStatus.Active)); //delete from the waiting list
                if (reservation != null)
                {
                    reservation.Status = ReservationStatus.Finalized;
                }

                //set in the waiting list position -1 + update the other positions
                var waitingUser = dbBook.WaitingList.FirstOrDefault(wl => wl.BookId.Equals(dbBook.Id) && wl.UserId.Equals(appUser.Id));
                if (waitingUser != null)
                {
                    //_dbContext.WaitingList.Remove(waitingUser);
                    waitingUser.Position = -1;
                }

                var existingUsersInTheWaitingList = dbBook.WaitingList.Where(wl => wl.BookId.Equals(dbBook.Id)).ToList();
                foreach (var user in existingUsersInTheWaitingList)
                {
                    user.Position -= 1;
                }

                await _writerRepository.AddAsync(bookLoan, cancellationToken);
                var result = await _writerRepository.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitAsync(cancellationToken);
                //TO-DO: invalidate cache

                return result;
            }
            catch (Exception ex)
            {
                await _unitOfWork.RollbackAsync(cancellationToken);
                _logger.LogError("BookService- BorrowBook method: there was a problem in executing the method");
                throw;
            }
        }
    }
}
